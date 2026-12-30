using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Messaging.Inbox
{
    /// <summary>
    /// Deletes old marks, so the inbox does not grow forever
    /// </summary>
    public class InboxCleaner<TDbContext> : BackgroundService
        where TDbContext : DbContext
    {
        private static readonly TimeSpan _interval = TimeSpan.FromHours(1);
        private static readonly TimeSpan _retention = TimeSpan.FromDays(30);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<InboxCleaner<TDbContext>> _logger;

        public InboxCleaner(IServiceScopeFactory scopeFactory, TimeProvider timeProvider, ILogger<InboxCleaner<TDbContext>> logger)
        {
            _scopeFactory = scopeFactory;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(_interval, stoppingToken);
                try
                {
                    await CleanAsync(stoppingToken);
                }
                catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogWarning(exception, "Inbox can not be cleaned now");
                }
            }
        }

        private async Task CleanAsync(CancellationToken cancellationToken)
        {
            await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
            TDbContext dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();
            DateTimeOffset threshold = _timeProvider.GetUtcNow() - _retention;
            await dbContext.Set<InboxMessage>()
                .Where(message => message.ProcessedAt < threshold)
                .ExecuteDeleteAsync(cancellationToken);
        }
    }
}
