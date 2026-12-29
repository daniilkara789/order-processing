using System;

using Orders.Domain.Enums;

namespace Orders.Application.Contracts
{
    public class OrderListRequest
    {
        public Guid? CustomerId { get; init; }
        public OrderStatus? Status { get; init; }
        public int Page { get; init; } = 1;
        public int PageSize { get; init; } = 20;
    }
}
