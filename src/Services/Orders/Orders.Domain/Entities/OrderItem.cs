using System;

using Orders.Domain.Exceptions;

namespace Orders.Domain.Entities
{
    /// <summary>
    /// Order line. Product name and price are copied, so later catalog changes do not affect the order
    /// </summary>
    public class OrderItem
    {
        public const int MAX_QUANTITY = 1000;

        public Guid Id { get; private set; }
        public Guid ProductId { get; private set; }
        public string ProductName { get; private set; }
        public decimal UnitPrice { get; private set; }
        public int Quantity { get; private set; }
        public decimal TotalPrice { get { return UnitPrice * Quantity; } }

        public OrderItem(Guid productId, string productName, decimal unitPrice, int quantity)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(productName);

            if (unitPrice <= 0)
            {
                throw new DomainException("Unit price must be greater than zero.");
            }

            if (quantity <= 0 || quantity > MAX_QUANTITY)
            {
                throw new DomainException($"Quantity must be between 1 and {MAX_QUANTITY}.");
            }

            Id = Guid.CreateVersion7();
            ProductId = productId;
            ProductName = productName;
            UnitPrice = unitPrice;
            Quantity = quantity;
        }
    }
}
