using System;

namespace Inventory.Api.Domain
{
    /// <summary>
    /// Quantity of a product that can still be reserved
    /// </summary>
    public class StockItem
    {
        public const int MAX_SKU_LENGTH = 32;

        public Guid ProductId { get; private set; }
        public string Sku { get; private set; }
        public int AvailableQuantity { get; private set; }

        public StockItem(Guid productId, string sku, int availableQuantity)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(sku);
            ArgumentOutOfRangeException.ThrowIfNegative(availableQuantity);

            ProductId = productId;
            Sku = sku;
            AvailableQuantity = availableQuantity;
        }

        public bool CanReserve(int quantity)
        {
            return quantity <= AvailableQuantity;
        }

        public void Reserve(int quantity)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
            if (!CanReserve(quantity))
            {
                throw new InvalidOperationException($"Not enough stock of {Sku}.");
            }

            AvailableQuantity -= quantity;
        }

        public void Release(int quantity)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

            AvailableQuantity += quantity;
        }
    }
}
