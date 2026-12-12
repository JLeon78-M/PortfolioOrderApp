using PortfolioOrderApp.Helpers;

namespace PortfolioOrderApp.Models
{
    public class DepositRequest
    {
        public int Id { get; set; }
        public decimal Amount { get; set; }
        public string ReceiptFileName { get; set; } = string.Empty;
        public DateTime RequestedAtUtc { get; set; }
        public DepositStatus Status { get; set; } = DepositStatus.PendienteValidacion;
    }
}