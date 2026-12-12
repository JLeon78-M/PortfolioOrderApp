using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Moq;
using PortfolioOrderApp.Helpers;
using PortfolioOrderApp.Infrastructure;
using PortfolioOrderApp.Models;
using PortfolioOrderApp.Services;
using Xunit;

namespace PortfolioOrderApp.Tests
{
    public class OrderTicketServiceTests
    {
        private const string SessionKey = "CurrentOrderTicket";

        private readonly FakeHttpSession _session;
        private readonly Mock<IHttpContextAccessor> _httpContextAccessorMock;
        private readonly Mock<IInstrumentCatalogService> _catalogServiceMock;
        private readonly Mock<IComplianceAuditLogger> _auditLoggerMock;
        private readonly OrderTicketService _sut;

        public OrderTicketServiceTests()
        {
            _session = new FakeHttpSession();

            var httpContext = new DefaultHttpContext
            {
                Session = _session
            };

            _httpContextAccessorMock = new Mock<IHttpContextAccessor>();
            _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

            _catalogServiceMock = new Mock<IInstrumentCatalogService>();
            _auditLoggerMock = new Mock<IComplianceAuditLogger>();

            _sut = new OrderTicketService(
                _httpContextAccessorMock.Object,
                _catalogServiceMock.Object,
                _auditLoggerMock.Object);
        }

        [Fact]
        public void AddLine_ValidInstrumentAndPositiveQuantity_PersistsLineInSessionWithAuthoritativeTicker()
        {
            // Arrange
            var apple = new Instrument
            {
                Id = 1,
                Ticker = "AAPL",
                Name = "Apple Inc.",
                AssetType = AssetType.Accion,
                Price = 195.30m
            };
            _catalogServiceMock.Setup(c => c.GetById(1)).Returns(apple);

            // Act
            _sut.AddLine(instrumentId: 1, side: OrderSide.Compra, quantity: 5);

            // Assert
            var draft = _sut.GetDraft();
            var line = Assert.Single(draft);
            Assert.Equal(1, line.InstrumentId);
            Assert.Equal("AAPL", line.Ticker);
            Assert.Equal(OrderSide.Compra, line.Side);
            Assert.Equal(5, line.Quantity);

            // Verifica persistencia real serializada en ISession
            var rawJson = _session.GetString(SessionKey);
            Assert.False(string.IsNullOrWhiteSpace(rawJson));
            var deserialized = JsonSerializer.Deserialize<List<OrderLine>>(rawJson);
            Assert.NotNull(deserialized);
            Assert.Single(deserialized);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-50)]
        public void AddLine_ZeroOrNegativeQuantity_ThrowsArgumentOutOfRangeExceptionAndDoesNotModifySession(int invalidQuantity)
        {
            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _sut.AddLine(instrumentId: 1, side: OrderSide.Compra, quantity: invalidQuantity));

            Assert.Empty(_sut.GetDraft());
            _catalogServiceMock.Verify(c => c.GetById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void AddLine_NonExistentInstrument_ThrowsInvalidOperationExceptionAndDoesNotModifySession()
        {
            // Arrange
            _catalogServiceMock.Setup(c => c.GetById(999)).Returns((Instrument?)null);

            // Act & Assert
            var ex = Assert.Throws<InvalidOperationException>(() =>
                _sut.AddLine(instrumentId: 999, side: OrderSide.Venta, quantity: 3));

            Assert.Contains("999", ex.Message);
            Assert.Empty(_sut.GetDraft());
        }

        [Fact]
        public void GetEstimatedTotal_MultipleLinesInDraft_ReturnsSumOfQuantityTimesCatalogPrice()
        {
            // Arrange
            var aapl = new Instrument { Id = 1, Ticker = "AAPL", Price = 195.30m, AssetType = AssetType.Accion };
            var tlt = new Instrument { Id = 2, Ticker = "TLT", Price = 92.15m, AssetType = AssetType.ETF };

            _catalogServiceMock.Setup(c => c.GetById(1)).Returns(aapl);
            _catalogServiceMock.Setup(c => c.GetById(2)).Returns(tlt);

            _sut.AddLine(1, OrderSide.Compra, 2); // 2 * 195.30 = 390.60
            _sut.AddLine(2, OrderSide.Venta, 4);  // 4 * 92.15  = 368.60

            // Act
            var total = _sut.GetEstimatedTotal();

            // Assert
            Assert.Equal(759.20m, total);
        }

        [Fact]
        public void ConfirmTicket_WithDraftLines_LogsEachLineToAuditLoggerAndClearsSession()
        {
            // Arrange
            var aapl = new Instrument { Id = 1, Ticker = "AAPL", Price = 195.30m, AssetType = AssetType.Accion };
            var vwo = new Instrument { Id = 3, Ticker = "VWO", Price = 44.80m, AssetType = AssetType.ETF };

            _catalogServiceMock.Setup(c => c.GetById(1)).Returns(aapl);
            _catalogServiceMock.Setup(c => c.GetById(3)).Returns(vwo);

            _sut.AddLine(1, OrderSide.Compra, 10);
            _sut.AddLine(3, OrderSide.Venta, 25);

            // Act
            _sut.ConfirmTicket();

            // Assert: cada línea quedó registrada en auditoría con sus parámetros exactos
            _auditLoggerMock.Verify(
                a => a.LogOrderConfirmation("AAPL", OrderSide.Compra, 10),
                Times.Once);
            _auditLoggerMock.Verify(
                a => a.LogOrderConfirmation("VWO", OrderSide.Venta, 25),
                Times.Once);
            _auditLoggerMock.VerifyNoOtherCalls();

            // Assert: el borrador en sesión quedó vacío después de confirmar
            Assert.Empty(_sut.GetDraft());
            Assert.Equal(0m, _sut.GetEstimatedTotal());
        }

        [Fact]
        public void ConfirmTicket_WhenDraftIsEmpty_DoesNotCallAuditLogger()
        {
            // Act
            _sut.ConfirmTicket();

            // Assert
            _auditLoggerMock.Verify(
                a => a.LogOrderConfirmation(It.IsAny<string>(), It.IsAny<OrderSide>(), It.IsAny<int>()),
                Times.Never);
        }

        /// <summary>
        /// Implementación en memoria de ISession para probar GetString/SetString sin servidor HTTP.
        /// </summary>
        private sealed class FakeHttpSession : ISession
        {
            private readonly Dictionary<string, byte[]> _store = new();

            public string Id { get; } = Guid.NewGuid().ToString();
            public bool IsAvailable => true;
            public IEnumerable<string> Keys => _store.Keys;

            public void Clear() => _store.Clear();

            public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

            public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

            public void Remove(string key) => _store.Remove(key);

            public void Set(string key, byte[] value) => _store[key] = value;

            public bool TryGetValue(string key, [NotNullWhen(true)] out byte[]? value) =>
                _store.TryGetValue(key, out value);
        }
    }
}