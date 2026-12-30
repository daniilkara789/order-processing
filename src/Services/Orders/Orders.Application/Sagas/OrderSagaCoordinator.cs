using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Messaging.Abstractions;
using Messaging.Contracts.Inventory;
using Messaging.Contracts.Payments;

using Microsoft.Extensions.Logging;

using Orders.Application.Abstractions;
using Orders.Domain.Entities;

namespace Orders.Application.Sagas
{
    /// <summary>
    /// The whole scenario of an order: reserve the stock, charge the customer, confirm the order, or undo what has been done.
    /// Every step changes the saga and adds the next command to the outbox in one transaction
    /// </summary>
    public class OrderSagaCoordinator :
        IOrderSagaCoordinator,
        IMessageHandler<StockReserved>,
        IMessageHandler<StockReservationFailed>,
        IMessageHandler<StockReleased>,
        IMessageHandler<PaymentSucceeded>,
        IMessageHandler<PaymentFailed>,
        IMessageHandler<PaymentCancelled>
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IOrderSagaRepository _sagaRepository;
        private readonly IOutbox _outbox;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<OrderSagaCoordinator> _logger;

        public OrderSagaCoordinator(
            IOrderRepository orderRepository,
            IOrderSagaRepository sagaRepository,
            IOutbox outbox,
            TimeProvider timeProvider,
            ILogger<OrderSagaCoordinator> logger)
        {
            _orderRepository = orderRepository;
            _sagaRepository = sagaRepository;
            _outbox = outbox;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public void Start(Order order)
        {
            _sagaRepository.Add(new OrderSaga(order.Id, _timeProvider.GetUtcNow()));
            _outbox.Add(new ReserveStock
            {
                OrderId = order.Id,
                Lines = order.Items
                    .Select(item => new StockLine { ProductId = item.ProductId, Quantity = item.Quantity })
                    .ToList()
            });
        }

        /// <summary>
        /// Undoes the steps that are done or are still in progress. The other services accept a cancellation
        /// that overtakes the original command, so there is no need to wait for their answers
        /// </summary>
        /// <param name="order">Cancelled order</param>
        /// <param name="cancellationToken">Cancels the operation</param>
        public async Task CancelAsync(Order order, CancellationToken cancellationToken)
        {
            OrderSaga? saga = await _sagaRepository.GetByOrderIdAsync(order.Id, cancellationToken);
            if (saga is null)
            {
                // Created before the saga was introduced, the other services know nothing about this order
                return;
            }

            saga.Cancel(_timeProvider.GetUtcNow());
            _outbox.Add(new ReleaseStock { OrderId = order.Id });
            if (saga.IsPaymentCancellationPending)
            {
                _outbox.Add(new CancelPayment { OrderId = order.Id });
            }
        }

        public async Task HandleAsync(StockReserved message, CancellationToken cancellationToken)
        {
            OrderSaga saga = await GetSagaAsync(message.OrderId, cancellationToken);
            if (!saga.TryAcceptReservation(_timeProvider.GetUtcNow()))
            {
                LogLateEvent(nameof(StockReserved), saga);

                return;
            }

            Order order = await GetOrderAsync(message.OrderId, cancellationToken);
            _outbox.Add(new ProcessPayment
            {
                OrderId = order.Id,
                CustomerId = order.CustomerId,
                Amount = order.TotalAmount
            });
        }

        public async Task HandleAsync(StockReservationFailed message, CancellationToken cancellationToken)
        {
            OrderSaga saga = await GetSagaAsync(message.OrderId, cancellationToken);
            DateTimeOffset changedAt = _timeProvider.GetUtcNow();
            if (!saga.TryRejectReservation(changedAt))
            {
                LogLateEvent(nameof(StockReservationFailed), saga);

                return;
            }

            Order order = await GetOrderAsync(message.OrderId, cancellationToken);
            order.Cancel(message.Reason, changedAt);
            _logger.LogInformation("Order {OrderId} cancelled: {Reason}", order.Id, message.Reason);
        }

        public async Task HandleAsync(PaymentSucceeded message, CancellationToken cancellationToken)
        {
            OrderSaga saga = await GetSagaAsync(message.OrderId, cancellationToken);
            DateTimeOffset changedAt = _timeProvider.GetUtcNow();
            if (!saga.TryAcceptPayment(changedAt))
            {
                LogLateEvent(nameof(PaymentSucceeded), saga);

                return;
            }

            Order order = await GetOrderAsync(message.OrderId, cancellationToken);
            order.Confirm(changedAt);
            _logger.LogInformation("Order {OrderId} confirmed", order.Id);
        }

        public async Task HandleAsync(PaymentFailed message, CancellationToken cancellationToken)
        {
            OrderSaga saga = await GetSagaAsync(message.OrderId, cancellationToken);
            DateTimeOffset changedAt = _timeProvider.GetUtcNow();
            if (!saga.TryRejectPayment(changedAt))
            {
                LogLateEvent(nameof(PaymentFailed), saga);

                return;
            }

            Order order = await GetOrderAsync(message.OrderId, cancellationToken);
            order.Cancel(message.Reason, changedAt);
            _outbox.Add(new ReleaseStock { OrderId = order.Id });
            _logger.LogInformation("Order {OrderId} cancelled: {Reason}", order.Id, message.Reason);
        }

        public async Task HandleAsync(StockReleased message, CancellationToken cancellationToken)
        {
            OrderSaga saga = await GetSagaAsync(message.OrderId, cancellationToken);
            saga.ConfirmStockRelease(_timeProvider.GetUtcNow());
        }

        public async Task HandleAsync(PaymentCancelled message, CancellationToken cancellationToken)
        {
            OrderSaga saga = await GetSagaAsync(message.OrderId, cancellationToken);
            saga.ConfirmPaymentCancellation(_timeProvider.GetUtcNow());
        }

        private async Task<OrderSaga> GetSagaAsync(Guid orderId, CancellationToken cancellationToken)
        {
            OrderSaga? saga = await _sagaRepository.GetByOrderIdAsync(orderId, cancellationToken);

            return saga ?? throw new InvalidOperationException($"Saga of order '{orderId}' was not found.");
        }

        private async Task<Order> GetOrderAsync(Guid orderId, CancellationToken cancellationToken)
        {
            Order? order = await _orderRepository.GetByIdAsync(orderId, cancellationToken);

            return order ?? throw new InvalidOperationException($"Order '{orderId}' was not found.");
        }

        private void LogLateEvent(string eventName, OrderSaga saga)
        {
            _logger.LogInformation(
                "{EventName} for order {OrderId} is ignored, the saga is {State}", eventName, saga.OrderId, saga.State);
        }
    }
}
