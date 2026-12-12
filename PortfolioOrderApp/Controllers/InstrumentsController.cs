using Microsoft.AspNetCore.Mvc;
using PortfolioOrderApp.Services;

namespace PortfolioOrderApp.Controllers
{
    public class InstrumentsController : Controller
    {
        private readonly IInstrumentCatalogService _catalogService;

        public InstrumentsController(IInstrumentCatalogService catalogService)
        {
            _catalogService = catalogService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            var instruments = _catalogService.GetInstruments();
            return View(instruments);
        }
    }
}