using PortfolioOrderApp.Models;

namespace PortfolioOrderApp.Services
{
    public interface IInstrumentCatalogService
    {
        IReadOnlyList<Instrument> GetInstruments();
        Instrument? GetById(int id);
    }
}