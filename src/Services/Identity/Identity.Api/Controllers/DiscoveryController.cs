using Identity.Api.Tokens;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Identity.Api.Controllers
{
    /// <summary>
    /// Standard OpenID Connect addresses. The other services load the public key from here
    /// </summary>
    [ApiController]
    [ApiExplorerSettings(IgnoreApi = true)]
    [Route(".well-known")]
    public class DiscoveryController : ControllerBase
    {
        private readonly SigningKeyProvider _keyProvider;
        private readonly TokenSettings _settings;

        public DiscoveryController(SigningKeyProvider keyProvider, IOptions<TokenSettings> settings)
        {
            _keyProvider = keyProvider;
            _settings = settings.Value;
        }

        [HttpGet("openid-configuration")]
        public IActionResult GetConfiguration()
        {
            return Ok(new
            {
                issuer = _settings.Issuer,
                jwks_uri = $"{Request.Scheme}://{Request.Host}/.well-known/jwks.json"
            });
        }

        [HttpGet("jwks.json")]
        public IActionResult GetKeys()
        {
            // Only the public part of the key: the modulus and the exponent
            JsonWebKey key = JsonWebKeyConverter.ConvertFromRSASecurityKey(_keyProvider.Key);

            return Ok(new
            {
                keys = new[]
                {
                    new { kty = key.Kty, use = "sig", alg = SecurityAlgorithms.RsaSha256, kid = key.Kid, n = key.N, e = key.E }
                }
            });
        }
    }
}
