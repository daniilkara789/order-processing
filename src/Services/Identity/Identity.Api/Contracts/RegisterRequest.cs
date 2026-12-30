using System.ComponentModel.DataAnnotations;

using Identity.Api.Domain;

namespace Identity.Api.Contracts
{
    public class RegisterRequest
    {
        public const int MIN_PASSWORD_LENGTH = 8;
        public const int MAX_PASSWORD_LENGTH = 128;

        [Required]
        [EmailAddress]
        [StringLength(User.MAX_EMAIL_LENGTH)]
        public string Email { get; init; } = string.Empty;

        [Required]
        [StringLength(MAX_PASSWORD_LENGTH, MinimumLength = MIN_PASSWORD_LENGTH)]
        public string Password { get; init; } = string.Empty;
    }
}
