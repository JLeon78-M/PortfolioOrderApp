using PortfolioOrderApp.Helpers;

namespace PortfolioOrderApp.Models
{
    public class OrderLine
    {
        public int InstrumentId { get; set; }
        public string Ticker { get; set; } = string.Empty;
        public OrderSide Side { get; set; }
        public int Quantity { get; set; }
    }
}