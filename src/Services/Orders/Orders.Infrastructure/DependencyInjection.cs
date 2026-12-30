using System;

using Messaging;
using Messaging.Contracts.Inventory;
using Messaging.Contracts.Payments;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Orders.Application.Abstractions;
using Orders.Application.Sagas;
using Orders.Infrastructure.Caching;
using Orders.Infrastructure.Persistence;
using Orders.Infrastructure.Persistence.Queries;
using Orders.Infrastructure.Persistence.Repositories;

using StackExchange.Redis;

namespace Orders.Infrastructure
{
    public static class DependencyInjection
    {
        private const string DATABASE_CONNECTION_NAME = "OrdersDb";
        private const string CACHE_CONNECTION_NAME = "Redis";
        private const string CACHE_KEY_PREFIX = "orders:";
        private const int CACHE_TIMEOUT_MILLISECONDS = 1000;
        private const string QUEUE_NAME = "orders";

        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            string connectionString = GetConnectionString(configuration, DATABASE_CONNECTION_NAME);

            services.AddDbContext<OrdersDbContext>(options => options.UseNpgsql(connectionString));
            services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<OrdersDbContext>());
            services.AddScoped<IOrderRepository, OrderRepository>();
            services.AddScoped<IOrderSagaRepository, OrderSagaRepository>();
            services.AddScoped<IProductRepository, ProductRepository>();
            services.AddScoped<IOrderQueries, OrderQueries>();
            services.AddCatalogCache(GetConnectionString(configuration, CACHE_CONNECTION_NAME));
            services.AddMessaging<OrdersDbContext>(configuration, QUEUE_NAME, builder => builder
                .AddHandler<StockReserved, OrderSagaCoordinator>()
                .AddHandler<StockReservationFailed, OrderSagaCoordinator>()
                .AddHandler<StockReleased, OrderSagaCoordinator>()
                .AddHandler<PaymentSucceeded, OrderSagaCoordinator>()
                .AddHandler<PaymentFailed, OrderSagaCoordinator>()
                .AddHandler<PaymentCancelled, OrderSagaCoordinator>());

            return services;
        }

        private static void AddCatalogCache(this IServiceCollection services, string connectionString)
        {
            // The service must work without Redis: connect in the background and do not make requests wait for it
            ConfigurationOptions redisOptions = ConfigurationOptions.Parse(connectionString);
            redisOptions.AbortOnConnectFail = false;
            redisOptions.ConnectTimeout = CACHE_TIMEOUT_MILLISECONDS;
            redisOptions.AsyncTimeout = CACHE_TIMEOUT_MILLISECONDS;
            redisOptions.BacklogPolicy = BacklogPolicy.FailFast;

            services.AddStackExchangeRedisCache(options =>
            {
                options.ConfigurationOptions = redisOptions;
                options.InstanceName = CACHE_KEY_PREFIX;
            });
            services.AddHybridCache();
            services.AddSingleton<IProductCatalog, CachedProductCatalog>();
        }

        private static string GetConnectionString(IConfiguration configuration, string name)
        {
            return configuration.GetConnectionString(name)
                ?? throw new InvalidOperationException($"Connection string '{name}' is not configured.");
        }
    }
}
