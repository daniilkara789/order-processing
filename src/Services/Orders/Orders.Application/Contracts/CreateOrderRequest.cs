using System.Collections.Generic;

namespace Orders.Application.Contracts
{
    public class CreateOrderRequest
    {
        public List<CreateOrderItemRequest> Items { get; init; } = new List<CreateOrderItemRequest>();
    }
}
