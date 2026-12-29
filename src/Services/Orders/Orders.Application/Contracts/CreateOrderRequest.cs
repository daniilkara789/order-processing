using System;
using System.Collections.Generic;

namespace Orders.Application.Contracts
{
    public class CreateOrderRequest
    {
        public Guid CustomerId { get; init; }
        public List<CreateOrderItemRequest> Items { get; init; } = new List<CreateOrderItemRequest>();
    }
}
