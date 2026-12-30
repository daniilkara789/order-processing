using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Orders.Domain.Entities;

namespace Orders.Infrastructure.Persistence.Configurations
{
    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        private const int MAX_STATUS_LENGTH = 20;
        private const string ORDER_ID_COLUMN = "OrderId";
        private const string VERSION_COLUMN = "Version";

        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.ToTable("orders");
            builder.HasKey(order => order.Id);
            builder.Property(order => order.Id).ValueGeneratedNever();
            builder.Property(order => order.Status).HasConversion<string>().HasMaxLength(MAX_STATUS_LENGTH);
            builder.Property(order => order.CancellationReason).HasMaxLength(Order.MAX_REASON_LENGTH);
            builder.Property(order => order.TotalAmount).HasPrecision(18, 2);

            // Mapped to the PostgreSQL system column xmin and used for optimistic concurrency
            builder.Property<uint>(VERSION_COLUMN).IsRowVersion();

            builder.HasMany(order => order.Items)
                .WithOne()
                .HasForeignKey(ORDER_ID_COLUMN)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            builder.Navigation(order => order.Items).UsePropertyAccessMode(PropertyAccessMode.Field);

            builder.HasIndex(order => new { order.CustomerId, order.CreatedAt });
        }
    }
}
