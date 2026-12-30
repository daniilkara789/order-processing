using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

using Messaging.Inbox;
using Messaging.Outbox;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using TestSupport;

using Xunit;

namespace OrderFlow.IntegrationTests
{
    /// <summary>
    /// One service with a real PostgreSQL and without RabbitMQ, so its outgoing messages stay in the outbox
    /// </summary>
    public abstract class SingleServiceFixture<TProgram, TDbContext> : IAsyncLifetime
        where TProgram : class
        where TDbContext : DbContext
    {
        private readonly PostgresServer _database = new PostgresServer();
        private readonly string _databaseName;
        private readonly string _connectionStringName;
        private ServiceFactory<TProgram>? _factory;

        public IServiceProvider Services { get { return Factory.Services; } }

        private ServiceFactory<TProgram> Factory
        {
            get { return _factory ?? throw new InvalidOperationException("The service is not started."); }
        }

        protected SingleServiceFixture(string databaseName, string connectionStringName)
        {
            _databaseName = databaseName;
            _connectionStringName = connectionStringName;
        }

        public async ValueTask InitializeAsync()
        {
            await _database.StartAsync();
            _factory = new ServiceFactory<TProgram>(new Dictionary<string, string>
            {
                [$"ConnectionStrings:{_connectionStringName}"] = _database.CreateConnectionString(_databaseName),
                [ServiceFactorySettings.RABBIT_MQ_KEY] = ServiceFactorySettings.UNAVAILABLE_RABBIT_MQ,
                [ServiceFactorySettings.APPLY_MIGRATIONS_KEY] = "true"
            }, TestTokens.Configure);
        }

        public async ValueTask DisposeAsync()
        {
            if (_factory is not null)
            {
                await _factory.DisposeAsync();
            }

            await _database.DisposeAsync();
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Sends a GET request and returns the status of the answer
        /// </summary>
        /// <param name="url">Relative address</param>
        /// <param name="accessToken">Token or null for a request without it</param>
        public async Task<HttpStatusCode> GetStatusAsync(string url, string? accessToken)
        {
            using HttpClient client = Factory.CreateClient();
            if (accessToken is not null)
            {
                client.Authorize(accessToken);
            }

            return (await client.GetAsync(url, TestContext.Current.CancellationToken)).StatusCode;
        }

        public Task ProcessAsync(IncomingMessage message)
        {
            return Services.GetRequiredService<IMessageProcessor>().ProcessAsync(message, TestContext.Current.CancellationToken);
        }

        public Task ProcessAsync<TMessage>(TMessage message)
            where TMessage : class
        {
            return ProcessAsync(TestMessage.Create(message));
        }

        /// <summary>
        /// Returns the names of the messages that the service has sent about the order
        /// </summary>
        /// <param name="orderId">Order id</param>
        public async Task<List<string>> GetSentMessagesAsync(Guid orderId)
        {
            await using AsyncServiceScope scope = Services.CreateAsyncScope();
            TDbContext dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();
            string orderIdText = orderId.ToString();

            return await dbContext.Set<OutboxMessage>()
                .Where(message => message.Payload.Contains(orderIdText))
                .OrderBy(message => message.Id)
                .Select(message => message.Name)
                .ToListAsync(TestContext.Current.CancellationToken);
        }
    }
}
