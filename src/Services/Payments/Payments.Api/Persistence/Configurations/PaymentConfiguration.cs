using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Payments.Api.Domain;

namespace Payments.Api.Persistence.Configurations
{
    public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        private const int MAX_STATUS_LENGTH = 20;

        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.ToTable("payments");
            builder.HasKey(payment => payment.OrderId);
            builder.Property(payment => payment.OrderId).ValueGeneratedNever();
            builder.Property(payment => payment.Amount).HasPrecision(18, 2);
            builder.Property(payment => payment.Status).HasConversion<string>().HasMaxLength(MAX_STATUS_LENGTH);
            builder.Property(payment => payment.DeclineReason).HasMaxLength(Payment.MAX_REASON_LENGTH);
        }
    }
}
