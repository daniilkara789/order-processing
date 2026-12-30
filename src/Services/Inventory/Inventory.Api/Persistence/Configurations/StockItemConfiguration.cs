using System;

using Inventory.Api.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Api.Persistence.Configurations
{
    public class StockItemConfiguration : IEntityTypeConfiguration<StockItem>
    {
        public void Configure(EntityTypeBuilder<StockItem> builder)
        {
            builder.ToTable("stock_items", table =>
                table.HasCheckConstraint("CK_stock_items_AvailableQuantity", "\"AvailableQuantity\" >= 0"));
            builder.HasKey(item => item.ProductId);
            builder.Property(item => item.ProductId).ValueGeneratedNever();
            builder.Property(item => item.Sku).HasMaxLength(StockItem.MAX_SKU_LENGTH);

            // The same products as in the demo catalog of the Orders service
            builder.HasData(
                new StockItem(new Guid("0197a000-0000-7000-8000-000000000001"), "KB-001", 100),
                new StockItem(new Guid("0197a000-0000-7000-8000-000000000002"), "MS-001", 200),
                new StockItem(new Guid("0197a000-0000-7000-8000-000000000003"), "MN-001", 20),
                new StockItem(new Guid("0197a000-0000-7000-8000-000000000004"), "HD-001", 0));
        }
    }
}
