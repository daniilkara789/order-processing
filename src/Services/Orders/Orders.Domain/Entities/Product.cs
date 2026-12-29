using System;

using Orders.Domain.Exceptions;

namespace Orders.Domain.Entities
{
    public class Product
    {
        public const int MAX_SKU_LENGTH = 32;
        public const int MAX_NAME_LENGTH = 200;

        public Guid Id { get; private set; }
        public string Sku { get; private set; }
        public string Name { get; private set; }
        public decimal Price { get; private set; }
        public bool IsActive { get; private set; }

        public Product(Guid id, string sku, string name, decimal price, bool isActive)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(sku);
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            if (price <= 0)
            {
                throw new DomainException("Product price must be greater than zero.");
            }

            Id = id;
            Sku = sku;
            Name = name;
            Price = price;
            IsActive = isActive;
        }
    }
}
