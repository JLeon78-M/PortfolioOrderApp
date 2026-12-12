using System.Diagnostics;

namespace PortfolioOrderApp.Infrastructure
{
    public class ComplianceTraceMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ComplianceTraceMiddleware> _logger;

        public ComplianceTraceMiddleware(
            RequestDelegate next,
            ILogger<ComplianceTraceMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                await _next(context);
            }
            finally
            {
                sw.Stop();
                _logger.LogInformation(
                    "{Method} {Path} respondió {StatusCode} en {ElapsedMilliseconds} ms",
                    context.Request.Method,
                    context.Request.Path,
                    context.Response.StatusCode,
                    sw.ElapsedMilliseconds);
            }
        }
    }
}