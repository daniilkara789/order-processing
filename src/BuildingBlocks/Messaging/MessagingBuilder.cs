using System.Collections.Generic;

using Messaging.Abstractions;

using Microsoft.Extensions.DependencyInjection;

namespace Messaging
{
    /// <summary>
    /// Collects the messages that the service subscribes to
    /// </summary>
    public class MessagingBuilder
    {
        private readonly IServiceCollection _services;
        private readonly Dictionary<string, MessageSubscription> _subscriptions = new Dictionary<string, MessageSubscription>();

        public IReadOnlyDictionary<string, MessageSubscription> Subscriptions { get { return _subscriptions; } }

        public MessagingBuilder(IServiceCollection services)
        {
            _services = services;
        }

        public MessagingBuilder AddHandler<TMessage, THandler>()
            where TMessage : class
            where THandler : class, IMessageHandler<TMessage>
        {
            _services.AddScoped<IMessageHandler<TMessage>, THandler>();
            _subscriptions.Add(MessageSerializer.GetName(typeof(TMessage)), new MessageSubscription(
                typeof(TMessage),
                (provider, message, cancellationToken) => provider
                    .GetRequiredService<IMessageHandler<TMessage>>()
                    .HandleAsync((TMessage)message, cancellationToken)));

            return this;
        }
    }
}
