using System.Threading.Tasks;

using TestSupport;

namespace Orders.IntegrationTests
{
    /// <summary>
    /// The same API with a real Redis
    /// </summary>
    public class CachedOrdersApiFactory : OrdersApiFactory
    {
        public RedisServer Redis { get; } = new RedisServer();

        protected override string RedisConnectionString { get { return Redis.ConnectionString; } }

        public override async ValueTask InitializeAsync()
        {
            await Task.WhenAll(base.InitializeAsync().AsTask(), Redis.StartAsync());
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            await Redis.DisposeAsync();
        }
    }
}
