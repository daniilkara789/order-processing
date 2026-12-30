using System.Threading.Tasks;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

using Orders.Api.ErrorHandling;
using Orders.Api.Security;
using Orders.Application;
using Orders.Application.Abstractions;
using Orders.Infrastructure;
using Orders.Infrastructure.Persistence;

using ServiceDefaults;
using ServiceDefaults.Security;

namespace Orders.Api
{
    public class Program
    {
        private const string SERVICE_NAME = "orders";

        public static async Task Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

            builder.AddServiceDefaults(SERVICE_NAME);
            builder.Services.AddTokenAuthentication(builder.Configuration);
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
            builder.Services.AddApplication();
            builder.Services.AddInfrastructure(builder.Configuration);
            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            builder.Services.AddHealthChecks().AddDbContextCheck<OrdersDbContext>();

            WebApplication app = builder.Build();
            app.UseServiceDefaults();
            await app.ApplyMigrationsIfEnabledAsync<OrdersDbContext>();

            await app.RunAsync();
        }
    }
}
