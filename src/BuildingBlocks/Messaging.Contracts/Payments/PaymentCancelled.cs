using System;

using Messaging.Abstractions;

namespace Messaging.Contracts.Payments
{
    /// <summary>
    /// Event: the money is returned or was never taken
    /// </summary>
    [MessageName("payments.payment-cancelled")]
    public class PaymentCancelled
    {
        public required Guid OrderId { get; init; }
    }
}
