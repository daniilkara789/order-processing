using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Messaging.Inbox
{
    public class InboxMessageConfiguration : IEntityTypeConfiguration<InboxMessage>
    {
        public const string TABLE_NAME = "inbox_messages";
        private const int MAX_NAME_LENGTH = 100;

        public void Configure(EntityTypeBuilder<InboxMessage> builder)
        {
            builder.ToTable(TABLE_NAME);
            builder.HasKey(message => message.MessageId);
            builder.Property(message => message.MessageId).ValueGeneratedNever();
            builder.Property(message => message.Name).HasMaxLength(MAX_NAME_LENGTH);
            builder.HasIndex(message => message.ProcessedAt);
        }
    }
}
