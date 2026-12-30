using System;
using System.Threading.Tasks;

using Messaging;
using Messaging.Contracts.Payments;

using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Payments.Api.Gateway;
using Payments.Api.Handlers;
using Payments.Api.Persistence;

using ServiceDefaults;
using ServiceDefaults.Security;

namespace Payments.Api
{
    public class Program
    {
        // Also the name of the queue
        private const string SERVICE_NAME = "payments";
        private const string CONNECTION_STRING_NAME = "PaymentsDb";

        public static async Task Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
            string connectionString = builder.Configuration.GetConnectionString(CONNECTION_STRING_NAME)
                ?? throw new InvalidOperationException($"Connection string '{CONNECTION_STRING_NAME}' is not configured.");

            builder.AddServiceDefaults(SERVICE_NAME);
            builder.Services.AddTokenAuthentication(builder.Configuration);
            builder.Services.AddDbContext<PaymentsDbContext>(options => options.UseNpgsql(connectionString));
            builder.Services.AddHealthChecks().AddDbContextCheck<PaymentsDbContext>();
            builder.Services.Configure<FakePaymentGatewayOptions>(
                builder.Configuration.GetSection(FakePaymentGatewayOptions.SECTION_NAME));
            builder.Services.AddSingleton<IPaymentGateway, FakePaymentGateway>();
            builder.Services.AddMessaging<PaymentsDbContext>(builder.Configuration, SERVICE_NAME, messaging => messaging
                .AddHandler<ProcessPayment, ProcessPaymentHandler>()
                .AddHandler<CancelPayment, CancelPaymentHandler>());

            WebApplication app = builder.Build();
            app.UseServiceDefaults();
            await app.ApplyMigrationsIfEnabledAsync<PaymentsDbContext>();

            await app.RunAsync();
        }
    }
}
