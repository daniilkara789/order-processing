using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

using Inventory.Api.Contracts;

using Messaging;
using Messaging.Contracts.Inventory;
using Messaging.RabbitMq;

using Microsoft.Extensions.DependencyInjection;

using Orders.Application.Abstractions;
using Orders.Application.Contracts;
using Orders.Domain.Entities;
using Orders.Domain.Enums;

using Payments.Api.Contracts;
using Payments.Api.Domain;

using RabbitMQ.Client;

using Xunit;

namespace OrderFlow.IntegrationTests
{
    /// <summary>
    /// The tests of one class run one by one, so the stock can be compared before and after an order
    /// </summary>
    public class OrderFlowTests : IClassFixture<OrderFlowFixture>
    {
        private const string INVENTORY_ERROR_QUEUE = "inventory.error";
        private const string ORDERS_ERROR_QUEUE = "orders.error";

        private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan _pollInterval = TimeSpan.FromMilliseconds(100);
        private static readonly Guid _keyboardId = new Guid("0197a000-0000-7000-8000-000000000001");
        private static readonly Guid _monitorId = new Guid("0197a000-0000-7000-8000-000000000003");
        private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly OrderFlowFixture _fixture;

        public OrderFlowTests(OrderFlowFixture fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task Order_IsReservedPaidAndConfirmed()
        {
            int stockBefore = await GetStockAsync(_keyboardId);

            OrderResponse order = await CreateOrderAsync(_keyboardId, 2);
            await WaitForSagaAsync(order.Id, OrderSagaState.Completed);

            Assert.Equal(OrderStatus.Confirmed, (await GetOrderAsync(order.Id)).Status);
            Assert.Equal(stockBefore - 2, await GetStockAsync(_keyboardId));
            PaymentResponse? payment = await GetPaymentAsync(order.Id);
            Assert.Equal(PaymentStatus.Succeeded, payment?.Status);
            Assert.Equal(179.80m, payment?.Amount);
        }

        [Fact]
        public async Task Order_WithoutEnoughStock_IsCancelledAndNotCharged()
        {
            int stockBefore = await GetStockAsync(_monitorId);

            OrderResponse order = await CreateOrderAsync(_monitorId, stockBefore + 1);
            await WaitForSagaAsync(order.Id, OrderSagaState.Cancelled);

            OrderResponse cancelled = await GetOrderAsync(order.Id);
            Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
            Assert.Contains("Not enough stock", cancelled.CancellationReason, StringComparison.Ordinal);
            Assert.Equal(stockBefore, await GetStockAsync(_monitorId));
            Assert.Null(await GetPaymentAsync(order.Id));
        }

        [Fact]
        public async Task Order_WithDeclinedPayment_IsCancelledAndStockIsReturned()
        {
            int stockBefore = await GetStockAsync(_monitorId);

            OrderResponse order = await CreateOrderAsync(_monitorId, 5);
            await WaitForSagaAsync(order.Id, OrderSagaState.Cancelled);

            OrderResponse cancelled = await GetOrderAsync(order.Id);
            Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
            Assert.Contains("Payment declined", cancelled.CancellationReason, StringComparison.Ordinal);
            Assert.Equal(PaymentStatus.Declined, (await GetPaymentAsync(order.Id))?.Status);
            Assert.Equal(stockBefore, await GetStockAsync(_monitorId));
        }

        [Fact]
        public async Task ConfirmedOrder_Cancelled_IsRefundedAndStockIsReturned()
        {
            int stockBefore = await GetStockAsync(_keyboardId);
            OrderResponse order = await CreateOrderAsync(_keyboardId, 3);
            await WaitForSagaAsync(order.Id, OrderSagaState.Completed);

            await CancelOrderAsync(order.Id);
            await WaitForSagaAsync(order.Id, OrderSagaState.Cancelled);

            Assert.Equal(PaymentStatus.Refunded, (await GetPaymentAsync(order.Id))?.Status);
            Assert.Equal(stockBefore, await GetStockAsync(_keyboardId));
        }

        // The delays make the cancellation overtake the reservation, the payment or neither of them
        [Theory]
        [InlineData(0)]
        [InlineData(20)]
        [InlineData(50)]
        [InlineData(100)]
        [InlineData(150)]
        [InlineData(250)]
        public async Task Order_CancelledInProgress_LeavesNoStockAndNoCharge(int delayMilliseconds)
        {
            int stockBefore = await GetStockAsync(_keyboardId);
            OrderResponse order = await CreateOrderAsync(_keyboardId, 1);

            await Task.Delay(delayMilliseconds, TestContext.Current.CancellationToken);
            await CancelOrderAsync(order.Id);
            await WaitForSagaAsync(order.Id, OrderSagaState.Cancelled);

            // The original commands can still be on their way
            await Task.Delay(500, TestContext.Current.CancellationToken);
            Assert.Equal(OrderStatus.Cancelled, (await GetOrderAsync(order.Id)).Status);
            Assert.Equal(stockBefore, await GetStockAsync(_keyboardId));
            Assert.NotEqual(PaymentStatus.Succeeded, (await GetPaymentAsync(order.Id))?.Status);
        }

        [Fact]
        public async Task SameMessage_SentTwice_IsHandledOnce()
        {
            int stockBefore = await GetStockAsync(_keyboardId);
            string messageId = Guid.NewGuid().ToString();
            string body = MessageSerializer.Serialize(new ReserveStock
            {
                OrderId = Guid.NewGuid(),
                Lines = new List<StockLine> { new StockLine { ProductId = _keyboardId, Quantity = 1 } }
            });

            // Nobody waits for the answer, so it ends in the error queue of Orders: there is no such order
            await PublishAsync("inventory.reserve-stock", messageId, body);
            await PublishAsync("inventory.reserve-stock", messageId, body);
            await GetFromQueueAsync(ORDERS_ERROR_QUEUE);

            Assert.Equal(stockBefore - 1, await GetStockAsync(_keyboardId));
        }

        [Fact]
        public async Task UnreadableMessage_GoesToErrorQueueAndDoesNotBlockOthers()
        {
            string messageId = Guid.NewGuid().ToString();
            await PublishAsync("inventory.reserve-stock", messageId, "not json");

            BasicGetResult failed = await GetFromQueueAsync(INVENTORY_ERROR_QUEUE);
            Assert.Equal(messageId, failed.BasicProperties.MessageId);
            Assert.Equal("not json", Encoding.UTF8.GetString(failed.Body.Span));

            OrderResponse order = await CreateOrderAsync(_keyboardId, 1);
            await WaitForSagaAsync(order.Id, OrderSagaState.Completed);
        }

        [Fact]
        public async Task FailingMessage_IsRetriedAndThenGoesToErrorQueue()
        {
            string messageId = Guid.NewGuid().ToString();
            Stopwatch stopwatch = Stopwatch.StartNew();
            await PublishAsync(
                "inventory.stock-reserved",
                messageId,
                MessageSerializer.Serialize(new StockReserved { OrderId = Guid.NewGuid() }));

            BasicGetResult failed = await GetFromQueueAsync(ORDERS_ERROR_QUEUE);

            Assert.Equal(messageId, failed.BasicProperties.MessageId);
            TimeSpan minimalTime = OrderFlowFixture.retryDelay * (OrderFlowFixture.MAX_ATTEMPTS - 1);
            Assert.True(stopwatch.Elapsed >= minimalTime, $"There were too few attempts, only {stopwatch.Elapsed} passed.");
        }

        [Fact]
        public async Task Trace_ContinuesThroughAllServices()
        {
            // The HTTP client passes the trace of the test to the gateway
            using Activity clientActivity = new Activity("test") { ActivityTraceFlags = ActivityTraceFlags.Recorded };
            clientActivity.Start();
            ConcurrentQueue<string> operations = new ConcurrentQueue<string>();
            using ActivityListener listener = new ActivityListener
            {
                ShouldListenTo = source => source.Name == MessagingTelemetry.SOURCE_NAME,
                Sample = (ref ActivityCreationOptions<ActivityContext> options) => ActivitySamplingResult.AllData,
                ActivityStopped = activity =>
                {
                    if (activity.TraceId == clientActivity.TraceId)
                    {
                        operations.Enqueue(activity.OperationName);
                    }
                }
            };
            ActivitySource.AddActivityListener(listener);

            OrderResponse order = await CreateOrderAsync(_keyboardId, 1);
            await WaitForSagaAsync(order.Id, OrderSagaState.Completed);

            string[] expected = new[]
            {
                "publish inventory.reserve-stock",
                "process inventory.reserve-stock",
                "publish inventory.stock-reserved",
                "process inventory.stock-reserved",
                "publish payments.process-payment",
                "process payments.process-payment",
                "publish payments.payment-succeeded",
                "process payments.payment-succeeded"
            };
            await WaitAsync(
                () => Task.FromResult(string.Join(", ", operations)),
                value => operations.Count >= expected.Length,
                "Operations of the trace");
            Assert.Equal(expected.Order(StringComparer.Ordinal), operations.Order(StringComparer.Ordinal));
        }

        [Fact]
        public async Task CreatedOrder_HasAddressOfGateway()
        {
            HttpResponseMessage response = await _fixture.Customer.PostAsJsonAsync(
                "/api/orders", CreateRequest(_keyboardId, 1), TestContext.Current.CancellationToken);
            OrderResponse order = await ReadAsync<OrderResponse>(response);

            Assert.Equal(_fixture.Customer.BaseAddress?.Authority, response.Headers.Location?.Authority);
            await WaitForSagaAsync(order.Id, OrderSagaState.Completed);
        }

        private static async Task<T> WaitAsync<T>(Func<Task<T>> read, Func<T, bool> isReady, string description)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            while (true)
            {
                T value = await read();
                if (isReady(value))
                {
                    return value;
                }

                Assert.True(stopwatch.Elapsed < _timeout, $"{description}: not ready in {_timeout}, last value is {value}.");
                await Task.Delay(_pollInterval, TestContext.Current.CancellationToken);
            }
        }

