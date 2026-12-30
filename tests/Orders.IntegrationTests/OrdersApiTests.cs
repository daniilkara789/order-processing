using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

using Messaging.Contracts.Inventory;
using Messaging.Contracts.Payments;
using Messaging.Inbox;
using Messaging.Outbox;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Orders.Application.Abstractions;
using Orders.Application.Contracts;
using Orders.Application.Exceptions;
using Orders.Domain.Entities;
using Orders.Domain.Enums;
using Orders.Infrastructure.Persistence;

using TestSupport;

using Xunit;

namespace Orders.IntegrationTests
{
    public class OrdersApiTests : IClassFixture<OrdersApiFactory>
    {
        private const string ORDERS_URL = "/api/orders";
        private const string RESERVE_STOCK = "inventory.reserve-stock";
        private const string RELEASE_STOCK = "inventory.release-stock";
        private const string PROCESS_PAYMENT = "payments.process-payment";
        private const string CANCEL_PAYMENT = "payments.cancel-payment";

        private static readonly Guid _keyboardId = new Guid("0197a000-0000-7000-8000-000000000001");
        private static readonly Guid _mouseId = new Guid("0197a000-0000-7000-8000-000000000002");
        private static readonly Guid _inactiveProductId = new Guid("0197a000-0000-7000-8000-000000000004");
        private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly OrdersApiFactory _factory;
        private readonly HttpClient _client;

