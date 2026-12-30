using System;

using Messaging;
using Messaging.Contracts.Inventory;
using Messaging.Contracts.Payments;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Orders.Application.Abstractions;
using Orders.Application.Sagas;
using Orders.Infrastructure.Persistence;
using Orders.Infrastructure.Persistence.Queries;
using Orders.Infrastructure.Persistence.Repositories;

namespace Orders.Infrastructure
{
    public static class DependencyInjection
    {
        private const string CONNECTION_STRING_NAME = "OrdersDb";
        private const string QUEUE_NAME = "orders";

        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            string connectionString = configuration.GetConnectionString(CONNECTION_STRING_NAME)
                ?? throw new InvalidOperationException($"Connection string '{CONNECTION_STRING_NAME}' is not configured.");

            services.AddDbContext<OrdersDbContext>(options => options.UseNpgsql(connectionString));
            services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<OrdersDbContext>());
            services.AddScoped<IOrderRepository, OrderRepository>();
            services.AddScoped<IOrderSagaRepository, OrderSagaRepository>();
            services.AddScoped<IProductRepository, ProductRepository>();
            services.AddScoped<IOrderQueries, OrderQueries>();
            services.AddMessaging<OrdersDbContext>(configuration, QUEUE_NAME, builder => builder
                .AddHandler<StockReserved, OrderSagaCoordinator>()
                .AddHandler<StockReservationFailed, OrderSagaCoordinator>()
                .AddHandler<StockReleased, OrderSagaCoordinator>()
                .AddHandler<PaymentSucceeded, OrderSagaCoordinator>()
                .AddHandler<PaymentFailed, OrderSagaCoordinator>()
                .AddHandler<PaymentCancelled, OrderSagaCoordinator>());

            return services;
        }
    }
}
