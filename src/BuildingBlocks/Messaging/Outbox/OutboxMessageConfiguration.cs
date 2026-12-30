using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Messaging.Outbox
{
    public class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
    {
        public const string TABLE_NAME = "outbox_messages";
        private const int MAX_NAME_LENGTH = 100;

        public void Configure(EntityTypeBuilder<OutboxMessage> builder)
        {
            builder.ToTable(TABLE_NAME);
            builder.HasKey(message => message.Id);
            builder.Property(message => message.Id).ValueGeneratedOnAdd();
            builder.Property(message => message.Name).HasMaxLength(MAX_NAME_LENGTH);
            builder.Property(message => message.TraceParent).HasMaxLength(OutboxMessage.TRACE_PARENT_LENGTH);
        }
    }
}
