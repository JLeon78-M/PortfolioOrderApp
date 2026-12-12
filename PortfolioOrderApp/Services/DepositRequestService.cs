using PortfolioOrderApp.Helpers;
using PortfolioOrderApp.Models;

namespace PortfolioOrderApp.Services
{
    public class DepositRequestService : IDepositRequestService
    {
        private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".pdf"
        };

        private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "image/jpeg", "image/png", "application/pdf"
        };

        private readonly string _uploadsPhysicalPath;
        private readonly List<DepositRequest> _deposits = new();
        private readonly object _syncLock = new();
        private int _nextId = 1;

        public DepositRequestService(IWebHostEnvironment environment)
        {
            // Almacenamiento seguro fuera de wwwroot para evitar ejecución o acceso directo sin control
            _uploadsPhysicalPath = Path.Combine(environment.ContentRootPath, "App_Data", "uploads", "deposits");
        }

        public List<DepositRequest> GetAll()
        {
            lock (_syncLock)
            {
                return _deposits
                    .OrderByDescending(d => d.RequestedAtUtc)
                    .ToList();
            }
        }

        public bool TryCreateDeposit(decimal amount, IFormFile? receiptFile, out string? error)
        {
            error = null;

            if (amount <= 0)
            {
                error = "El monto debe ser mayor a cero.";
                return false;
            }

            if (receiptFile is null || receiptFile.Length == 0)
            {
                error = "Debes adjuntar el comprobante de la transferencia.";
                return false;
            }

            if (receiptFile.Length > MaxFileSizeBytes)
            {
                error = "El comprobante no puede superar los 5 MB.";
                return false;
            }

            var extension = Path.GetExtension(receiptFile.FileName);
            if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
            {
                error = "Formato no permitido. Solo se aceptan archivos JPG, PNG o PDF.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(receiptFile.ContentType) || !AllowedContentTypes.Contains(receiptFile.ContentType))
            {
                error = "El tipo de contenido (MIME) del comprobante no es válido.";
                return false;
            }

            lock (_syncLock)
            {
                if (!Directory.Exists(_uploadsPhysicalPath))
                {
                    Directory.CreateDirectory(_uploadsPhysicalPath);
                }

                var currentId = _nextId;
                var safeFileName = $"deposit-{currentId}{extension.ToLowerInvariant()}";
                var physicalFilePath = Path.Combine(_uploadsPhysicalPath, safeFileName);

                using (var stream = new FileStream(physicalFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    receiptFile.CopyTo(stream);
                }

                _deposits.Add(new DepositRequest
                {
                    Id = currentId,
                    Amount = amount,
                    ReceiptFileName = safeFileName,
                    RequestedAtUtc = DateTime.UtcNow,
                    Status = DepositStatus.PendienteValidacion
                });

                _nextId++;
            }

            return true;
        }
    }
}