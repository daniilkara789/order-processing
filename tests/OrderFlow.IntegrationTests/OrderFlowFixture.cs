using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;

using RabbitMQ.Client;

using TestSupport;

using Xunit;

namespace OrderFlow.IntegrationTests
{
    /// <summary>
    /// All three services with real PostgreSQL and RabbitMQ
    /// </summary>
    public class OrderFlowFixture : IAsyncLifetime
    {
        public const int MAX_ATTEMPTS = 3;
        public static readonly TimeSpan retryDelay = TimeSpan.FromSeconds(1);

        private readonly PostgresServer _database = new PostgresServer();
        private readonly RabbitMqServer _broker = new RabbitMqServer();
        private readonly List<IAsyncDisposable> _factories = new List<IAsyncDisposable>();
        private IServiceProvider? _ordersServices;
        private HttpClient? _orders;
        private HttpClient? _inventory;
        private HttpClient? _payments;

        public IServiceProvider OrdersServices { get { return GetStarted(_ordersServices); } }
        public HttpClient Orders { get { return GetStarted(_orders); } }
        public HttpClient Inventory { get { return GetStarted(_inventory); } }
        public HttpClient Payments { get { return GetStarted(_payments); } }

        public async ValueTask InitializeAsync()
        {
            await Task.WhenAll(_database.StartAsync(), _broker.StartAsync());

            ServiceFactory<Orders.Api.Program> orders = CreateFactory<Orders.Api.Program>("orders", "OrdersDb");
            _orders = orders.CreateClient();
            _ordersServices = orders.Services;
            _inventory = CreateFactory<Inventory.Api.Program>("inventory", "InventoryDb").CreateClient();
            _payments = CreateFactory<Payments.Api.Program>("payments", "PaymentsDb").CreateClient();
        }

        public async ValueTask DisposeAsync()
        {
            for (int i = 0; i < _factories.Count; i++)
            {
                await _factories[i].DisposeAsync();
            }

            await _broker.DisposeAsync();
            await _database.DisposeAsync();
            GC.SuppressFinalize(this);
        }

        public Task<IConnection> ConnectToBrokerAsync()
        {
            ConnectionFactory factory = new ConnectionFactory { Uri = new Uri(_broker.ConnectionString) };

            return factory.CreateConnectionAsync(TestContext.Current.CancellationToken);
        }

        private ServiceFactory<TProgram> CreateFactory<TProgram>(string databaseName, string connectionStringName)
            where TProgram : class
        {
            ServiceFactory<TProgram> factory = new ServiceFactory<TProgram>(new Dictionary<string, string>
            {
                [$"ConnectionStrings:{connectionStringName}"] = _database.CreateConnectionString(databaseName),
                [ServiceFactorySettings.RABBIT_MQ_KEY] = _broker.ConnectionString,
                [ServiceFactorySettings.APPLY_MIGRATIONS_KEY] = "true",
                ["Messaging:OutboxPollInterval"] = "00:00:00.050",
                ["Messaging:RetryDelay"] = retryDelay.ToString(),
                ["Messaging:MaxAttempts"] = $"{MAX_ATTEMPTS}"
            });
            _factories.Add(factory);

            return factory;
        }

        private static T GetStarted<T>(T? value)
            where T : class
        {
            return value ?? throw new InvalidOperationException("The services are not started.");
        }
    }
}
