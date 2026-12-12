using PortfolioOrderApp.Helpers;

namespace PortfolioOrderApp.Models
{
    public class Instrument
    {
        public int Id { get; set; }
        public string Ticker { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public AssetType AssetType { get; set; }
        public decimal Price { get; set; }
    }
}