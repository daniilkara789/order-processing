using System;

using Orders.Domain.Entities;

namespace Orders.Application.Contracts
{
    public class ProductResponse
    {
        public required Guid Id { get; init; }
        public required string Sku { get; init; }
        public required string Name { get; init; }
        public required decimal Price { get; init; }

        public static ProductResponse FromEntity(Product product)
        {
            return new ProductResponse
            {
                Id = product.Id,
                Sku = product.Sku,
                Name = product.Name,
                Price = product.Price
            };
        }
    }
}
