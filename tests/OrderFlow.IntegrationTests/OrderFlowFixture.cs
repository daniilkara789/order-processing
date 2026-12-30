using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

using Identity.Api.Contracts;

using RabbitMQ.Client;

using TestSupport;

using Xunit;

namespace OrderFlow.IntegrationTests
{
    /// <summary>
    /// The whole system with real PostgreSQL and RabbitMQ. The services call each other over HTTP,
    /// the tests use only the gateway
    /// </summary>
    public class OrderFlowFixture : IAsyncLifetime
    {
        public const int MAX_ATTEMPTS = 3;
        public static readonly TimeSpan retryDelay = TimeSpan.FromSeconds(1);

        private const string ADMIN_EMAIL = "admin@example.com";
        private const string CUSTOMER_EMAIL = "customer@example.com";
        private const string PASSWORD = "test-password";
        private const string UNLIMITED = "1000000";

        private readonly PostgresServer _database = new PostgresServer();
        private readonly RabbitMqServer _broker = new RabbitMqServer();
        private readonly DirectoryInfo _keyDirectory = Directory.CreateTempSubdirectory("order-flow-tests");
        private readonly List<IAsyncDisposable> _factories = new List<IAsyncDisposable>();
        private IServiceProvider? _ordersServices;
        private HttpClient? _customer;
        private HttpClient? _admin;

        public IServiceProvider OrdersServices { get { return GetStarted(_ordersServices); } }
        public HttpClient Customer { get { return GetStarted(_customer); } }
        public HttpClient Admin { get { return GetStarted(_admin); } }

        public async ValueTask InitializeAsync()
        {
            await Task.WhenAll(_database.StartAsync(), _broker.StartAsync());

            string identityUrl = CreateFactory<Identity.Api.Program>(new Dictionary<string, string>
            {
                ["ConnectionStrings:IdentityDb"] = _database.CreateConnectionString("identity"),
                [ServiceFactorySettings.APPLY_MIGRATIONS_KEY] = "true",
                ["Tokens:SigningKeyPath"] = Path.Combine(_keyDirectory.FullName, "signing-key.pem"),
                ["Admin:Email"] = ADMIN_EMAIL,
                ["Admin:Password"] = PASSWORD
            }).Listen();
            ServiceFactory<Orders.Api.Program> orders = CreateService<Orders.Api.Program>("orders", "OrdersDb", identityUrl);
            string ordersUrl = orders.Listen();
            _ordersServices = orders.Services;
            string inventoryUrl = CreateService<Inventory.Api.Program>("inventory", "InventoryDb", identityUrl).Listen();
            string paymentsUrl = CreateService<Payments.Api.Program>("payments", "PaymentsDb", identityUrl).Listen();

            ServiceFactory<Gateway.Api.Program> gateway = CreateFactory<Gateway.Api.Program>(new Dictionary<string, string>
            {
                [GetDestinationKey("identity")] = identityUrl,
                [GetDestinationKey("orders")] = ordersUrl,
                [GetDestinationKey("inventory")] = inventoryUrl,
                [GetDestinationKey("payments")] = paymentsUrl,
                ["RateLimit:RequestsPerMinute"] = UNLIMITED,
                ["RateLimit:AuthRequestsPerMinute"] = UNLIMITED
            });
            gateway.Listen();
            using HttpClient anonymous = gateway.CreateClient();
            LoginRequest customer = new LoginRequest { Email = CUSTOMER_EMAIL, Password = PASSWORD };
            (await anonymous.PostAsJsonAsync("/api/auth/register", customer)).EnsureSuccessStatusCode();
            _customer = await LoginAsync(gateway, customer);
            _admin = await LoginAsync(gateway, new LoginRequest { Email = ADMIN_EMAIL, Password = PASSWORD });
        }

        public async ValueTask DisposeAsync()
        {
            for (int i = 0; i < _factories.Count; i++)
            {
                await _factories[i].DisposeAsync();
            }

            await _broker.DisposeAsync();
            await _database.DisposeAsync();
            _keyDirectory.Delete(recursive: true);
            GC.SuppressFinalize(this);
        }

        public Task<IConnection> ConnectToBrokerAsync()
        {
            ConnectionFactory factory = new ConnectionFactory { Uri = new Uri(_broker.ConnectionString) };

            return factory.CreateConnectionAsync(TestContext.Current.CancellationToken);
        }

        private static string GetDestinationKey(string cluster)
        {
            return $"ReverseProxy:Clusters:{cluster}:Destinations:default:Address";
        }

        private static async Task<HttpClient> LoginAsync(ServiceFactory<Gateway.Api.Program> gateway, LoginRequest request)
        {
            HttpClient client = gateway.CreateClient();
            HttpResponseMessage response = await client.PostAsJsonAsync("/api/auth/login", request);
            response.EnsureSuccessStatusCode();
            TokenResponse? tokens = await response.Content.ReadFromJsonAsync<TokenResponse>();
            client.Authorize(GetStarted(tokens).AccessToken);

            return client;
        }

        private ServiceFactory<TProgram> CreateService<TProgram>(
            string databaseName,
            string connectionStringName,
            string identityUrl)
            where TProgram : class
        {
            return CreateFactory<TProgram>(new Dictionary<string, string>
            {
                [$"ConnectionStrings:{connectionStringName}"] = _database.CreateConnectionString(databaseName),
                [ServiceFactorySettings.RABBIT_MQ_KEY] = _broker.ConnectionString,
                [ServiceFactorySettings.REDIS_KEY] = ServiceFactorySettings.UNAVAILABLE_REDIS,
                [ServiceFactorySettings.APPLY_MIGRATIONS_KEY] = "true",
                [ServiceFactorySettings.AUTHORITY_KEY] = identityUrl,
                ["Messaging:OutboxPollInterval"] = "00:00:00.050",
                ["Messaging:RetryDelay"] = retryDelay.ToString(),
                ["Messaging:MaxAttempts"] = $"{MAX_ATTEMPTS}"
            });
        }

        private ServiceFactory<TProgram> CreateFactory<TProgram>(Dictionary<string, string> settings)
            where TProgram : class
        {
            ServiceFactory<TProgram> factory = new ServiceFactory<TProgram>(settings);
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
