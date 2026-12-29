using System;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Orders.Application.Abstractions;
using Orders.Infrastructure.Persistence;
using Orders.Infrastructure.Persistence.Queries;
using Orders.Infrastructure.Persistence.Repositories;

namespace Orders.Infrastructure
{
    public static class DependencyInjection
    {
        private const string CONNECTION_STRING_NAME = "OrdersDb";

        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            string connectionString = configuration.GetConnectionString(CONNECTION_STRING_NAME)
                ?? throw new InvalidOperationException($"Connection string '{CONNECTION_STRING_NAME}' is not configured.");

            services.AddDbContext<OrdersDbContext>(options => options.UseNpgsql(connectionString));
            services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<OrdersDbContext>());
            services.AddScoped<IOrderRepository, OrderRepository>();
            services.AddScoped<IProductRepository, ProductRepository>();
            services.AddScoped<IOrderQueries, OrderQueries>();

            return services;
        }
    }
}