        public OrdersApiTests(OrdersApiFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task GetProducts_ReturnsOnlyActive()
        {
            List<ProductResponse>? products = await _client.GetFromJsonAsync<List<ProductResponse>>(
                "/api/products", _jsonOptions, TestContext.Current.CancellationToken);

            Assert.NotNull(products);
            Assert.Equal(3, products.Count);
            Assert.DoesNotContain(products, product => product.Id == _inactiveProductId);
        }

        [Fact]
        public async Task CreateOrder_UsesCatalogPricesAndCanBeRead()
        {
            HttpResponseMessage response = await PostOrderAsync(Guid.NewGuid(), (_keyboardId, 2), (_mouseId, 1));

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            Assert.NotNull(response.Headers.Location);

            OrderResponse order = await ReadAsync<OrderResponse>(await _client.GetAsync(
                response.Headers.Location, TestContext.Current.CancellationToken));

            Assert.Equal(219.30m, order.TotalAmount);
            Assert.Equal(OrderStatus.Pending, order.Status);
            Assert.Equal(2, order.Items.Count);
        }

        [Fact]
        public async Task CreateOrder_WithInactiveProduct_ReturnsNotFound()
        {
            HttpResponseMessage response = await PostOrderAsync(Guid.NewGuid(), (_inactiveProductId, 1));

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Theory]
        [InlineData("{}")]
        [InlineData("{\"customerId\":\"0197a000-0000-7000-8000-0000000000aa\",\"items\":[]}")]
        [InlineData("{\"customerId\":\"0197a000-0000-7000-8000-0000000000aa\",\"items\":null}")]
        [InlineData("{\"customerId\":\"0197a000-0000-7000-8000-0000000000aa\",\"items\":[null]}")]
        [InlineData("not json")]
        public async Task CreateOrder_WithInvalidBody_ReturnsBadRequest(string body)
        {
            using StringContent content = new StringContent(body, Encoding.UTF8, "application/json");

            HttpResponseMessage response = await _client.PostAsync(ORDERS_URL, content, TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }

        [Fact]
        public async Task Order_GoesThroughWholeLifecycle()
        {
            OrderResponse order = await CreateOrderAsync(Guid.NewGuid());

            Assert.Equal(HttpStatusCode.Conflict, (await PostActionAsync(order.Id, "ship")).StatusCode);
            await ProcessAsync(new StockReserved { OrderId = order.Id });
            Assert.Equal(OrderStatus.Pending, (await GetOrderAsync(order.Id)).Status);
            await ProcessAsync(new PaymentSucceeded { OrderId = order.Id });
            Assert.Equal(OrderStatus.Confirmed, (await GetOrderAsync(order.Id)).Status);
            Assert.Equal(new[] { RESERVE_STOCK, PROCESS_PAYMENT }, await GetSentMessagesAsync(order.Id));

            Assert.Equal(OrderStatus.Shipped, (await ReadAsync<OrderResponse>(await PostActionAsync(order.Id, "ship"))).Status);
            Assert.Equal(HttpStatusCode.Conflict, (await PostActionAsync(order.Id, "cancel")).StatusCode);
            Assert.Equal(OrderStatus.Completed, (await ReadAsync<OrderResponse>(await PostActionAsync(order.Id, "complete"))).Status);
        }

        [Fact]
        public async Task StockReservationFailed_CancelsOrderWithReason()
        {
            OrderResponse order = await CreateOrderAsync(Guid.NewGuid());

            await ProcessAsync(new StockReservationFailed { OrderId = order.Id, Reason = "No stock." });

            OrderResponse cancelled = await GetOrderAsync(order.Id);
            Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
            Assert.Equal("No stock.", cancelled.CancellationReason);
            Assert.Equal(new[] { RESERVE_STOCK }, await GetSentMessagesAsync(order.Id));
        }

        [Fact]
        public async Task PaymentFailed_CancelsOrderAndReleasesStock()
        {
            OrderResponse order = await CreateOrderAsync(Guid.NewGuid());

            await ProcessAsync(new StockReserved { OrderId = order.Id });
            await ProcessAsync(new PaymentFailed { OrderId = order.Id, Reason = "Declined." });

            OrderResponse cancelled = await GetOrderAsync(order.Id);
            Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
            Assert.Equal("Declined.", cancelled.CancellationReason);
            Assert.Equal(new[] { RESERVE_STOCK, PROCESS_PAYMENT, RELEASE_STOCK }, await GetSentMessagesAsync(order.Id));
        }

        [Fact]
        public async Task Cancel_WhileStockIsReserved_IgnoresLateReservation()
        {
            OrderResponse order = await CreateOrderAsync(Guid.NewGuid());

            await ReadAsync<OrderResponse>(await PostActionAsync(order.Id, "cancel"));
            await ProcessAsync(new StockReserved { OrderId = order.Id });

            Assert.Equal(OrderStatus.Cancelled, (await GetOrderAsync(order.Id)).Status);
            Assert.Equal(new[] { RESERVE_STOCK, RELEASE_STOCK }, await GetSentMessagesAsync(order.Id));
        }

        [Fact]
        public async Task Cancel_WhilePaymentIsProcessed_CancelsPaymentAndIgnoresLateSuccess()
        {
            OrderResponse order = await CreateOrderAsync(Guid.NewGuid());

            await ProcessAsync(new StockReserved { OrderId = order.Id });
            await ReadAsync<OrderResponse>(await PostActionAsync(order.Id, "cancel"));
            await ProcessAsync(new PaymentSucceeded { OrderId = order.Id });

            Assert.Equal(OrderStatus.Cancelled, (await GetOrderAsync(order.Id)).Status);
            Assert.Equal(
                new[] { RESERVE_STOCK, PROCESS_PAYMENT, RELEASE_STOCK, CANCEL_PAYMENT },
                await GetSentMessagesAsync(order.Id));
        }

        [Fact]
        public async Task ChangeStatus_OfUnknownOrder_ReturnsNotFound()
        {
            HttpResponseMessage response = await PostActionAsync(Guid.NewGuid(), "ship");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task GetOrders_FiltersAndPaginates()
        {
            Guid customerId = Guid.NewGuid();
            for (int i = 0; i < 3; i++)
            {
                await CreateOrderAsync(customerId);
            }

            OrderResponse cancelled = await CreateOrderAsync(customerId);
            await ReadAsync<OrderResponse>(await PostActionAsync(cancelled.Id, "cancel"));
            await CreateOrderAsync(Guid.NewGuid());

            PagedResponse<OrderSummaryResponse> firstPage = await GetPageAsync($"customerId={customerId}&status=Pending&page=1&pageSize=2");
            PagedResponse<OrderSummaryResponse> secondPage = await GetPageAsync($"customerId={customerId}&status=Pending&page=2&pageSize=2");

            Assert.Equal(3, firstPage.TotalCount);
            Assert.Equal(2, firstPage.Items.Count);
            Assert.Single(secondPage.Items);
            Assert.Equal(3, firstPage.Items.Concat(secondPage.Items).DistinctBy(order => order.Id).Count());
        }

        [Theory]
        [InlineData("page=0")]
        [InlineData("pageSize=1000")]
        [InlineData("status=Unknown")]
        [InlineData("status=99")]
        public async Task GetOrders_WithInvalidQuery_ReturnsBadRequest(string query)
        {
            HttpResponseMessage response = await _client.GetAsync($"{ORDERS_URL}?{query}", TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task ConcurrentStatusChange_SecondWriterGetsConflict()
        {
            OrderResponse created = await CreateOrderAsync(Guid.NewGuid());
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;

            await using AsyncServiceScope firstScope = _factory.Services.CreateAsyncScope();
            await using AsyncServiceScope secondScope = _factory.Services.CreateAsyncScope();
            Order? first = await firstScope.ServiceProvider.GetRequiredService<IOrderRepository>().GetByIdAsync(created.Id, cancellationToken);
            Order? second = await secondScope.ServiceProvider.GetRequiredService<IOrderRepository>().GetByIdAsync(created.Id, cancellationToken);

            first!.Confirm(DateTimeOffset.UtcNow);
            second!.Cancel("Test reason.", DateTimeOffset.UtcNow);
            await firstScope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken);

            await Assert.ThrowsAsync<ConcurrencyConflictException>(
                () => secondScope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken));
        }

        [Theory]
        [InlineData("/health/live")]
        [InlineData("/health/ready")]
        public async Task HealthChecks_ReturnOk(string url)
        {
            HttpResponseMessage response = await _client.GetAsync(url, TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        private Task<HttpResponseMessage> PostOrderAsync(Guid customerId, params (Guid ProductId, int Quantity)[] items)
        {
            CreateOrderRequest request = new CreateOrderRequest
            {
                CustomerId = customerId,
                Items = items
                    .Select(item => new CreateOrderItemRequest { ProductId = item.ProductId, Quantity = item.Quantity })
                    .ToList()
            };

            return _client.PostAsJsonAsync(ORDERS_URL, request, TestContext.Current.CancellationToken);
        }

        private async Task<OrderResponse> CreateOrderAsync(Guid customerId)
        {
            return await ReadAsync<OrderResponse>(await PostOrderAsync(customerId, (_keyboardId, 1)));
        }

        private Task<HttpResponseMessage> PostActionAsync(Guid orderId, string action)
        {
            return _client.PostAsync($"{ORDERS_URL}/{orderId}/{action}", null, TestContext.Current.CancellationToken);
        }

        private async Task<OrderResponse> GetOrderAsync(Guid orderId)
        {
            return await ReadAsync<OrderResponse>(
                await _client.GetAsync($"{ORDERS_URL}/{orderId}", TestContext.Current.CancellationToken));
        }

        private Task ProcessAsync<TMessage>(TMessage message)
            where TMessage : class
        {
            return _factory.Services.GetRequiredService<IMessageProcessor>()
                .ProcessAsync(TestMessage.Create(message), TestContext.Current.CancellationToken);
        }

        private async Task<List<string>> GetSentMessagesAsync(Guid orderId)
        {
            await using AsyncServiceScope scope = _factory.Services.CreateAsyncScope();
            OrdersDbContext dbContext = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
            string orderIdText = orderId.ToString();

            return await dbContext.Set<OutboxMessage>()
                .Where(message => message.Payload.Contains(orderIdText))
                .OrderBy(message => message.Id)
                .Select(message => message.Name)
                .ToListAsync(TestContext.Current.CancellationToken);
        }

        private async Task<PagedResponse<OrderSummaryResponse>> GetPageAsync(string query)
        {
            return await ReadAsync<PagedResponse<OrderSummaryResponse>>(
                await _client.GetAsync($"{ORDERS_URL}?{query}", TestContext.Current.CancellationToken));
        }

        private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
        {
            response.EnsureSuccessStatusCode();
            T? content = await response.Content.ReadFromJsonAsync<T>(_jsonOptions, TestContext.Current.CancellationToken);

            return content ?? throw new InvalidOperationException("Response body is empty.");
        }
    }
}
