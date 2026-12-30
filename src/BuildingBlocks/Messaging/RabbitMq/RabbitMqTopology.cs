using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using RabbitMQ.Client;

namespace Messaging.RabbitMq
{
    /// <summary>
    /// Exchange and queues. A failed message goes to the retry queue, waits there and returns to the main queue
    /// </summary>
    public static class RabbitMqTopology
    {
        public const string EXCHANGE_NAME = "order-processing";

        // The default exchange routes a message to the queue whose name equals the routing key
        public const string DEFAULT_EXCHANGE_NAME = "";

        public static Task DeclareExchangeAsync(IChannel channel, CancellationToken cancellationToken)
        {
            return channel.ExchangeDeclareAsync(
                EXCHANGE_NAME, ExchangeType.Direct, durable: true, autoDelete: false, cancellationToken: cancellationToken);
        }

        public static async Task DeclareQueuesAsync(
            IChannel channel,
            MessageEndpoint endpoint,
            TimeSpan retryDelay,
            CancellationToken cancellationToken)
        {
            Dictionary<string, object?> errorArguments = new Dictionary<string, object?> { ["x-queue-type"] = "quorum" };
            Dictionary<string, object?> retryArguments = CreateArguments(endpoint.QueueName);
            retryArguments["x-message-ttl"] = (long)retryDelay.TotalMilliseconds;

            await DeclareQueueAsync(channel, endpoint.ErrorQueueName, errorArguments, cancellationToken);
            await DeclareQueueAsync(channel, endpoint.RetryQueueName, retryArguments, cancellationToken);
            await DeclareQueueAsync(channel, endpoint.QueueName, CreateArguments(endpoint.RetryQueueName), cancellationToken);

            foreach (string messageName in endpoint.Subscriptions.Keys)
            {
                await channel.QueueBindAsync(
                    endpoint.QueueName, EXCHANGE_NAME, messageName, cancellationToken: cancellationToken);
            }
        }

        private static Dictionary<string, object?> CreateArguments(string deadLetterQueueName)
        {
            return new Dictionary<string, object?>
            {
                ["x-queue-type"] = "quorum",
                ["x-dead-letter-exchange"] = DEFAULT_EXCHANGE_NAME,
                ["x-dead-letter-routing-key"] = deadLetterQueueName,

                // Without these two a message can be lost while it moves between the queues
                ["x-dead-letter-strategy"] = "at-least-once",
                ["x-overflow"] = "reject-publish"
            };
        }

        private static Task DeclareQueueAsync(
            IChannel channel,
            string queueName,
            Dictionary<string, object?> arguments,
            CancellationToken cancellationToken)
        {
            return channel.QueueDeclareAsync(
                queueName, durable: true, exclusive: false, autoDelete: false, arguments, cancellationToken: cancellationToken);
        }
    }
}
