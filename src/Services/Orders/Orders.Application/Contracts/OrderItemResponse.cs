using System;

using Orders.Domain.Entities;

namespace Orders.Application.Contracts
{
    public class OrderItemResponse
    {
        public required Guid ProductId { get; init; }
        public required string ProductName { get; init; }
        public required decimal UnitPrice { get; init; }
        public required int Quantity { get; init; }
        public required decimal TotalPrice { get; init; }

        public static OrderItemResponse FromEntity(OrderItem item)
        {
            return new OrderItemResponse
            {
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                UnitPrice = item.UnitPrice,
                Quantity = item.Quantity,
                TotalPrice = item.TotalPrice
            };
        }
    }
}
