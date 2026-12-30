using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Orders.Domain.Entities;

namespace Orders.Infrastructure.Persistence.Configurations
{
    public class OrderSagaConfiguration : IEntityTypeConfiguration<OrderSaga>
    {
        private const int MAX_STATE_LENGTH = 20;
        private const string VERSION_COLUMN = "Version";

        public void Configure(EntityTypeBuilder<OrderSaga> builder)
        {
            builder.ToTable("order_sagas");
            builder.HasKey(saga => saga.OrderId);
            builder.Property(saga => saga.OrderId).ValueGeneratedNever();
            builder.Property(saga => saga.State).HasConversion<string>().HasMaxLength(MAX_STATE_LENGTH);

            // A cancellation by the customer and an event from another service can come at the same time
            builder.Property<uint>(VERSION_COLUMN).IsRowVersion();

            builder.HasOne<Order>()
                .WithOne()
                .HasForeignKey<OrderSaga>(saga => saga.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
