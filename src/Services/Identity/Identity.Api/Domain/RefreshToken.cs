using System;

namespace Identity.Api.Domain
{
    /// <summary>
    /// One-time token. All tokens received one from another after a login form a family
    /// </summary>
    public class RefreshToken
    {
        public const int HASH_LENGTH = 64;

        public Guid Id { get; private set; }
        public Guid UserId { get; private set; }
        public Guid FamilyId { get; private set; }
        public string TokenHash { get; private set; }
        public DateTimeOffset ExpiresAt { get; private set; }
        public DateTimeOffset? UsedAt { get; private set; }
        public DateTimeOffset? RevokedAt { get; private set; }

        public RefreshToken(Guid id, Guid userId, Guid familyId, string tokenHash, DateTimeOffset expiresAt)
        {
            Id = id;
            UserId = userId;
            FamilyId = familyId;
            TokenHash = tokenHash;
            ExpiresAt = expiresAt;
        }
    }
}
