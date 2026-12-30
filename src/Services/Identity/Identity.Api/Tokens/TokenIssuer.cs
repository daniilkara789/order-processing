using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

using Identity.Api.Domain;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

using ServiceDefaults.Security;

namespace Identity.Api.Tokens
{
    public class TokenIssuer
    {
        private const int REFRESH_TOKEN_BYTES = 32;

        private readonly JsonWebTokenHandler _handler = new JsonWebTokenHandler();
        private readonly SigningKeyProvider _keyProvider;
        private readonly TimeProvider _timeProvider;
        private readonly TokenSettings _settings;

        public TokenIssuer(SigningKeyProvider keyProvider, TimeProvider timeProvider, IOptions<TokenSettings> settings)
        {
            _keyProvider = keyProvider;
            _timeProvider = timeProvider;
            _settings = settings.Value;
        }

        public string CreateAccessToken(User user)
        {
            DateTime issuedAt = _timeProvider.GetUtcNow().UtcDateTime;

            return _handler.CreateToken(new SecurityTokenDescriptor
            {
                Issuer = _settings.Issuer,
                Audience = _settings.Audience,
                IssuedAt = issuedAt,
                NotBefore = issuedAt,
                Expires = issuedAt + _settings.AccessTokenLifetime,
                Claims = new Dictionary<string, object>
                {
                    [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString(),
                    [TokenClaims.USER_ID] = user.Id.ToString(),
                    [TokenClaims.ROLE] = user.Role
                },
                SigningCredentials = new SigningCredentials(_keyProvider.Key, SecurityAlgorithms.RsaSha256)
            });
        }

        public static string CreateRefreshToken()
        {
            return Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(REFRESH_TOKEN_BYTES));
        }

        /// <summary>
        /// The token is random and long, so a fast hash without salt is enough
        /// </summary>
        /// <param name="token">Refresh token received from the client</param>
        public static string HashRefreshToken(string token)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        }
    }
}
