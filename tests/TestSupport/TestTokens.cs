using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

using ServiceDefaults.Security;

namespace TestSupport
{
    /// <summary>
    /// Replaces the Identity service in the tests of a single service. The validation of tokens stays real
    /// </summary>
    public static class TestTokens
    {
        private static readonly RsaSecurityKey _trustedKey = CreateKey();

        /// <summary>
        /// Makes the service trust the key of the tests
        /// </summary>
        /// <param name="builder">Host of the service</param>
        public static void Configure(IWebHostBuilder builder)
        {
            OpenIdConnectConfiguration configuration = new OpenIdConnectConfiguration();
            configuration.SigningKeys.Add(_trustedKey);
            builder.ConfigureServices(services => services.Configure<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme, options => options.Configuration = configuration));
        }

        public static void Authorize(this HttpClient client, string accessToken)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                JwtBearerDefaults.AuthenticationScheme, accessToken);
        }

        public static string Create(Guid userId, string role)
        {
            return Create(userId, role, _trustedKey, TokenAuthenticationOptions.DEFAULT_AUDIENCE, TimeSpan.FromMinutes(5));
        }

        public static string CreateExpired(Guid userId, string role)
        {
            return Create(userId, role, _trustedKey, TokenAuthenticationOptions.DEFAULT_AUDIENCE, TimeSpan.FromMinutes(-5));
        }

        public static string CreateForOtherAudience(Guid userId, string role)
        {
            return Create(userId, role, _trustedKey, "other-system", TimeSpan.FromMinutes(5));
        }

        /// <summary>
        /// The key has the same id as the trusted one, so only the signature is wrong
        /// </summary>
        /// <param name="userId">User id in the token</param>
        /// <param name="role">Role in the token</param>
        public static string CreateWithWrongSignature(Guid userId, string role)
        {
            return Create(userId, role, CreateKey(), TokenAuthenticationOptions.DEFAULT_AUDIENCE, TimeSpan.FromMinutes(5));
        }

        private static RsaSecurityKey CreateKey()
        {
            return new RsaSecurityKey(RSA.Create(2048)) { KeyId = "test-key" };
        }

        private static string Create(Guid userId, string role, RsaSecurityKey key, string audience, TimeSpan expiresIn)
        {
            DateTime now = DateTime.UtcNow;

            return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = TokenAuthenticationOptions.DEFAULT_ISSUER,
                Audience = audience,
                IssuedAt = now.AddHours(-1),
                NotBefore = now.AddHours(-1),
                Expires = now + expiresIn,
                Claims = new Dictionary<string, object>
                {
                    [TokenClaims.USER_ID] = userId.ToString(),
                    [TokenClaims.ROLE] = role
                },
                SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256)
            });
        }
    }
}
