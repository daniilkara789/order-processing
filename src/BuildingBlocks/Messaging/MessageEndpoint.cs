using System.Collections.Generic;

namespace Messaging
{
    /// <summary>
    /// Queue of the service and the messages that it receives, keyed by the message name
    /// </summary>
    public class MessageEndpoint
    {
        public string QueueName { get; }
        public string RetryQueueName { get { return $"{QueueName}.retry"; } }
        public string ErrorQueueName { get { return $"{QueueName}.error"; } }
        public IReadOnlyDictionary<string, MessageSubscription> Subscriptions { get; }

        public MessageEndpoint(string queueName, IReadOnlyDictionary<string, MessageSubscription> subscriptions)
        {
            QueueName = queueName;
            Subscriptions = subscriptions;
        }
    }
}
