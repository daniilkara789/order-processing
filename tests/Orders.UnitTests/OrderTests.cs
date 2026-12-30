using System;
using System.Collections.Generic;

using Orders.Domain.Entities;
using Orders.Domain.Enums;
using Orders.Domain.Exceptions;

using Xunit;

namespace Orders.UnitTests
{
    public class OrderTests
    {
        private const string REASON = "Test reason.";

        private static readonly DateTimeOffset _createdAt = new DateTimeOffset(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);
        private static readonly DateTimeOffset _changedAt = _createdAt.AddHours(1);

        [Fact]
        public void Create_CalculatesTotalAndStartsAsPending()
        {
            List<OrderItem> items = new List<OrderItem>
            {
                new OrderItem(Guid.NewGuid(), "Keyboard", 89.90m, 2),
                new OrderItem(Guid.NewGuid(), "Mouse", 39.50m, 1)
            };

            Order order = Order.Create(Guid.NewGuid(), items, _createdAt);

            Assert.Equal(219.30m, order.TotalAmount);
            Assert.Equal(OrderStatus.Pending, order.Status);
            Assert.Equal(_createdAt, order.CreatedAt);
        }

        [Fact]
        public void Create_WithoutItems_Throws()
        {
            Assert.Throws<DomainException>(() => Order.Create(Guid.NewGuid(), new List<OrderItem>(), _createdAt));
        }

        [Fact]
        public void Create_WithDuplicateProducts_Throws()
        {
            Guid productId = Guid.NewGuid();
            List<OrderItem> items = new List<OrderItem>
            {
                new OrderItem(productId, "Keyboard", 10m, 1),
                new OrderItem(productId, "Keyboard", 10m, 2)
            };

            Assert.Throws<DomainException>(() => Order.Create(Guid.NewGuid(), items, _createdAt));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(OrderItem.MAX_QUANTITY + 1)]
        public void OrderItem_WithInvalidQuantity_Throws(int quantity)
        {
            Assert.Throws<DomainException>(() => new OrderItem(Guid.NewGuid(), "Keyboard", 10m, quantity));
        }

        // Every combination of the current status and the action, so a new transition can not appear unnoticed
        [Theory]
        [InlineData(OrderStatus.Pending, OrderStatus.Confirmed, true)]
        [InlineData(OrderStatus.Pending, OrderStatus.Shipped, false)]
        [InlineData(OrderStatus.Pending, OrderStatus.Completed, false)]
        [InlineData(OrderStatus.Pending, OrderStatus.Cancelled, true)]
        [InlineData(OrderStatus.Confirmed, OrderStatus.Confirmed, false)]
        [InlineData(OrderStatus.Confirmed, OrderStatus.Shipped, true)]
        [InlineData(OrderStatus.Confirmed, OrderStatus.Completed, false)]
        [InlineData(OrderStatus.Confirmed, OrderStatus.Cancelled, true)]
        [InlineData(OrderStatus.Shipped, OrderStatus.Confirmed, false)]
        [InlineData(OrderStatus.Shipped, OrderStatus.Shipped, false)]
        [InlineData(OrderStatus.Shipped, OrderStatus.Completed, true)]
        [InlineData(OrderStatus.Shipped, OrderStatus.Cancelled, false)]
        [InlineData(OrderStatus.Completed, OrderStatus.Confirmed, false)]
        [InlineData(OrderStatus.Completed, OrderStatus.Shipped, false)]
        [InlineData(OrderStatus.Completed, OrderStatus.Completed, false)]
        [InlineData(OrderStatus.Completed, OrderStatus.Cancelled, false)]
        [InlineData(OrderStatus.Cancelled, OrderStatus.Confirmed, false)]
        [InlineData(OrderStatus.Cancelled, OrderStatus.Shipped, false)]
        [InlineData(OrderStatus.Cancelled, OrderStatus.Completed, false)]
        [InlineData(OrderStatus.Cancelled, OrderStatus.Cancelled, false)]
        public void ChangeStatus_AllowsOnlyValidTransitions(OrderStatus from, OrderStatus to, bool isAllowed)
        {
            Order order = CreateOrderInStatus(from);

            if (isAllowed)
            {
                MoveTo(order, to);

                Assert.Equal(to, order.Status);
                Assert.Equal(_changedAt, order.UpdatedAt);
                Assert.Equal(to == OrderStatus.Cancelled ? REASON : null, order.CancellationReason);
            }
            else
            {
                Assert.Throws<DomainException>(() => MoveTo(order, to));
                Assert.Equal(from, order.Status);
            }
        }

        private static Order CreateOrderInStatus(OrderStatus status)
        {
            List<OrderItem> items = new List<OrderItem> { new OrderItem(Guid.NewGuid(), "Keyboard", 10m, 1) };
            Order order = Order.Create(Guid.NewGuid(), items, _createdAt);

            if (status == OrderStatus.Cancelled)
            {
                order.Cancel(REASON, _createdAt);

                return order;
            }

            for (OrderStatus next = OrderStatus.Confirmed; next <= status; next++)
            {
                MoveTo(order, next);
            }

            return order;
        }

        private static void MoveTo(Order order, OrderStatus status)
        {
            switch (status)
            {
                case OrderStatus.Confirmed:
                    order.Confirm(_changedAt);
                    break;
                case OrderStatus.Shipped:
                    order.Ship(_changedAt);
                    break;
                case OrderStatus.Completed:
                    order.Complete(_changedAt);
                    break;
                case OrderStatus.Cancelled:
                    order.Cancel(REASON, _changedAt);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(status));
            }
        }
    }
}
