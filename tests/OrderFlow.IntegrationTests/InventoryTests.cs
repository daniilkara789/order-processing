using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

using Inventory.Api.Domain;
using Inventory.Api.Persistence;

using Messaging;
using Messaging.Contracts.Inventory;
using Messaging.Inbox;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using ServiceDefaults.Security;

using TestSupport;

using Xunit;

namespace OrderFlow.IntegrationTests
{
    public class InventoryTests : IClassFixture<InventoryFixture>
    {
        private const string RESERVED = "inventory.stock-reserved";
        private const string FAILED = "inventory.stock-reservation-failed";
        private const string RELEASED = "inventory.stock-released";

        private readonly InventoryFixture _fixture;

        public InventoryTests(InventoryFixture fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task Reserve_WithOneMissingLine_ReservesNothing()
        {
            Guid availableId = await AddStockAsync(10);
            Guid shortId = await AddStockAsync(1);
            Guid orderId = Guid.NewGuid();

            await _fixture.ProcessAsync(CreateReserveStock(orderId, (availableId, 5), (shortId, 2)));

            Assert.Equal(10, await GetStockAsync(availableId));
            Assert.Equal(1, await GetStockAsync(shortId));
            Assert.Equal(new[] { FAILED }, await _fixture.GetSentMessagesAsync(orderId));
        }

        [Fact]
        public async Task ReserveAndRelease_ReturnStockOnce()
        {
            Guid productId = await AddStockAsync(10);
            Guid orderId = Guid.NewGuid();

            await _fixture.ProcessAsync(CreateReserveStock(orderId, (productId, 4)));
            Assert.Equal(6, await GetStockAsync(productId));

            // Two different commands, so the inbox does not help here
            await _fixture.ProcessAsync(new ReleaseStock { OrderId = orderId });
            await _fixture.ProcessAsync(new ReleaseStock { OrderId = orderId });

            Assert.Equal(10, await GetStockAsync(productId));
            Assert.Equal(new[] { RESERVED, RELEASED, RELEASED }, await _fixture.GetSentMessagesAsync(orderId));
        }

        [Fact]
        public async Task Release_BeforeReserve_ForbidsReservation()
        {
            Guid productId = await AddStockAsync(10);
            Guid orderId = Guid.NewGuid();

            await _fixture.ProcessAsync(new ReleaseStock { OrderId = orderId });
            await _fixture.ProcessAsync(CreateReserveStock(orderId, (productId, 4)));

            Assert.Equal(10, await GetStockAsync(productId));
            Assert.Equal(new[] { RELEASED }, await _fixture.GetSentMessagesAsync(orderId));
        }

        [Fact]
        public async Task SameMessage_DeliveredInParallel_IsHandledOnce()
        {
            Guid productId = await AddStockAsync(10);
            Guid orderId = Guid.NewGuid();
            IncomingMessage message = TestMessage.Create(CreateReserveStock(orderId, (productId, 3)));

            await Task.WhenAll(Enumerable.Range(0, 5).Select(index => _fixture.ProcessAsync(message)));

            Assert.Equal(7, await GetStockAsync(productId));
            Assert.Equal(new[] { RESERVED }, await _fixture.GetSentMessagesAsync(orderId));
        }

        [Fact]
        public async Task ParallelOrders_DoNotOversell()
        {
            Guid firstId = await AddStockAsync(20);
            Guid secondId = await AddStockAsync(20);
            List<Guid> orderIds = Enumerable.Range(0, 10).Select(index => Guid.NewGuid()).ToList();

            // The products go in a different order, without ordered locks it would be a deadlock
            await Task.WhenAll(orderIds.Select((orderId, index) => _fixture.ProcessAsync(index % 2 == 0
                ? CreateReserveStock(orderId, (firstId, 5), (secondId, 5))
                : CreateReserveStock(orderId, (secondId, 5), (firstId, 5)))));

            List<string> answers = new List<string>();
            for (int i = 0; i < orderIds.Count; i++)
            {
                answers.AddRange(await _fixture.GetSentMessagesAsync(orderIds[i]));
            }

            Assert.Equal(0, await GetStockAsync(firstId));
            Assert.Equal(0, await GetStockAsync(secondId));
            Assert.Equal(4, answers.Count(answer => answer == RESERVED));
            Assert.Equal(6, answers.Count(answer => answer == FAILED));
        }

        [Theory]
        [InlineData("inventory.reserve-stock", "not json")]
        [InlineData("inventory.reserve-stock", "null")]
        [InlineData("inventory.reserve-stock", "{}")]
        [InlineData("unknown", "{}")]
        public async Task UnreadableMessage_IsRejected(string name, string body)
        {
            IncomingMessage message = new IncomingMessage(Guid.NewGuid(), name, System.Text.Encoding.UTF8.GetBytes(body));

            await Assert.ThrowsAsync<UnreadableMessageException>(() => _fixture.ProcessAsync(message));
        }

        [Fact]
        public async Task Stock_IsVisibleOnlyToAdmin()
        {
            string url = "/api/stock";

            Assert.Equal(HttpStatusCode.Unauthorized, await _fixture.GetStatusAsync(url, null));
            Assert.Equal(HttpStatusCode.Forbidden, await _fixture.GetStatusAsync(url, TestTokens.Create(Guid.NewGuid(), Roles.CUSTOMER)));
            Assert.Equal(HttpStatusCode.OK, await _fixture.GetStatusAsync(url, TestTokens.Create(Guid.NewGuid(), Roles.ADMIN)));
        }

        [Fact]
        public async Task WithoutKeysOfIdentity_NobodyIsLetIn()
        {
            await using ServiceFactory<Inventory.Api.Program> service = new ServiceFactory<Inventory.Api.Program>(
                new Dictionary<string, string>
                {
                    [ServiceFactorySettings.AUTHORITY_KEY] = "http://localhost:1",
                    [ServiceFactorySettings.RABBIT_MQ_KEY] = ServiceFactorySettings.UNAVAILABLE_RABBIT_MQ,
                    [ServiceFactorySettings.APPLY_MIGRATIONS_KEY] = "false",
                    ["ConnectionStrings:InventoryDb"] = "Host=localhost;Port=1"
                });
            using HttpClient client = service.CreateClient();
            client.Authorize(TestTokens.Create(Guid.NewGuid(), Roles.ADMIN));

            HttpResponseMessage response = await client.GetAsync("/api/stock", TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        private static ReserveStock CreateReserveStock(Guid orderId, params (Guid ProductId, int Quantity)[] lines)
        {
            return new ReserveStock
            {
                OrderId = orderId,
                Lines = lines.Select(line => new StockLine { ProductId = line.ProductId, Quantity = line.Quantity }).ToList()
            };
        }

        private async Task<Guid> AddStockAsync(int quantity)
        {
            await using AsyncServiceScope scope = _fixture.Services.CreateAsyncScope();
            InventoryDbContext dbContext = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            StockItem item = new StockItem(Guid.NewGuid(), "TEST", quantity);
            dbContext.StockItems.Add(item);
            await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

            return item.ProductId;
        }

        private async Task<int> GetStockAsync(Guid productId)
        {
            await using AsyncServiceScope scope = _fixture.Services.CreateAsyncScope();
            InventoryDbContext dbContext = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();

            return await dbContext.StockItems
                .Where(item => item.ProductId == productId)
                .Select(item => item.AvailableQuantity)
                .SingleAsync(TestContext.Current.CancellationToken);
        }
    }
}
