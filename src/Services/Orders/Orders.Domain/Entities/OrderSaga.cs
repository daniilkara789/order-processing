using System;

using Orders.Domain.Enums;
using Orders.Domain.Exceptions;

namespace Orders.Domain.Entities
{
    /// <summary>
    /// Progress of the order through the other services. The methods return false if the event came too late,
    /// for example the stock was reserved after the customer had cancelled the order
    /// </summary>
    public class OrderSaga
    {
        public Guid OrderId { get; private set; }
        public OrderSagaState State { get; private set; }
        public bool IsStockReleasePending { get; private set; }
        public bool IsPaymentCancellationPending { get; private set; }
        public DateTimeOffset UpdatedAt { get; private set; }

        public OrderSaga(Guid orderId, DateTimeOffset updatedAt)
        {
            OrderId = orderId;
            State = OrderSagaState.ReservingStock;
            UpdatedAt = updatedAt;
        }

        public bool TryAcceptReservation(DateTimeOffset changedAt)
        {
            return TryMove(OrderSagaState.ReservingStock, OrderSagaState.ProcessingPayment, changedAt);
        }

        /// <summary>
        /// Nothing was reserved, so there is nothing to compensate
        /// </summary>
        /// <param name="changedAt">Time of the change in UTC</param>
        public bool TryRejectReservation(DateTimeOffset changedAt)
        {
            return TryMove(OrderSagaState.ReservingStock, OrderSagaState.Cancelled, changedAt);
        }

        public bool TryAcceptPayment(DateTimeOffset changedAt)
        {
            return TryMove(OrderSagaState.ProcessingPayment, OrderSagaState.Completed, changedAt);
        }

        /// <summary>
        /// The customer was not charged, only the stock must be released
        /// </summary>
        /// <param name="changedAt">Time of the change in UTC</param>
        public bool TryRejectPayment(DateTimeOffset changedAt)
        {
            if (!TryMove(OrderSagaState.ProcessingPayment, OrderSagaState.Compensating, changedAt))
            {
                return false;
            }

            IsStockReleasePending = true;

            return true;
        }

        /// <summary>
        /// Starts the compensation. The payment is cancelled only if it could have been requested
        /// </summary>
        /// <param name="changedAt">Time of the change in UTC</param>
        public void Cancel(DateTimeOffset changedAt)
        {
            if (State == OrderSagaState.Compensating || State == OrderSagaState.Cancelled)
            {
                throw new DomainException("Order processing is already cancelled.");
            }

            IsStockReleasePending = true;
            IsPaymentCancellationPending = State != OrderSagaState.ReservingStock;
            State = OrderSagaState.Compensating;
            UpdatedAt = changedAt;
        }

        public void ConfirmStockRelease(DateTimeOffset changedAt)
        {
            IsStockReleasePending = false;
            FinishCompensation(changedAt);
        }

        public void ConfirmPaymentCancellation(DateTimeOffset changedAt)
        {
            IsPaymentCancellationPending = false;
            FinishCompensation(changedAt);
        }

        private void FinishCompensation(DateTimeOffset changedAt)
        {
            if (!IsStockReleasePending && !IsPaymentCancellationPending)
            {
                TryMove(OrderSagaState.Compensating, OrderSagaState.Cancelled, changedAt);
            }
        }

        private bool TryMove(OrderSagaState from, OrderSagaState to, DateTimeOffset changedAt)
        {
            if (State != from)
            {
                return false;
            }

            State = to;
            UpdatedAt = changedAt;

            return true;
        }
    }
}
