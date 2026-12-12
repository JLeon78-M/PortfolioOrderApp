using PortfolioOrderApp.Models;

namespace PortfolioOrderApp.Services
{
    public interface IDepositRequestService
    {
        List<DepositRequest> GetAll();
        bool TryCreateDeposit(decimal amount, IFormFile? receiptFile, out string? error);
    }
}