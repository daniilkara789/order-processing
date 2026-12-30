using System;
using System.Threading.Tasks;

using Inventory.Api.Handlers;
using Inventory.Api.Persistence;

using Messaging;
using Messaging.Contracts.Inventory;

using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using ServiceDefaults;
using ServiceDefaults.Security;

namespace Inventory.Api
{
    public class Program
    {
        // Also the name of the queue
        private const string SERVICE_NAME = "inventory";
        private const string CONNECTION_STRING_NAME = "InventoryDb";

        public static async Task Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
            string connectionString = builder.Configuration.GetConnectionString(CONNECTION_STRING_NAME)
                ?? throw new InvalidOperationException($"Connection string '{CONNECTION_STRING_NAME}' is not configured.");

            builder.AddServiceDefaults(SERVICE_NAME);
            builder.Services.AddTokenAuthentication(builder.Configuration);
            builder.Services.AddDbContext<InventoryDbContext>(options => options.UseNpgsql(connectionString));
            builder.Services.AddHealthChecks().AddDbContextCheck<InventoryDbContext>();
            builder.Services.AddMessaging<InventoryDbContext>(builder.Configuration, SERVICE_NAME, messaging => messaging
                .AddHandler<ReserveStock, ReserveStockHandler>()
                .AddHandler<ReleaseStock, ReleaseStockHandler>());

            WebApplication app = builder.Build();
            app.UseServiceDefaults();
            await app.ApplyMigrationsIfEnabledAsync<InventoryDbContext>();

            await app.RunAsync();
        }
    }
}
