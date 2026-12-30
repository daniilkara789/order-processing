using System;

using Orders.Domain.Enums;

namespace Orders.Application.Contracts
{
    public class OrderListRequest
    {
        /// <summary>
        /// Works only for an administrator, the others always get only their own orders
        /// </summary>
        public Guid? CustomerId { get; init; }

        public OrderStatus? Status { get; init; }
        public int Page { get; init; } = 1;
        public int PageSize { get; init; } = 20;
    }
}
