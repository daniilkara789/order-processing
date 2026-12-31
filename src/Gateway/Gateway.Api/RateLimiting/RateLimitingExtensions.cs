using System;
using System.Globalization;
using System.Threading;
using System.Threading.RateLimiting;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Gateway.Api.RateLimiting
{
    public static class RateLimitingExtensions
    {
        // Used by the "auth" route in appsettings.json
        private const string AUTH_POLICY = "auth";
        private const string UNKNOWN_ADDRESS = "unknown";

        private static readonly TimeSpan _window = TimeSpan.FromMinutes(1);

        public static IServiceCollection AddGatewayRateLimiting(this IServiceCollection services, IConfiguration configuration)
        {
            RateLimitOptions limits = configuration.GetSection(RateLimitOptions.SECTION_NAME).Get<RateLimitOptions>()
                ?? new RateLimitOptions();

            return services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = WriteRejectionAsync;
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(
                    context => CreatePartition(context, limits.RequestsPerMinute));
                options.AddPolicy(AUTH_POLICY, context => CreatePartition(context, limits.AuthRequestsPerMinute));
            });
        }

        private static RateLimitPartition<string> CreatePartition(HttpContext context, int requestsPerMinute)
        {
            string address = context.Connection.RemoteIpAddress?.ToString() ?? UNKNOWN_ADDRESS;

            return RateLimitPartition.GetFixedWindowLimiter(address, key => new FixedWindowRateLimiterOptions
            {
                PermitLimit = requestsPerMinute,
                Window = _window
            });
        }

        private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
        {
            if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
            {
                context.HttpContext.Response.Headers.RetryAfter =
                    Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
            }

            IProblemDetailsService problemDetailsService =
                context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
            await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = context.HttpContext,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Too many requests",
                    Detail = "Wait before sending the next request."
                }
            });
        }
    }
}
