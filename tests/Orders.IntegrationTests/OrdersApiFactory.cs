using System.Threading.Tasks;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

using Orders.Api;

using Testcontainers.PostgreSql;

using Xunit;

namespace Orders.IntegrationTests
{
    /// <summary>
    /// Runs the real API against a real PostgreSQL started in a container
    /// </summary>
    public class OrdersApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
    {
        private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine").Build();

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
            builder.UseSetting("ConnectionStrings:OrdersDb", _database.GetConnectionString());
            builder.UseSetting("Database:ApplyMigrationsOnStartup", "true");
        }
    }
}
