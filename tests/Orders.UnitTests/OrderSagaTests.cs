using System;

using Orders.Domain.Entities;
using Orders.Domain.Enums;
using Orders.Domain.Exceptions;

using Xunit;

namespace Orders.UnitTests
{
    public class OrderSagaTests
    {
        private static readonly DateTimeOffset _createdAt = new DateTimeOffset(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);
        private static readonly DateTimeOffset _changedAt = _createdAt.AddHours(1);

        // Every event in every state. An event that comes in a wrong state must change nothing
        [Theory]
        [InlineData(OrderSagaState.ReservingStock, OrderSagaState.ProcessingPayment)]
        [InlineData(OrderSagaState.ProcessingPayment, null)]
        [InlineData(OrderSagaState.Completed, null)]
        [InlineData(OrderSagaState.Compensating, null)]
        [InlineData(OrderSagaState.Cancelled, null)]
        public void TryAcceptReservation_WorksOnlyWhileReserving(OrderSagaState from, OrderSagaState? to)
        {
            CheckTransition(from, to, saga => saga.TryAcceptReservation(_changedAt));
        }

        [Theory]
        [InlineData(OrderSagaState.ReservingStock, OrderSagaState.Cancelled)]
        [InlineData(OrderSagaState.ProcessingPayment, null)]
        [InlineData(OrderSagaState.Completed, null)]
        [InlineData(OrderSagaState.Compensating, null)]
        [InlineData(OrderSagaState.Cancelled, null)]
        public void TryRejectReservation_WorksOnlyWhileReserving(OrderSagaState from, OrderSagaState? to)
        {
            CheckTransition(from, to, saga => saga.TryRejectReservation(_changedAt));
        }

        [Theory]
        [InlineData(OrderSagaState.ReservingStock, null)]
        [InlineData(OrderSagaState.ProcessingPayment, OrderSagaState.Completed)]
        [InlineData(OrderSagaState.Completed, null)]
        [InlineData(OrderSagaState.Compensating, null)]
        [InlineData(OrderSagaState.Cancelled, null)]
        public void TryAcceptPayment_WorksOnlyWhileProcessingPayment(OrderSagaState from, OrderSagaState? to)
        {
            CheckTransition(from, to, saga => saga.TryAcceptPayment(_changedAt));
        }

        [Theory]
        [InlineData(OrderSagaState.ReservingStock, null)]
        [InlineData(OrderSagaState.ProcessingPayment, OrderSagaState.Compensating)]
        [InlineData(OrderSagaState.Completed, null)]
        [InlineData(OrderSagaState.Compensating, null)]
        [InlineData(OrderSagaState.Cancelled, null)]
        public void TryRejectPayment_WorksOnlyWhileProcessingPayment(OrderSagaState from, OrderSagaState? to)
        {
            CheckTransition(from, to, saga => saga.TryRejectPayment(_changedAt));
        }

        [Theory]
        [InlineData(OrderSagaState.ReservingStock, false)]
        [InlineData(OrderSagaState.ProcessingPayment, true)]
        [InlineData(OrderSagaState.Completed, true)]
        public void Cancel_CompensatesOnlyWhatWasRequested(OrderSagaState from, bool isPaymentCancellationPending)
        {
            OrderSaga saga = CreateSagaInState(from);

            saga.Cancel(_changedAt);

            Assert.Equal(OrderSagaState.Compensating, saga.State);
            Assert.True(saga.IsStockReleasePending);
            Assert.Equal(isPaymentCancellationPending, saga.IsPaymentCancellationPending);
        }

        [Theory]
        [InlineData(OrderSagaState.Compensating)]
        [InlineData(OrderSagaState.Cancelled)]
        public void Cancel_Twice_Throws(OrderSagaState from)
        {
            OrderSaga saga = CreateSagaInState(from);

            Assert.Throws<DomainException>(() => saga.Cancel(_changedAt));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Compensation_FinishesAfterBothAnswersInAnyOrder(bool isStockFirst)
        {
            OrderSaga saga = CreateSagaInState(OrderSagaState.Completed);
            saga.Cancel(_changedAt);

            if (isStockFirst)
            {
                saga.ConfirmStockRelease(_changedAt);
            }
            else
            {
                saga.ConfirmPaymentCancellation(_changedAt);
            }

            Assert.Equal(OrderSagaState.Compensating, saga.State);

            saga.ConfirmStockRelease(_changedAt);
            saga.ConfirmPaymentCancellation(_changedAt);

            Assert.Equal(OrderSagaState.Cancelled, saga.State);
        }

        private static void CheckTransition(OrderSagaState from, OrderSagaState? to, Func<OrderSaga, bool> tryMove)
        {
            OrderSaga saga = CreateSagaInState(from);

            bool isMoved = tryMove(saga);

            Assert.Equal(to is not null, isMoved);
            Assert.Equal(to ?? from, saga.State);
            Assert.Equal(to is null ? _createdAt : _changedAt, saga.UpdatedAt);
        }

        private static OrderSaga CreateSagaInState(OrderSagaState state)
        {
            OrderSaga saga = new OrderSaga(Guid.NewGuid(), _createdAt);
            switch (state)
            {
                case OrderSagaState.ReservingStock:
                    break;
                case OrderSagaState.ProcessingPayment:
                    saga.TryAcceptReservation(_createdAt);
                    break;
                case OrderSagaState.Completed:
                    saga.TryAcceptReservation(_createdAt);
                    saga.TryAcceptPayment(_createdAt);
                    break;
                case OrderSagaState.Compensating:
                    saga.Cancel(_createdAt);
                    break;
                case OrderSagaState.Cancelled:
                    saga.TryRejectReservation(_createdAt);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(state));
            }

            Assert.Equal(state, saga.State);

            return saga;
        }
    }
}
