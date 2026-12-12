using Microsoft.AspNetCore.Http.Features;
using PortfolioOrderApp.Infrastructure;
using PortfolioOrderApp.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Validación estricta del contenedor de DI al construir la app
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});

// 2. MVC + Acceso a HttpContext para manejar la sesión desde OrderTicketService
builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();

// 3. Configuración de Sesión (reemplaza <sessionState mode="InProc" timeout="30" /> de Web.config)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = ".PortfolioOrderApp.Session";
});

// 4. Límite de subida de archivos (5 MB exigidos por el dominio para comprobantes)
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 5 * 1024 * 1024; // 5 MB
});

// 5. Registro de Servicios e Infraestructura mediante Interfaces (DI)
// Singleton para catálogos/almacenes en memoria que persisten entre requests
builder.Services.AddSingleton<IInstrumentCatalogService, InstrumentCatalogService>();
builder.Services.AddSingleton<IDepositRequestService, DepositRequestService>();
builder.Services.AddSingleton<IComplianceAuditLogger, ComplianceAuditLogger>();

// Scoped para el ticket de orden porque depende de IHttpContextAccessor (Session por request)
builder.Services.AddScoped<IOrderTicketService, OrderTicketService>();

var app = builder.Build();

// 6. Pipeline HTTP
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Reemplazo de ComplianceTraceModule (IHttpModule)
app.UseMiddleware<ComplianceTraceMiddleware>();

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Importante: UseSession debe ir después de UseRouting y antes de MapControllerRoute
app.UseSession();

app.UseAuthorization();

// Reemplazo de RouteConfig.cs (controlador inicial: Instruments)
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Instruments}/{action=Index}/{id?}");

app.Run();