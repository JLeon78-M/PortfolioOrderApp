 # Notas de Migración: PortfolioOrderApp (.NET Framework 4.7 → ASP.NET Core 8)

## 1. Decisiones de Arquitectura

### Elección de ASP.NET Core MVC sobre .NET 8
Se optó por migrar la solución manteniendo el patrón **MVC (Model-View-Controller)** sobre **ASP.NET Core 8** por tres razones principales:

1. **Paridad funcional y estructural:** Conserva la separación clara entre controladores, modelos, servicios y vistas Razor (`.cshtml`), facilitando la auditoría línea por línea frente a la aplicación original de MVC 5.
2. **Inyección de Dependencias nativa (DI):** Permite desacoplar completamente los controladores de las implementaciones concretas mediante interfaces (`IInstrumentCatalogService`, `IOrderTicketService`, `IDepositRequestService`, `IComplianceAuditLogger`), habilitando pruebas unitarias reales sin depender del servidor web.
3. **Portabilidad y ejecución multiplataforma:** Al eliminar dependencias de IIS y `System.Web`, la aplicación levanta directamente mediante Kestrel con `dotnet run`.

---

## 2. Mapeo de Componentes Migrados (.NET Framework 4.7 → .NET 8)

| Componente en .NET Framework 4.7 | Equivalente en ASP.NET Core 8 | Motivo del cambio |
| :--- | :--- | :--- |
| `Global.asax` + `RouteConfig.cs` + `Web.config` | `Program.cs` | Centralización explícita del contenedor de dependencias, configuración de sesión y pipeline HTTP en un único punto de entrada. |
| `ComplianceTraceModule` (`IHttpModule`) | `ComplianceTraceMiddleware` | En ASP.NET Core los `HttpModule` de IIS se reemplazan por Middlewares asíncronos (`InvokeAsync`) que envuelven `_next(context)` usando `Stopwatch` e `ILogger`. |
| `HttpContext.Current.Session["CurrentOrderTicket"]` | `ISession` + `System.Text.Json` vía `IHttpContextAccessor` | En .NET 8 la sesión no almacena referencias a objetos en memoria sin serializar; el borrador de la orden se serializa/deserializa explícitamente en JSON. |
| `HttpPostedFileBase` + `SaveAs()` | `IFormFile` + `CopyToAsync()` | API asíncrona estándar de ASP.NET Core para manejo eficiente de streams en subida de archivos sin bloquear hilos. |
| `HttpContext.Current.Server.MapPath("~/App_Data")` | `IWebHostEnvironment.ContentRootPath` | Resolución de rutas independiente del sistema operativo y desacoplada del contexto estático de IIS. |
| `new ServicioX()` dentro de controladores | Registro en `builder.Services` (`AddSingleton` / `AddScoped`) | Gestión del ciclo de vida por el contenedor IoC nativo, con validación activa (`ValidateOnBuild = true`). |

---

## 3. Malas Prácticas y Vulnerabilidades Detectadas en el Código Original

Durante la auditoría del código legacy en .NET Framework 4.7 se identificaron y corrigieron los siguientes problemas:

1. **Ausencia total de validación en la carga de comprobantes (`DepositRequestService.cs` + `Web.config`):**
   * **Problema original:** El método `Create` guardaba el archivo directamente usando `Path.GetExtension(receiptFile.FileName)` sin verificar extensión permitida, `Content-Type` ni tamaño máximo (incumpliendo el límite de 5 MB y formatos JPEG/PNG/PDF). Además, `Web.config` configuraba `maxRequestLength="51200"` (50 MB) y `executionTimeout="3600"` (1 hora), exponiendo el servidor a denegación de servicio (DoS) y carga de ejecutables maliciosos.
   * **Corrección:** Validación estricta en servidor de peso máximo (`5 * 1024 * 1024` bytes), lista blanca de extensiones (`.jpg`, `.jpeg`, `.png`, `.pdf`) y MIME types (`image/jpeg`, `image/png`, `application/pdf`).

2. **Exposición pública de archivos sensibles:**
   * **Problema original:** Los comprobantes se almacenaban dentro de `~/Content/uploads/deposits`, carpeta pública accesible directamente vía HTTP sin autenticación.
   * **Corrección:** Almacenamiento fuera de `wwwroot`, en `App_Data/uploads/deposits`, con nombres normalizados (`deposit-{id}.{ext}`) para evitar ataques de *Path Traversal*.

3. **Uso de cadenas mágicas (*Stringly-Typed Code*) en modelos y estados:**
   * **Problema original:** `Instrument.AssetType` (`"Accion"`, `"Bono"`, `"ETF"`) y `DepositRequest.Status` (`"Pendiente de validacion"`) dependían de `string` libres susceptibles a errores de tipeo.
   * **Corrección:** Tipado fuerte mediante enumeradores (`AssetType`, `OrderSide`, `DepositStatus`) en `Helpers/PortfolioEnums.cs` con métodos de extensión `ToDisplayName()` para su presentación en UI.

4. **Acoplamiento estático a `HttpContext.Current` y ausencia de Inyección de Dependencias:**
   * **Problema original:** Controladores instanciando servicios con `new` y servicios leyendo `HttpContext.Current` directamente, impidiendo aislar la lógica de negocio en pruebas unitarias.
   * **Corrección:** Inyección por constructor mediante interfaces y abstracción del acceso a sesión y rutas del host.

5. **Falta de seguridad ante concurrencia (*Thread-Safety*):**
   * **Problema original:** Las colecciones estáticas en memoria (`_deposits`, `_confirmedOrders`), el contador `_nextId++` y la escritura en disco (`File.AppendAllText` en `ComplianceAuditLogger`) carecían de sincronización, pudiendo producir colisiones de ID o excepciones de bloqueo de archivo bajo peticiones simultáneas.
   * **Corrección:** Uso de bloques `lock` dedicados tanto en el acceso a colecciones compartidas como en la escritura/lectura del archivo `App_Data/compliance_audit.log`.

6. **Confianza en datos manipulables del cliente y ausencia de protección CSRF:**
   * **Problema original:** `OrderTicketController.Add` recibía `ticker` desde un `<input type="hidden">` manipulable por el usuario, no validaba `quantity <= 0` y ningún endpoint `[HttpPost]` tenía `[ValidateAntiForgeryToken]`.
   * **Corrección:** Búsqueda autoritativa del instrumento por `instrumentId` en el catálogo del servidor, validación de cantidad positiva y protección antifalsificación automática mediante Tag Helpers y `[ValidateAntiForgeryToken]`.

---

## 4. Pruebas Unitarias y Validación

Se incorporó el proyecto `PortfolioOrderApp.Tests` utilizando **xUnit** y **Moq**, con un doble en memoria de `ISession` (`FakeHttpSession`) para validar de forma aislada la lógica de `OrderTicketService`:

* Persistencia correcta del borrador serializado en JSON dentro de la sesión y resolución autoritativa del `Ticker` desde `IInstrumentCatalogService`.
* Rechazo mediante excepciones tipadas ante cantidades menores o iguales a cero (`ArgumentOutOfRangeException`) o instrumentos inexistentes (`InvalidOperationException`), manteniendo intacta la sesión.
* Cálculo exacto del total estimado de la orden en curso.
* Confirmación del ticket: invocación verificada a `IComplianceAuditLogger.LogOrderConfirmation` por cada línea y limpieza posterior de la sesión.

---

## 5. Cómo Ejecutar y Probar la Solución

### Ejecutar la aplicación web
```bash
dotnet run --project PortfolioOrderApp
