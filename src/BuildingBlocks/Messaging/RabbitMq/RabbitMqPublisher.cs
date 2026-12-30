using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Messaging.Outbox;

using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace Messaging.RabbitMq
{
    /// <summary>
    /// Used only by the outbox dispatcher, which sends messages one by one, so the channel needs no lock
    /// </summary>
    public sealed class RabbitMqPublisher : IMessagePublisher, IAsyncDisposable
    {
        private static readonly TimeSpan _confirmationTimeout = TimeSpan.FromSeconds(10);

        private readonly RabbitMqConnection _connection;
        private IChannel? _channel;

        public RabbitMqPublisher(RabbitMqConnection connection)
        {
            _connection = connection;
        }

        public async Task<bool> TryPublishAsync(OutboxMessage message, CancellationToken cancellationToken)
        {
            IChannel channel = await GetChannelAsync(cancellationToken);
            using Activity? activity = MessagingTelemetry.Start(
                "publish", ActivityKind.Producer, message.Name, message.MessageId.ToString(), message.TraceParent);
            BasicProperties properties = new BasicProperties
            {
                MessageId = message.MessageId.ToString(),
                Type = message.Name,
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent
            };
            string? traceParent = activity?.Id ?? message.TraceParent;
            if (traceParent is not null)
            {
                properties.Headers = new Dictionary<string, object?>
                {
                    [MessagingTelemetry.TRACE_PARENT_HEADER] = traceParent
                };
            }

            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(_confirmationTimeout);
            try
            {
                // Mandatory: a message that no queue receives is returned instead of being lost silently
                await channel.BasicPublishAsync(
                    RabbitMqTopology.EXCHANGE_NAME,
                    message.Name,
                    mandatory: true,
                    properties,
                    Encoding.UTF8.GetBytes(message.Payload),
                    timeout.Token);

                return true;
            }
            catch (PublishException exception)
            {
                activity?.SetStatus(ActivityStatusCode.Error, exception.Message);

                return false;
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_channel is not null)
            {
                await _channel.DisposeAsync();
            }
        }

        private async Task<IChannel> GetChannelAsync(CancellationToken cancellationToken)
        {
            if (_channel is { IsOpen: true })
            {
                return _channel;
            }

            if (_channel is not null)
            {
                await _channel.DisposeAsync();
                _channel = null;
            }

            IChannel channel = await _connection.CreateChannelAsync(cancellationToken);
            await RabbitMqTopology.DeclareExchangeAsync(channel, cancellationToken);
            _channel = channel;

            return channel;
        }
    }
}
