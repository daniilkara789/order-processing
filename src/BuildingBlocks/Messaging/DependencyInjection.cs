using System;

using Messaging.Abstractions;
using Messaging.Inbox;
using Messaging.Outbox;
using Messaging.RabbitMq;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Messaging
{
    public static class DependencyInjection
    {
        private const string CONNECTION_STRING_NAME = "RabbitMq";

        /// <summary>
        /// Adds the outbox, the inbox and the RabbitMQ transport. The context must call AddMessaging on its model builder
        /// </summary>
        /// <param name="services">Service collection</param>
        /// <param name="configuration">Contains the RabbitMq connection string and the Messaging section</param>
        /// <param name="queueName">Queue of this service</param>
        /// <param name="configure">Registers the message handlers</param>
        public static IServiceCollection AddMessaging<TDbContext>(
            this IServiceCollection services,
            IConfiguration configuration,
            string queueName,
            Action<MessagingBuilder> configure)
            where TDbContext : DbContext
        {
            string connectionString = configuration.GetConnectionString(CONNECTION_STRING_NAME)
                ?? throw new InvalidOperationException($"Connection string '{CONNECTION_STRING_NAME}' is not configured.");

            MessagingBuilder builder = new MessagingBuilder(services);
            configure(builder);

            services.Configure<MessagingOptions>(configuration.GetSection(MessagingOptions.SECTION_NAME));
            services.TryAddSingleton(TimeProvider.System);
            services.AddSingleton(new MessageEndpoint(queueName, builder.Subscriptions));

            // Created by the container, so the container also closes the connection
            services.AddSingleton(provider => new RabbitMqConnection(new Uri(connectionString)));
            services.AddSingleton<IMessagePublisher, RabbitMqPublisher>();
            services.AddSingleton<IMessageProcessor, MessageProcessor<TDbContext>>();
            services.AddScoped<IOutbox, Outbox<TDbContext>>();
            services.AddHostedService<OutboxDispatcher<TDbContext>>();
            services.AddHostedService<InboxCleaner<TDbContext>>();
            services.AddHostedService<RabbitMqConsumer>();

            return services;
        }
    }
}
