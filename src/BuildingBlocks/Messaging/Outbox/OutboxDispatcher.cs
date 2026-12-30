using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Messaging.Outbox
{
    /// <summary>
    /// Sends messages from the outbox. Delivery is at least once: after a crash a sent message can be sent again
    /// </summary>
    public class OutboxDispatcher<TDbContext> : BackgroundService
        where TDbContext : DbContext
    {
        private const int BATCH_SIZE = 50;

        // SKIP LOCKED lets several instances of the service work in parallel
        private const string SELECT_BATCH_SQL =
            "SELECT * FROM " + OutboxMessageConfiguration.TABLE_NAME
            + " WHERE \"NextAttemptAt\" <= {0} ORDER BY \"Id\" LIMIT {1} FOR UPDATE SKIP LOCKED";

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IMessagePublisher _publisher;
        private readonly TimeProvider _timeProvider;
        private readonly MessagingOptions _options;
        private readonly ILogger<OutboxDispatcher<TDbContext>> _logger;

        public OutboxDispatcher(
            IServiceScopeFactory scopeFactory,
            IMessagePublisher publisher,
            TimeProvider timeProvider,
            IOptions<MessagingOptions> options,
            ILogger<OutboxDispatcher<TDbContext>> logger)
        {
            _scopeFactory = scopeFactory;
            _publisher = publisher;
            _timeProvider = timeProvider;
            _options = options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                TimeSpan delay = _options.OutboxPollInterval;
                try
                {
                    if (await SendBatchAsync(stoppingToken) == BATCH_SIZE)
                    {
                        continue;
                    }
                }
                catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogWarning(exception, "Outbox messages can not be sent now, they stay in the database");
                    delay = _options.ReconnectDelay;
                }

                await Task.Delay(delay, stoppingToken);
            }
        }

        private async Task<int> SendBatchAsync(CancellationToken cancellationToken)
        {
            await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
            TDbContext dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();
            await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            List<OutboxMessage> messages = await dbContext.Set<OutboxMessage>()
                .FromSqlRaw(SELECT_BATCH_SQL, _timeProvider.GetUtcNow(), BATCH_SIZE)
                .ToListAsync(cancellationToken);

            try
            {
                for (int i = 0; i < messages.Count; i++)
                {
                    await SendAsync(dbContext, messages[i], cancellationToken);
                }
            }
            finally
            {
                // The messages sent before a failure or a shutdown must not be sent again
                await dbContext.SaveChangesAsync(CancellationToken.None);
                await transaction.CommitAsync(CancellationToken.None);
            }

            return messages.Count;
        }

        private async Task SendAsync(TDbContext dbContext, OutboxMessage message, CancellationToken cancellationToken)
        {
            if (await _publisher.TryPublishAsync(message, cancellationToken))
            {
                dbContext.Remove(message);

                return;
            }

            message.Postpone(_timeProvider.GetUtcNow());
            _logger.LogWarning(
                "Broker did not accept message {MessageId} {MessageName}, next attempt at {NextAttemptAt}",
                message.MessageId,
                message.Name,
                message.NextAttemptAt);
        }
    }
}
