using System;
using System.Threading.Tasks;

using Testcontainers.RabbitMq;

namespace TestSupport
{
    /// <summary>
    /// RabbitMQ in a container, or an existing empty server if its address is in the environment variable
    /// </summary>
    public sealed class RabbitMqServer : IAsyncDisposable
    {
        private const string EXISTING_SERVER_VARIABLE = "TEST_RABBITMQ";

        private readonly string? _existingConnectionString = Environment.GetEnvironmentVariable(EXISTING_SERVER_VARIABLE);
        private RabbitMqContainer? _container;

        public string ConnectionString
        {
            get
            {
                return _container?.GetConnectionString()
                    ?? _existingConnectionString
                    ?? throw new InvalidOperationException("The server is not started.");
            }
        }

        public async Task StartAsync()
        {
            if (string.IsNullOrEmpty(_existingConnectionString))
            {
                _container = new RabbitMqBuilder("rabbitmq:4-alpine").Build();
                await _container.StartAsync();
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_container is not null)
            {
                await _container.DisposeAsync();
            }
        }
    }
}
