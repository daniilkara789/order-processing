using System;
using System.Security.Claims;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace ServiceDefaults.Security
{
    public static class TokenAuthenticationExtensions
    {
        private static readonly TimeSpan _clockSkew = TimeSpan.FromSeconds(30);

        /// <summary>
        /// Validates access tokens in the service itself, so it is protected even if a request bypasses the gateway.
        /// Every endpoint requires a token unless it is explicitly anonymous
        /// </summary>
        /// <param name="services">Service collection</param>
        /// <param name="configuration">Contains the Authentication section</param>
        public static IServiceCollection AddTokenAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            TokenAuthenticationOptions settings = configuration
                .GetSection(TokenAuthenticationOptions.SECTION_NAME)
                .Get<TokenAuthenticationOptions>() ?? new TokenAuthenticationOptions();
            if (string.IsNullOrWhiteSpace(settings.Authority))
            {
                throw new InvalidOperationException(
                    $"'{TokenAuthenticationOptions.SECTION_NAME}:{nameof(settings.Authority)}' is not configured.");
            }

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
            {
                options.Authority = settings.Authority;
                options.RequireHttpsMetadata = settings.RequireHttpsMetadata;
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = settings.Issuer,
                    ValidAudience = settings.Audience,
                    ValidAlgorithms = new[] { SecurityAlgorithms.RsaSha256 },
                    NameClaimType = TokenClaims.USER_ID,
                    RoleClaimType = TokenClaims.ROLE,
                    ClockSkew = _clockSkew
                };
            });
            services.AddAuthorizationBuilder()
                .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

            return services;
        }

        public static Guid GetUserId(this ClaimsPrincipal user)
        {
            string? value = user.FindFirstValue(TokenClaims.USER_ID);

            return Guid.TryParse(value, out Guid userId)
                ? userId
                : throw new InvalidOperationException("The token does not contain a valid user id.");
        }
    }
}
