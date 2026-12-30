using System.Threading.Tasks;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

using Orders.Api;

using TestSupport;

using Xunit;

namespace Orders.IntegrationTests
{
    /// <summary>
    /// Runs the real API against a real PostgreSQL. RabbitMQ is unavailable, the tests pass the messages themselves
    /// </summary>
    public class OrdersApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
    {
        private readonly PostgresServer _database = new PostgresServer();

        public async ValueTask InitializeAsync()
        {
            await _database.StartAsync();
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            await _database.DisposeAsync();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("ConnectionStrings:OrdersDb", _database.CreateConnectionString("orders"));
            builder.UseSetting(ServiceFactorySettings.RABBIT_MQ_KEY, ServiceFactorySettings.UNAVAILABLE_RABBIT_MQ);
            builder.UseSetting(ServiceFactorySettings.APPLY_MIGRATIONS_KEY, "true");
        }
    }
}
