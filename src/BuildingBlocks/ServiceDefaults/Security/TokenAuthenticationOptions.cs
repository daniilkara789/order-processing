using System.ComponentModel.DataAnnotations;

namespace ServiceDefaults.Security
{
    public class TokenAuthenticationOptions
    {
        public const string SECTION_NAME = "Authentication";
        public const string DEFAULT_ISSUER = "order-processing-identity";
        public const string DEFAULT_AUDIENCE = "order-processing";

        /// <summary>
        /// Address of the Identity service, the public keys are loaded from it
        /// </summary>
        [Required]
        public string Authority { get; set; } = string.Empty;

        public string Issuer { get; set; } = DEFAULT_ISSUER;
        public string Audience { get; set; } = DEFAULT_AUDIENCE;
        public bool RequireHttpsMetadata { get; set; } = true;
    }
}
