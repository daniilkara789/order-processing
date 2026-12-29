using System;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Orders.Domain.Entities;

namespace Orders.Infrastructure.Persistence.Configurations
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.ToTable("products");
            builder.HasKey(product => product.Id);
            builder.Property(product => product.Id).ValueGeneratedNever();
            builder.Property(product => product.Sku).HasMaxLength(Product.MAX_SKU_LENGTH);
            builder.Property(product => product.Name).HasMaxLength(Product.MAX_NAME_LENGTH);
            builder.Property(product => product.Price).HasPrecision(18, 2);
            builder.HasIndex(product => product.Sku).IsUnique();

            // Demo catalog
            builder.HasData(
                new Product(new Guid("0197a000-0000-7000-8000-000000000001"), "KB-001", "Mechanical keyboard", 89.90m, true),
                new Product(new Guid("0197a000-0000-7000-8000-000000000002"), "MS-001", "Wireless mouse", 39.50m, true),
                new Product(new Guid("0197a000-0000-7000-8000-000000000003"), "MN-001", "27-inch monitor", 249.00m, true),
                new Product(new Guid("0197a000-0000-7000-8000-000000000004"), "HD-001", "Discontinued headset", 59.00m, false));
        }
    }
}
