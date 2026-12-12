using PortfolioOrderApp.Helpers;
using PortfolioOrderApp.Models;

namespace PortfolioOrderApp.Services
{
    public class InstrumentCatalogService : IInstrumentCatalogService
    {
        private readonly List<Instrument> _instruments = new()
        {
            new Instrument { Id = 1, Ticker = "AAPL", Name = "Apple Inc.", AssetType = AssetType.Accion, Price = 195.30m },
            new Instrument { Id = 2, Ticker = "TLT", Name = "iShares 20+ Year Treasury Bond ETF", AssetType = AssetType.ETF, Price = 92.15m },
            new Instrument { Id = 3, Ticker = "VWO", Name = "Vanguard FTSE Emerging Markets ETF", AssetType = AssetType.ETF, Price = 44.80m },
            new Instrument { Id = 4, Ticker = "BONO10Y", Name = "Bono soberano 10 anios", AssetType = AssetType.Bono, Price = 101.20m }
        };

        public IReadOnlyList<Instrument> GetInstruments() => _instruments.AsReadOnly();

        public Instrument? GetById(int id) => _instruments.FirstOrDefault(i => i.Id == id);
    }
}