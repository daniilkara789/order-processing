using System;

using Orders.Domain.Enums;

namespace Orders.Application.Contracts
{
    public class OrderSummaryResponse
    {
        public required Guid Id { get; init; }
        public required Guid CustomerId { get; init; }
        public required OrderStatus Status { get; init; }
        public required decimal TotalAmount { get; init; }
        public required DateTimeOffset CreatedAt { get; init; }
    }
}
