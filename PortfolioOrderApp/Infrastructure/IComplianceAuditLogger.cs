using PortfolioOrderApp.Helpers;

namespace PortfolioOrderApp.Infrastructure
{
    public interface IComplianceAuditLogger
    {
        void LogOrderConfirmation(string ticker, OrderSide side, int quantity);
    }
}