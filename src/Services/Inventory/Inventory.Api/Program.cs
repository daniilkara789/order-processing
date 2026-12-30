using System;
using System.Threading.Tasks;

using Inventory.Api.Handlers;
using Inventory.Api.Persistence;

using Messaging;
using Messaging.Contracts.Inventory;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Scalar.AspNetCore;

namespace Inventory.Api
{
    public class Program
    {
        private const string APPLY_MIGRATIONS_KEY = "Database:ApplyMigrationsOnStartup";
        private const string CONNECTION_STRING_NAME = "InventoryDb";
        private const string QUEUE_NAME = "inventory";

        public static async Task Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
            string connectionString = builder.Configuration.GetConnectionString(CONNECTION_STRING_NAME)
                ?? throw new InvalidOperationException($"Connection string '{CONNECTION_STRING_NAME}' is not configured.");

            builder.Services.AddDbContext<InventoryDbContext>(options => options.UseNpgsql(connectionString));
            builder.Services.AddMessaging<InventoryDbContext>(builder.Configuration, QUEUE_NAME, messaging => messaging
                .AddHandler<ReserveStock, ReserveStockHandler>()
                .AddHandler<ReleaseStock, ReleaseStockHandler>());
            builder.Services.AddControllers();
            builder.Services.AddProblemDetails();
            builder.Services.AddOpenApi();
            builder.Services.AddHealthChecks().AddDbContextCheck<InventoryDbContext>();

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
            InventoryDbContext dbContext = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            await dbContext.Database.MigrateAsync();
        }
    }
}