        private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
        {
            response.EnsureSuccessStatusCode();
            T? content = await response.Content.ReadFromJsonAsync<T>(_jsonOptions, TestContext.Current.CancellationToken);

            return content ?? throw new InvalidOperationException("Response body is empty.");
        }

        private static CreateOrderRequest CreateRequest(Guid productId, int quantity)
        {
            return new CreateOrderRequest
            {
                Items = new List<CreateOrderItemRequest>
                {
                    new CreateOrderItemRequest { ProductId = productId, Quantity = quantity }
                }
            };
        }

        private async Task<OrderResponse> CreateOrderAsync(Guid productId, int quantity)
        {
            return await ReadAsync<OrderResponse>(await _fixture.Customer.PostAsJsonAsync(
                "/api/orders", CreateRequest(productId, quantity), TestContext.Current.CancellationToken));
        }

        private async Task<OrderResponse> GetOrderAsync(Guid orderId)
        {
            return await ReadAsync<OrderResponse>(
                await _fixture.Customer.GetAsync($"/api/orders/{orderId}", TestContext.Current.CancellationToken));
        }

        /// <summary>
        /// A conflict means that the saga changed the order at the same moment, then a client has to repeat the request
        /// </summary>
        /// <param name="orderId">Order to cancel</param>
        private async Task CancelOrderAsync(Guid orderId)
        {
            HttpStatusCode status = await WaitAsync(
                async () => (await _fixture.Customer.PostAsync(
                    $"/api/orders/{orderId}/cancel", null, TestContext.Current.CancellationToken)).StatusCode,
                code => code != HttpStatusCode.Conflict,
                "Cancellation");

            Assert.Equal(HttpStatusCode.OK, status);
        }

