using System;

using FluentValidation;

using Microsoft.Extensions.DependencyInjection;

using Orders.Application.Sagas;
using Orders.Application.Services;

namespace Orders.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddSingleton(TimeProvider.System);
            services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
            services.AddScoped<IOrderService, OrderService>();
            services.AddScoped<IOrderSagaCoordinator, OrderSagaCoordinator>();

            return services;
        }
    }
}
