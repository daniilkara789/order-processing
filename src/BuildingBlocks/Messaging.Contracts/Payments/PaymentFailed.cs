using System;

using Messaging.Abstractions;

namespace Messaging.Contracts.Payments
{
    /// <summary>
    /// Event: the payment is declined, the customer is not charged
    /// </summary>
    [MessageName("payments.payment-failed")]
    public class PaymentFailed
    {
        public required Guid OrderId { get; init; }
        public required string Reason { get; init; }
    }
}
