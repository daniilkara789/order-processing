using System;
using System.Net.Http;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

using Orders.Api;

using TestSupport;

using Xunit;

namespace Orders.IntegrationTests
{
    /// <summary>
    /// Runs the real API against a real PostgreSQL. RabbitMQ is unavailable, the tests pass the messages themselves.
    /// Redis is unavailable too, the API must work without it
    /// </summary>
    public class OrdersApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
    {
        private readonly PostgresServer _database = new PostgresServer();

        protected virtual string RedisConnectionString { get { return ServiceFactorySettings.UNAVAILABLE_REDIS; } }

        public virtual async ValueTask InitializeAsync()
        {
            await _database.StartAsync();
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            await _database.DisposeAsync();
            GC.SuppressFinalize(this);
        }

        public HttpClient CreateClient(Guid userId, string role)
        {
            return CreateClient(TestTokens.Create(userId, role));
        }

        public HttpClient CreateClient(string accessToken)
        {
            HttpClient client = CreateClient();
            client.Authorize(accessToken);

            return client;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            // Every instance started by the factory gets its own database
            builder.UseSetting("ConnectionStrings:OrdersDb", _database.CreateConnectionString("orders"));
            builder.UseSetting(ServiceFactorySettings.RABBIT_MQ_KEY, ServiceFactorySettings.UNAVAILABLE_RABBIT_MQ);
            builder.UseSetting(ServiceFactorySettings.REDIS_KEY, RedisConnectionString);
            builder.UseSetting(ServiceFactorySettings.APPLY_MIGRATIONS_KEY, "true");
            TestTokens.Configure(builder);
        }
    }
}
