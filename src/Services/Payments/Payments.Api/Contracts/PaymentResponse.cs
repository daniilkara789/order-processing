using System;

using Payments.Api.Domain;

namespace Payments.Api.Contracts
{
    public class PaymentResponse
    {
        public required Guid OrderId { get; init; }
        public required decimal Amount { get; init; }
        public required PaymentStatus Status { get; init; }
        public required string? DeclineReason { get; init; }
        public required DateTimeOffset UpdatedAt { get; init; }
    }
}
