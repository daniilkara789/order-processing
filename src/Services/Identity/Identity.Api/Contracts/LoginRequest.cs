using System.ComponentModel.DataAnnotations;

using Identity.Api.Domain;

namespace Identity.Api.Contracts
{
    public class LoginRequest
    {
        [Required]
        [StringLength(User.MAX_EMAIL_LENGTH)]
        public string Email { get; init; } = string.Empty;

        // The limit protects from hashing of huge strings
        [Required]
        [StringLength(RegisterRequest.MAX_PASSWORD_LENGTH)]
        public string Password { get; init; } = string.Empty;
    }
}
