using PortfolioOrderApp.Helpers;
using PortfolioOrderApp.Models;

namespace PortfolioOrderApp.Services
{
    public interface IOrderTicketService
    {
        List<OrderLine> GetDraft();
        void AddLine(int instrumentId, OrderSide side, int quantity);
        decimal GetEstimatedTotal();
        void ConfirmTicket();
    }
}