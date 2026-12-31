using System.Threading.Tasks;

using Gateway.Api.RateLimiting;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Scalar.AspNetCore;

using ServiceDefaults;
using ServiceDefaults.Telemetry;

namespace Gateway.Api
{
    /// <summary>
    /// The only public entry point. The routes are in appsettings.json, the tokens are validated by the services
    /// </summary>
    public class Program
    {
        private const string SERVICE_NAME = "gateway";
        private const string PROXY_SECTION = "ReverseProxy";

        private static readonly string[] _documentedServices = new[] { "identity", "orders", "inventory", "payments" };

        public static async Task Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

            builder.AddTelemetry(SERVICE_NAME);
            builder.Services.AddProblemDetails();
            builder.Services.AddHealthChecks();
            builder.Services.AddGatewayRateLimiting(builder.Configuration);
            builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection(PROXY_SECTION));

            WebApplication app = builder.Build();

            app.UseExceptionHandler();
            app.UseStatusCodePages();
            app.UseRateLimiter();
            app.MapDefaultHealthChecks();
            app.MapReverseProxy();
            if (app.Environment.IsDevelopment())
            {
                app.MapScalarApiReference(options =>
                {
                    for (int i = 0; i < _documentedServices.Length; i++)
                    {
                        options.AddDocument(_documentedServices[i], routePattern: $"/openapi/{_documentedServices[i]}.json");
                    }
                });
            }

            await app.RunAsync();
        }
    }
}
