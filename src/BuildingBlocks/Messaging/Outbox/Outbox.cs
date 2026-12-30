using System;
using System.Diagnostics;

using Messaging.Abstractions;

using Microsoft.EntityFrameworkCore;

namespace Messaging.Outbox
{
    public class Outbox<TDbContext> : IOutbox
        where TDbContext : DbContext
    {
        private readonly TDbContext _dbContext;
        private readonly TimeProvider _timeProvider;

        public Outbox(TDbContext dbContext, TimeProvider timeProvider)
        {
            _dbContext = dbContext;
            _timeProvider = timeProvider;
        }

        public void Add<TMessage>(TMessage message)
            where TMessage : class
        {
            _dbContext.Set<OutboxMessage>().Add(new OutboxMessage(
                Guid.CreateVersion7(),
                MessageSerializer.GetName(typeof(TMessage)),
                MessageSerializer.Serialize(message),
                Activity.Current?.Id,
                _timeProvider.GetUtcNow()));
        }
    }
}
