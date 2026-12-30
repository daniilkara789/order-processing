using System;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

using Messaging;
using Messaging.Contracts.Payments;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Payments.Api.Gateway;
using Payments.Api.Handlers;
using Payments.Api.Persistence;

using Scalar.AspNetCore;

namespace Payments.Api
{
    public class Program
    {
        private const string APPLY_MIGRATIONS_KEY = "Database:ApplyMigrationsOnStartup";
        private const string CONNECTION_STRING_NAME = "PaymentsDb";
        private const string QUEUE_NAME = "payments";

        public static async Task Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
            string connectionString = builder.Configuration.GetConnectionString(CONNECTION_STRING_NAME)
                ?? throw new InvalidOperationException($"Connection string '{CONNECTION_STRING_NAME}' is not configured.");

            builder.Services.AddDbContext<PaymentsDbContext>(options => options.UseNpgsql(connectionString));
            builder.Services.Configure<FakePaymentGatewayOptions>(
                builder.Configuration.GetSection(FakePaymentGatewayOptions.SECTION_NAME));
            builder.Services.AddSingleton<IPaymentGateway, FakePaymentGateway>();
            builder.Services.AddMessaging<PaymentsDbContext>(builder.Configuration, QUEUE_NAME, messaging => messaging
                .AddHandler<ProcessPayment, ProcessPaymentHandler>()
                .AddHandler<CancelPayment, CancelPaymentHandler>());
            builder.Services
                .AddControllers()
                .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
            builder.Services.AddProblemDetails();
            builder.Services.AddOpenApi();
            builder.Services.AddHealthChecks().AddDbContextCheck<PaymentsDbContext>();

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
            PaymentsDbContext dbContext = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            await dbContext.Database.MigrateAsync();
        }
    }
}
