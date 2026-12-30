using System;
using System.Collections.Generic;
using System.Linq;

using Orders.Domain.Enums;
using Orders.Domain.Exceptions;

namespace Orders.Domain.Entities
{
    /// <summary>
    /// Aggregate root. All status changes go through its methods, so an order can not get into an invalid state
    /// </summary>
    public class Order
    {
        public const int MAX_REASON_LENGTH = 500;

        private readonly List<OrderItem> _items = new List<OrderItem>();

        public Guid Id { get; private set; }
        public Guid CustomerId { get; private set; }
        public OrderStatus Status { get; private set; }
        public string? CancellationReason { get; private set; }
        public decimal TotalAmount { get; private set; }
        public DateTimeOffset CreatedAt { get; private set; }
        public DateTimeOffset UpdatedAt { get; private set; }
        public IReadOnlyCollection<OrderItem> Items { get { return _items; } }

        // Used by EF Core
        private Order()
        {
        }

        /// <summary>
        /// Creates a new order in the Pending status
        /// </summary>
        /// <param name="customerId">Owner of the order</param>
        /// <param name="items">Order lines, one per product</param>
        /// <param name="createdAt">Creation time in UTC</param>
        public static Order Create(Guid customerId, IReadOnlyCollection<OrderItem> items, DateTimeOffset createdAt)
        {
            ArgumentNullException.ThrowIfNull(items);

            if (customerId == Guid.Empty)
            {
                throw new DomainException("Order must belong to a customer.");
            }

            if (items.Count == 0)
            {
                throw new DomainException("Order must contain at least one item.");
            }

            if (items.DistinctBy(item => item.ProductId).Count() != items.Count)
            {
                throw new DomainException("Each product must appear in the order only once.");
            }

            Order order = new Order
            {
                Id = Guid.CreateVersion7(),
                CustomerId = customerId,
                Status = OrderStatus.Pending,
                TotalAmount = items.Sum(item => item.TotalPrice),
                CreatedAt = createdAt,
                UpdatedAt = createdAt
            };
            order._items.AddRange(items);

            return order;
        }

        public void Confirm(DateTimeOffset changedAt)
        {
            ChangeStatus(OrderStatus.Confirmed, changedAt, OrderStatus.Pending);
        }

        public void Ship(DateTimeOffset changedAt)
        {
            ChangeStatus(OrderStatus.Shipped, changedAt, OrderStatus.Confirmed);
        }

        public void Complete(DateTimeOffset changedAt)
        {
            ChangeStatus(OrderStatus.Completed, changedAt, OrderStatus.Shipped);
        }

        /// <summary>
        /// Cancels the order. A shipped order can not be cancelled
        /// </summary>
        /// <param name="reason">Shown to the customer</param>
        /// <param name="changedAt">Cancellation time in UTC</param>
        public void Cancel(string reason, DateTimeOffset changedAt)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(reason);

            ChangeStatus(OrderStatus.Cancelled, changedAt, OrderStatus.Pending, OrderStatus.Confirmed);
            CancellationReason = reason.Length > MAX_REASON_LENGTH ? reason.Substring(0, MAX_REASON_LENGTH) : reason;
        }

        private void ChangeStatus(OrderStatus newStatus, DateTimeOffset changedAt, params OrderStatus[] allowedStatuses)
        {
            if (!allowedStatuses.Contains(Status))
            {
                throw new DomainException($"Order can not be moved from {Status} to {newStatus}.");
            }

            Status = newStatus;
            UpdatedAt = changedAt;
        }
    }
}
