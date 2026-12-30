using System;

using Messaging.Abstractions;

namespace Messaging.Contracts.Payments
{
    /// <summary>
    /// Event: the customer is charged
    /// </summary>
    [MessageName("payments.payment-succeeded")]
    public class PaymentSucceeded
    {
        public required Guid OrderId { get; init; }
    }
}
