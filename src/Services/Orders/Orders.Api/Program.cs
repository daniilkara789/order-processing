using System.Text.Json.Serialization;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Orders.Api.ErrorHandling;
using Orders.Application;
using Orders.Infrastructure;
using Orders.Infrastructure.Persistence;

using Scalar.AspNetCore;

namespace Orders.Api
{
    public class Program
    {
        private const string APPLY_MIGRATIONS_KEY = "Database:ApplyMigrationsOnStartup";

        public static async Task Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

            builder.Services.AddApplication();
            builder.Services.AddInfrastructure(builder.Configuration);
            builder.Services
                .AddControllers()
                .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
            builder.Services.AddProblemDetails();
            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            builder.Services.AddOpenApi();
            builder.Services.AddHealthChecks().AddDbContextCheck<OrdersDbContext>();

            WebApplication app = builder.Build();

            app.UseExceptionHandler();
            app.UseStatusCodePages();

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
                app.MapScalarApiReference();
            }

            app.MapControllers();

            // Liveness must not depend on the database, otherwise a database outage restarts healthy instances
            app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = registration => false });
            app.MapHealthChecks("/health/ready");

            if (app.Configuration.GetValue<bool>(APPLY_MIGRATIONS_KEY))
            {
                await ApplyMigrationsAsync(app);
            }

            await app.RunAsync();
        }

        private static async Task ApplyMigrationsAsync(WebApplication app)
        {
            await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
            OrdersDbContext dbContext = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
            await dbContext.Database.MigrateAsync();
        }
    }
}
