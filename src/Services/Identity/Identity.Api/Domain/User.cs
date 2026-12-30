using System;

namespace Identity.Api.Domain
{
    public class User
    {
        public const int MAX_EMAIL_LENGTH = 254;

        public Guid Id { get; private set; }
        public string Email { get; private set; }
        public string PasswordHash { get; private set; }
        public string Role { get; private set; }
        public DateTimeOffset CreatedAt { get; private set; }

        public User(Guid id, string email, string passwordHash, string role, DateTimeOffset createdAt)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(email);
            ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
            ArgumentException.ThrowIfNullOrWhiteSpace(role);

            Id = id;
            Email = email;
            PasswordHash = passwordHash;
            Role = role;
            CreatedAt = createdAt;
        }

        /// <summary>
        /// Emails are compared without regard to case
        /// </summary>
        /// <param name="email">Email as the user typed it</param>
        public static string NormalizeEmail(string email)
        {
            return email.Trim().ToLowerInvariant();
        }
    }
}
