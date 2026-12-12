using PortfolioOrderApp.Helpers;

namespace PortfolioOrderApp.Infrastructure
{
    public class ComplianceAuditLogger : IComplianceAuditLogger
    {
        private readonly string _logFilePath;
        private readonly object _fileLock = new();

        public ComplianceAuditLogger(IWebHostEnvironment environment)
        {
            var appDataPath = Path.Combine(environment.ContentRootPath, "App_Data");
            _logFilePath = Path.Combine(appDataPath, "compliance_audit.log");
        }

        public void LogOrderConfirmation(string ticker, OrderSide side, int quantity)
        {
            var line = $"{DateTime.UtcNow:o} - Orden confirmada: {side} {ticker} x{quantity}{Environment.NewLine}";

            lock (_fileLock)
            {
                var directory = Path.GetDirectoryName(_logFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.AppendAllText(_logFilePath, line);
            }
        }
    }
}