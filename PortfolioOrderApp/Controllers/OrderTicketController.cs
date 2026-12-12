using Microsoft.AspNetCore.Mvc;
using PortfolioOrderApp.Helpers;
using PortfolioOrderApp.Services;

namespace PortfolioOrderApp.Controllers
{
    public class OrderTicketController : Controller
    {
        private readonly IOrderTicketService _ticketService;
        private readonly IInstrumentCatalogService _catalogService;

        public OrderTicketController(
            IOrderTicketService ticketService,
            IInstrumentCatalogService catalogService)
        {
            _ticketService = ticketService;
            _catalogService = catalogService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            var draft = _ticketService.GetDraft();
            ViewBag.EstimatedTotal = _ticketService.GetEstimatedTotal();
            ViewBag.Instruments = _catalogService.GetInstruments();
            return View(draft);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Add(int instrumentId, OrderSide side, int quantity)
        {
            try
            {
                _ticketService.AddLine(instrumentId, side, quantity);
                TempData["SuccessMessage"] = "Línea agregada a la orden en curso.";
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Confirm()
        {
            var draft = _ticketService.GetDraft();
            if (draft.Count == 0)
            {
                TempData["ErrorMessage"] = "No hay líneas en el borrador para confirmar.";
                return RedirectToAction(nameof(Index));
            }

            _ticketService.ConfirmTicket();
            TempData["SuccessMessage"] = "Orden confirmada y registrada en auditoría.";
            return RedirectToAction(nameof(Index));
        }
    }
}