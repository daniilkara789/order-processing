using System.Text.Json.Serialization;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using ServiceDefaults.Security;
using ServiceDefaults.Telemetry;

namespace ServiceDefaults
{
    /// <summary>
    /// Setup that is the same in all services
    /// </summary>
    public static class ServiceDefaultsExtensions
    {
        private const string APPLY_MIGRATIONS_KEY = "Database:ApplyMigrationsOnStartup";

        public static WebApplicationBuilder AddServiceDefaults(this WebApplicationBuilder builder, string serviceName)
        {
            builder.AddTelemetry(serviceName);
            builder.Services
                .AddControllers()
                .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
            builder.Services.AddProblemDetails();
            builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecurityTransformer>());
            builder.Services.AddHealthChecks();

            return builder;
        }

        public static WebApplication UseServiceDefaults(this WebApplication app)
        {
            app.UseExceptionHandler();

            // Goes before the authentication, so 401 and 403 also get a ProblemDetails body
            app.UseStatusCodePages();
            app.UseAuthentication();
            app.UseAuthorization();

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi().AllowAnonymous();
            }

            app.MapControllers();
            app.MapDefaultHealthChecks();

            return app;
        }

        public static WebApplication MapDefaultHealthChecks(this WebApplication app)
        {
            // Liveness must not depend on the database, otherwise a database outage restarts healthy instances
            app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = registration => false }).AllowAnonymous();
            app.MapHealthChecks("/health/ready").AllowAnonymous();

            return app;
        }

        public static async Task ApplyMigrationsIfEnabledAsync<TDbContext>(this WebApplication app)
            where TDbContext : DbContext
        {
            if (!app.Configuration.GetValue<bool>(APPLY_MIGRATIONS_KEY))
            {
                return;
            }

            await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
            TDbContext dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();
            await dbContext.Database.MigrateAsync();
        }
    }
}
