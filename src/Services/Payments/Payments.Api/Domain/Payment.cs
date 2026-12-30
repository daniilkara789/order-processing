using System;

namespace Payments.Api.Domain
{
    /// <summary>
    /// The only payment of an order
    /// </summary>
    public class Payment
    {
        public const int MAX_REASON_LENGTH = 500;

        public Guid OrderId { get; private set; }

        /// <summary>
        /// Null if the order was cancelled before its payment: the cancellation does not tell the customer
        /// </summary>
        public Guid? CustomerId { get; private set; }

        public decimal Amount { get; private set; }
        public PaymentStatus Status { get; private set; }
        public string? DeclineReason { get; private set; }
        public DateTimeOffset UpdatedAt { get; private set; }

        private Payment(
            Guid orderId,
            Guid? customerId,
            decimal amount,
            PaymentStatus status,
            string? declineReason,
            DateTimeOffset updatedAt)
        {
            OrderId = orderId;
            CustomerId = customerId;
            Amount = amount;
            Status = status;
            DeclineReason = declineReason;
            UpdatedAt = updatedAt;
        }

        public static Payment CreateSucceeded(Guid orderId, Guid customerId, decimal amount, DateTimeOffset createdAt)
        {
            return new Payment(orderId, customerId, amount, PaymentStatus.Succeeded, null, createdAt);
        }

        public static Payment CreateDeclined(
            Guid orderId,
            Guid customerId,
            decimal amount,
            string reason,
            DateTimeOffset createdAt)
        {
            string shortReason = reason.Length > MAX_REASON_LENGTH ? reason.Substring(0, MAX_REASON_LENGTH) : reason;

            return new Payment(orderId, customerId, amount, PaymentStatus.Declined, shortReason, createdAt);
        }

        /// <summary>
        /// The order was cancelled before its payment. This record forbids the payment that will come later
        /// </summary>
        /// <param name="orderId">Cancelled order</param>
        /// <param name="createdAt">Creation time in UTC</param>
        public static Payment CreateCancelled(Guid orderId, DateTimeOffset createdAt)
        {
            return new Payment(orderId, null, 0, PaymentStatus.Cancelled, null, createdAt);
        }

        public void Refund(DateTimeOffset changedAt)
        {
            if (Status != PaymentStatus.Succeeded)
            {
                throw new InvalidOperationException($"Payment of order '{OrderId}' is {Status} and can not be refunded.");
            }

            Status = PaymentStatus.Refunded;
            UpdatedAt = changedAt;
        }
    }
}
