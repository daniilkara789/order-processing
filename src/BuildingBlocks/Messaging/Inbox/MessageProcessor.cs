using System;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Messaging.Inbox
{
    public class MessageProcessor<TDbContext> : IMessageProcessor
        where TDbContext : DbContext
    {
        // A concurrent duplicate waits here until the first transaction ends
        private const string INSERT_SQL =
            "INSERT INTO " + InboxMessageConfiguration.TABLE_NAME + " (\"MessageId\", \"Name\", \"ProcessedAt\") "
            + "VALUES ({0}, {1}, {2}) ON CONFLICT DO NOTHING";

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly MessageEndpoint _endpoint;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<MessageProcessor<TDbContext>> _logger;

        public MessageProcessor(
            IServiceScopeFactory scopeFactory,
            MessageEndpoint endpoint,
            TimeProvider timeProvider,
            ILogger<MessageProcessor<TDbContext>> logger)
        {
            _scopeFactory = scopeFactory;
            _endpoint = endpoint;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task ProcessAsync(IncomingMessage message, CancellationToken cancellationToken)
        {
            if (!_endpoint.Subscriptions.TryGetValue(message.Name, out MessageSubscription? subscription))
            {
                throw new UnreadableMessageException($"There is no handler for message '{message.Name}'.");
            }

            object content = MessageSerializer.Deserialize(message.Body.Span, subscription.MessageType);

            await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
            TDbContext dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();

            // The mark, the changes of the handler and its outgoing messages are saved together or not at all
            await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            int insertedCount = await dbContext.Database.ExecuteSqlRawAsync(
                INSERT_SQL,
                new object[] { message.Id, message.Name, _timeProvider.GetUtcNow() },
                cancellationToken);
            if (insertedCount == 0)
            {
                _logger.LogInformation("Message {MessageId} {MessageName} is a duplicate, skipped", message.Id, message.Name);

                return;
            }

            await subscription.Handle(scope.ServiceProvider, content, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
    }
}
