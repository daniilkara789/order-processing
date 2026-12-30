using Inventory.Api.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Api.Persistence.Configurations
{
    public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
    {
        private const int MAX_STATUS_LENGTH = 20;
        private const string ORDER_ID_COLUMN = "OrderId";
        private const string VERSION_COLUMN = "Version";

        public void Configure(EntityTypeBuilder<Reservation> builder)
        {
            builder.ToTable("reservations");
            builder.HasKey(reservation => reservation.OrderId);
            builder.Property(reservation => reservation.OrderId).ValueGeneratedNever();
            builder.Property(reservation => reservation.Status).HasConversion<string>().HasMaxLength(MAX_STATUS_LENGTH);

            // Two releases of one order at the same time must not return the stock twice
            builder.Property<uint>(VERSION_COLUMN).IsRowVersion();

            builder.OwnsMany(reservation => reservation.Lines, lines =>
            {
                lines.ToTable("reservation_lines");
                lines.WithOwner().HasForeignKey(ORDER_ID_COLUMN);
                lines.HasKey(ORDER_ID_COLUMN, nameof(ReservationLine.ProductId));
                lines.Property(line => line.ProductId).ValueGeneratedNever();
            });
            builder.Navigation(reservation => reservation.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        }
    }
}
