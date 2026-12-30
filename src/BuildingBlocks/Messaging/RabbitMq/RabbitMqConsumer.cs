using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Messaging.Inbox;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Messaging.RabbitMq
{
    /// <summary>
    /// Receives messages from the queue of the service and connects again after a failure
    /// </summary>
    public class RabbitMqConsumer : BackgroundService
    {
        private const ushort PREFETCH_COUNT = 10;
        private const string DEATH_HEADER = "x-death";
        private const string ERROR_HEADER = "x-error";

        private readonly RabbitMqConnection _connection;
        private readonly MessageEndpoint _endpoint;
        private readonly IMessageProcessor _processor;
        private readonly MessagingOptions _options;
        private readonly ILogger<RabbitMqConsumer> _logger;

        public RabbitMqConsumer(
            RabbitMqConnection connection,
            MessageEndpoint endpoint,
            IMessageProcessor processor,
            IOptions<MessagingOptions> options,
            ILogger<RabbitMqConsumer> logger)
        {
            _connection = connection;
            _endpoint = endpoint;
            _processor = processor;
            _options = options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ConsumeUntilClosedAsync(stoppingToken);
                }
                catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogWarning(exception, "Queue {QueueName} is unavailable, connecting again", _endpoint.QueueName);
                }

                await Task.Delay(_options.ReconnectDelay, stoppingToken);
            }
        }

        private async Task ConsumeUntilClosedAsync(CancellationToken cancellationToken)
        {
            await using IChannel channel = await _connection.CreateChannelAsync(cancellationToken);
            await RabbitMqTopology.DeclareExchangeAsync(channel, cancellationToken);
            await RabbitMqTopology.DeclareQueuesAsync(channel, _endpoint, _options.RetryDelay, cancellationToken);
            await channel.BasicQosAsync(prefetchSize: 0, PREFETCH_COUNT, global: false, cancellationToken);

            TaskCompletionSource closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            channel.ChannelShutdownAsync += (sender, arguments) =>
            {
                closed.TrySetException(new InvalidOperationException($"Channel is closed: {arguments.ReplyText}"));

                return Task.CompletedTask;
            };

            AsyncEventingBasicConsumer consumer = new AsyncEventingBasicConsumer(channel);
            consumer.UnregisteredAsync += (sender, arguments) =>
            {
                closed.TrySetException(new InvalidOperationException("Consumer is cancelled by the broker."));

                return Task.CompletedTask;
            };
            consumer.ReceivedAsync += async (sender, delivery) =>
            {
                try
                {
                    await HandleAsync(channel, delivery, cancellationToken);
                }
                catch (Exception exception)
                {
                    // The message is not acknowledged. Closing the channel returns it to the queue
                    closed.TrySetException(exception);
                }
            };

            await channel.BasicConsumeAsync(_endpoint.QueueName, autoAck: false, consumer, cancellationToken);
            _logger.LogInformation("Listening to queue {QueueName}", _endpoint.QueueName);

            await closed.Task.WaitAsync(cancellationToken);
        }

        private async Task HandleAsync(IChannel channel, BasicDeliverEventArgs delivery, CancellationToken cancellationToken)
        {
            using Activity? activity = MessagingTelemetry.Start(
                "process",
                ActivityKind.Consumer,
                delivery.BasicProperties.Type ?? delivery.RoutingKey,
                delivery.BasicProperties.MessageId,
                GetTraceParent(delivery.BasicProperties));
            try
            {
                await _processor.ProcessAsync(ReadMessage(delivery), cancellationToken);
            }
            catch (UnreadableMessageException exception)
            {
                activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
                await MoveToErrorQueueAsync(channel, delivery, exception, cancellationToken);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
                int attempt = GetFailedAttempts(delivery.BasicProperties) + 1;
                if (attempt < _options.MaxAttempts)
                {
                    _logger.LogWarning(
                        exception,
                        "Message {MessageId} failed, attempt {Attempt} of {MaxAttempts}",
                        delivery.BasicProperties.MessageId,
                        attempt,
                        _options.MaxAttempts);
                    await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken);

                    return;
                }

                await MoveToErrorQueueAsync(channel, delivery, exception, cancellationToken);
            }

            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken);
        }

        private async Task MoveToErrorQueueAsync(
            IChannel channel,
            BasicDeliverEventArgs delivery,
            Exception exception,
            CancellationToken cancellationToken)
        {
            _logger.LogError(
                exception,
                "Message {MessageId} is moved to {ErrorQueueName}",
                delivery.BasicProperties.MessageId,
                _endpoint.ErrorQueueName);

            // The old headers are dropped, so a message returned to the main queue by hand gets all its attempts again
            BasicProperties properties = new BasicProperties
            {
                MessageId = delivery.BasicProperties.MessageId,
                Type = delivery.BasicProperties.Type,
                ContentType = delivery.BasicProperties.ContentType,
                DeliveryMode = DeliveryModes.Persistent,
                Headers = new Dictionary<string, object?> { [ERROR_HEADER] = exception.Message }
            };
            await channel.BasicPublishAsync(
                RabbitMqTopology.DEFAULT_EXCHANGE_NAME,
                _endpoint.ErrorQueueName,
                mandatory: true,
                properties,
                delivery.Body,
                cancellationToken);
        }

        private static IncomingMessage ReadMessage(BasicDeliverEventArgs delivery)
        {
            if (!Guid.TryParse(delivery.BasicProperties.MessageId, out Guid messageId))
            {
                throw new UnreadableMessageException("Message id is missing or is not a GUID.");
            }

            // The type is used instead of the routing key, because the retry queue changes the key
            return new IncomingMessage(messageId, delivery.BasicProperties.Type ?? string.Empty, delivery.Body);
        }

        private static string? GetTraceParent(IReadOnlyBasicProperties properties)
        {
            return properties.Headers is not null
                && properties.Headers.TryGetValue(MessagingTelemetry.TRACE_PARENT_HEADER, out object? value)
                && value is byte[] bytes
                    ? Encoding.UTF8.GetString(bytes)
                    : null;
        }

        /// <summary>
        /// RabbitMQ counts in the x-death header how many times the message was rejected from the main queue
        /// </summary>
        /// <param name="properties">Properties of the received message</param>
        private int GetFailedAttempts(IReadOnlyBasicProperties properties)
        {
            if (properties.Headers is null
                || !properties.Headers.TryGetValue(DEATH_HEADER, out object? header)
                || header is not IList<object?> deaths)
            {
                return 0;
            }

            for (int i = 0; i < deaths.Count; i++)
            {
                if (deaths[i] is IDictionary<string, object?> death
                    && death.TryGetValue("queue", out object? queue)
                    && queue is byte[] queueName
                    && Encoding.UTF8.GetString(queueName) == _endpoint.QueueName
                    && death.TryGetValue("count", out object? count))
                {
                    return Convert.ToInt32(count, CultureInfo.InvariantCulture);
                }
            }

            return 0;
        }
    }
}