        private Task<OrderSagaState?> WaitForSagaAsync(Guid orderId, OrderSagaState state)
        {
            return WaitAsync(() => GetSagaStateAsync(orderId), current => current == state, $"Saga in state {state}");
        }

        private async Task<OrderSagaState?> GetSagaStateAsync(Guid orderId)
        {
            await using AsyncServiceScope scope = _fixture.OrdersServices.CreateAsyncScope();
            IOrderSagaRepository repository = scope.ServiceProvider.GetRequiredService<IOrderSagaRepository>();
            OrderSaga? saga = await repository.GetByOrderIdAsync(orderId, TestContext.Current.CancellationToken);

            return saga?.State;
        }

        private async Task<int> GetStockAsync(Guid productId)
        {
            List<StockItemResponse> stock = await ReadAsync<List<StockItemResponse>>(
                await _fixture.Admin.GetAsync("/api/stock", TestContext.Current.CancellationToken));

            return stock.Single(item => item.ProductId == productId).AvailableQuantity;
        }

        private async Task<PaymentResponse?> GetPaymentAsync(Guid orderId)
        {
            HttpResponseMessage response = await _fixture.Customer.GetAsync(
                $"/api/payments/{orderId}", TestContext.Current.CancellationToken);

            return response.StatusCode == HttpStatusCode.NotFound ? null : await ReadAsync<PaymentResponse>(response);
        }

