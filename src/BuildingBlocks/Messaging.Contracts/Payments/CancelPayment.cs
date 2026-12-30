using System;

using Messaging.Abstractions;

namespace Messaging.Contracts.Payments
{
    /// <summary>
    /// Command: refund the payment, or forbid it if it has not been made yet
    /// </summary>
    [MessageName("payments.cancel-payment")]
    public class CancelPayment
    {
        public required Guid OrderId { get; init; }
    }
}
