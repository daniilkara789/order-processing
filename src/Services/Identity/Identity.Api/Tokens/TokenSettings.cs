using System;

using ServiceDefaults.Security;

namespace Identity.Api.Tokens
{
    public class TokenSettings
    {
        public const string SECTION_NAME = "Tokens";

        /// <summary>
        /// PEM file with the private RSA key. In Development it is created automatically
        /// </summary>
        public string SigningKeyPath { get; set; } = string.Empty;

        public string Issuer { get; set; } = TokenAuthenticationOptions.DEFAULT_ISSUER;
        public string Audience { get; set; } = TokenAuthenticationOptions.DEFAULT_AUDIENCE;
        public TimeSpan AccessTokenLifetime { get; set; } = TimeSpan.FromMinutes(15);
        public TimeSpan RefreshTokenLifetime { get; set; } = TimeSpan.FromDays(14);
    }
}