        private async Task PublishAsync(string messageName, string messageId, string body)
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            CreateChannelOptions options = new CreateChannelOptions(
                publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);
            await using IConnection connection = await _fixture.ConnectToBrokerAsync();
            await using IChannel channel = await connection.CreateChannelAsync(options, cancellationToken);

            // The queue may be not ready yet right after the start
            await WaitAsync(
                async () => await TryPassiveDeclareAsync(connection, INVENTORY_ERROR_QUEUE)
                    && await TryPassiveDeclareAsync(connection, ORDERS_ERROR_QUEUE),
                isDeclared => isDeclared,
                "Queues");
            BasicProperties properties = new BasicProperties { MessageId = messageId, Type = messageName };
            await WaitAsync(
                async () =>
                {
                    try
                    {
                        await channel.BasicPublishAsync(
                            RabbitMqTopology.EXCHANGE_NAME,
                            messageName,
                            mandatory: true,
                            properties,
                            Encoding.UTF8.GetBytes(body),
                            cancellationToken);

                        return true;
                    }
                    catch (RabbitMQ.Client.Exceptions.PublishException)
                    {
                        return false;
                    }
                },
                isPublished => isPublished,
                "Publishing");
        }

        private static async Task<bool> TryPassiveDeclareAsync(IConnection connection, string queueName)
        {
            await using IChannel channel = await connection.CreateChannelAsync(
                cancellationToken: TestContext.Current.CancellationToken);
            try
            {
                await channel.QueueDeclarePassiveAsync(queueName, TestContext.Current.CancellationToken);

                return true;
            }
            catch (RabbitMQ.Client.Exceptions.OperationInterruptedException)
            {
                return false;
            }
        }

        private async Task<BasicGetResult> GetFromQueueAsync(string queueName)
        {
            await using IConnection connection = await _fixture.ConnectToBrokerAsync();
            await using IChannel channel = await connection.CreateChannelAsync(
                cancellationToken: TestContext.Current.CancellationToken);
            BasicGetResult? result = await WaitAsync(
                async () => await channel.BasicGetAsync(queueName, autoAck: true, TestContext.Current.CancellationToken),
                message => message is not null,
                $"Message in {queueName}");

            return result!;
        }
    }
}
