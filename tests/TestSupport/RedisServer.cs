using System;
using System.Threading.Tasks;

using Testcontainers.Redis;

namespace TestSupport
{
    /// <summary>
    /// Redis in a container. It is always a new one, because the tests stop it
    /// </summary>
    public sealed class RedisServer : IAsyncDisposable
    {
        private readonly RedisContainer _container = new RedisBuilder("redis:8-alpine").Build();

        /// <summary>
        /// Stays the same after the server is stopped
        /// </summary>
        public string ConnectionString { get; private set; } = string.Empty;

        public async Task StartAsync()
        {
            await _container.StartAsync();
            ConnectionString = _container.GetConnectionString();
        }

        public Task StopAsync()
        {
            return _container.StopAsync();
        }

        public ValueTask DisposeAsync()
        {
            return _container.DisposeAsync();
        }
    }
}
