using System;
using System.Collections.Generic;
using System.Linq;

using Orders.Domain.Entities;
using Orders.Domain.Enums;

namespace Orders.Application.Contracts
{
    public class OrderResponse
    {
        public required Guid Id { get; init; }
        public required Guid CustomerId { get; init; }
        public required OrderStatus Status { get; init; }
        public required string? CancellationReason { get; init; }
        public required decimal TotalAmount { get; init; }
        public required DateTimeOffset CreatedAt { get; init; }
        public required DateTimeOffset UpdatedAt { get; init; }
        public required List<OrderItemResponse> Items { get; init; }

        public static OrderResponse FromEntity(Order order)
        {
            return new OrderResponse
            {
                Id = order.Id,
                CustomerId = order.CustomerId,
                Status = order.Status,
                CancellationReason = order.CancellationReason,
                TotalAmount = order.TotalAmount,
                CreatedAt = order.CreatedAt,
                UpdatedAt = order.UpdatedAt,
                Items = order.Items.Select(OrderItemResponse.FromEntity).ToList()
            };
        }
    }
}
