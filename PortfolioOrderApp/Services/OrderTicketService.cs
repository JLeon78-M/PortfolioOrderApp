using System.Text.Json;
using PortfolioOrderApp.Helpers;
using PortfolioOrderApp.Infrastructure;
using PortfolioOrderApp.Models;

namespace PortfolioOrderApp.Services
{
    public class OrderTicketService : IOrderTicketService
    {
        private const string SessionKey = "CurrentOrderTicket";

        private static readonly List<OrderLine> _confirmedOrders = new();
        private static readonly object _confirmedLock = new();

        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IInstrumentCatalogService _catalogService;
        private readonly IComplianceAuditLogger _auditLogger;

        public OrderTicketService(
            IHttpContextAccessor httpContextAccessor,
            IInstrumentCatalogService catalogService,
            IComplianceAuditLogger auditLogger)
        {
            _httpContextAccessor = httpContextAccessor;
            _catalogService = catalogService;
            _auditLogger = auditLogger;
        }

        private ISession Session =>
            _httpContextAccessor.HttpContext?.Session
            ?? throw new InvalidOperationException("No hay una sesión HTTP activa disponible.");

        public List<OrderLine> GetDraft()
        {
            var json = Session.GetString(SessionKey);
            if (string.IsNullOrEmpty(json))
            {
                var emptyDraft = new List<OrderLine>();
                SaveDraft(emptyDraft);
                return emptyDraft;
            }

            return JsonSerializer.Deserialize<List<OrderLine>>(json) ?? new List<OrderLine>();
        }

        public void AddLine(int instrumentId, OrderSide side, int quantity)
        {
            if (quantity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(quantity), "La cantidad debe ser mayor a cero.");
            }

            if (!Enum.IsDefined(typeof(OrderSide), side))
            {
                throw new ArgumentException("El lado de la orden no es válido.", nameof(side));
            }

            var instrument = _catalogService.GetById(instrumentId)
                ?? throw new InvalidOperationException($"El instrumento con Id {instrumentId} no existe en el catálogo.");

            var draft = GetDraft();
            draft.Add(new OrderLine
            {
                InstrumentId = instrument.Id,
                Ticker = instrument.Ticker, // Ticker autoritativo resuelto desde el servidor
                Side = side,
                Quantity = quantity
            });

            SaveDraft(draft);
        }

        public decimal GetEstimatedTotal()
        {
            var draft = GetDraft();
            return draft.Sum(line =>
            {
                var instrument = _catalogService.GetById(line.InstrumentId);
                return instrument is null ? 0m : line.Quantity * instrument.Price;
            });
        }

        public void ConfirmTicket()
        {
            var draft = GetDraft();
            if (draft.Count == 0)
            {
                return;
            }

            foreach (var line in draft)
            {
                var instrument = _catalogService.GetById(line.InstrumentId);
                var authoritativeTicker = instrument?.Ticker ?? line.Ticker;

                lock (_confirmedLock)
                {
                    _confirmedOrders.Add(new OrderLine
                    {
                        InstrumentId = line.InstrumentId,
                        Ticker = authoritativeTicker,
                        Side = line.Side,
                        Quantity = line.Quantity
                    });
                }

                _auditLogger.LogOrderConfirmation(authoritativeTicker, line.Side, line.Quantity);
            }

            SaveDraft(new List<OrderLine>());
        }

        private void SaveDraft(List<OrderLine> draft)
        {
            var json = JsonSerializer.Serialize(draft);
            Session.SetString(SessionKey, json);
        }
    }
}