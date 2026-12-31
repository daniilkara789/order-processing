using System.ComponentModel.DataAnnotations;

namespace Identity.Api.Contracts
{
    public class RefreshRequest
    {
        private const int MAX_TOKEN_LENGTH = 100;

        [Required]
        [StringLength(MAX_TOKEN_LENGTH)]
        public string RefreshToken { get; init; } = string.Empty;
    }
}
