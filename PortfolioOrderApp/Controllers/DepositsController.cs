using Microsoft.AspNetCore.Mvc;
using PortfolioOrderApp.Services;

namespace PortfolioOrderApp.Controllers
{
    public class DepositsController : Controller
    {
        private readonly IDepositRequestService _depositService;

        public DepositsController(IDepositRequestService depositService)
        {
            _depositService = depositService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            var deposits = _depositService.GetAll();
            return View(deposits);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(decimal amount, IFormFile? receiptFile)
        {
            if (!_depositService.TryCreateDeposit(amount, receiptFile, out var error))
            {
                ModelState.AddModelError(string.Empty, error ?? "Error al procesar la solicitud de depósito.");
                return View(nameof(Index), _depositService.GetAll());
            }

            TempData["SuccessMessage"] = "Solicitud de depósito registrada correctamente.";
            return RedirectToAction(nameof(Index));
        }
    }
}