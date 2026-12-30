using System;
using System.Threading;
using System.Threading.Tasks;

using RabbitMQ.Client;

namespace Messaging.RabbitMq
{
    /// <summary>
    /// One connection per service. It is opened on first use and opened again after a failure
    /// </summary>
    public sealed class RabbitMqConnection : IAsyncDisposable
    {
        private readonly ConnectionFactory _factory;
        private readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);
        private IConnection? _connection;

        public RabbitMqConnection(Uri uri)
        {
            _factory = new ConnectionFactory
            {
                Uri = uri,

                // The publisher and the consumer create their channels again themselves
                AutomaticRecoveryEnabled = false
            };
        }

        public async Task<IChannel> CreateChannelAsync(CancellationToken cancellationToken)
        {
            // With tracking enabled a publish call completes only after the broker has confirmed the message
            CreateChannelOptions options = new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true);
            IConnection connection = await GetConnectionAsync(cancellationToken);

            return await connection.CreateChannelAsync(options, cancellationToken);
        }

        public async ValueTask DisposeAsync()
        {
            if (_connection is not null)
            {
                await _connection.DisposeAsync();
            }

            _lock.Dispose();
        }

        private async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken)
        {
            await _lock.WaitAsync(cancellationToken);
            try
            {
                if (_connection is { IsOpen: true })
                {
                    return _connection;
                }

                if (_connection is not null)
                {
                    await _connection.DisposeAsync();
                    _connection = null;
                }

                _connection = await _factory.CreateConnectionAsync(cancellationToken);

                return _connection;
            }
            finally
            {
                _lock.Release();
            }
        }
    }
}
