using System;

using Messaging.Abstractions;

namespace Messaging.Contracts.Payments
{
    /// <summary>
    /// Command: charge the customer
    /// </summary>
    [MessageName("payments.process-payment")]
    public class ProcessPayment
    {
        public required Guid OrderId { get; init; }
        public required Guid CustomerId { get; init; }
        public required decimal Amount { get; init; }
    }
}
