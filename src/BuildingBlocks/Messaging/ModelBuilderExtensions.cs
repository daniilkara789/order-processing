using Messaging.Inbox;
using Messaging.Outbox;

using Microsoft.EntityFrameworkCore;

namespace Messaging
{
    public static class ModelBuilderExtensions
    {
        public static ModelBuilder AddMessaging(this ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
            modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());

            return modelBuilder;
        }
    }
}
