using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Identity.Api.Contracts;
using Identity.Api.Domain;
using Identity.Api.Persistence;
using Identity.Api.Tokens;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Identity.Api.Services
{
    /// <summary>
    /// Issues and revokes tokens. A refresh token works only once: if it comes again, it could have been stolen,
    /// so all tokens of this login are revoked
    /// </summary>
    public class SessionService
    {
        private readonly IdentityDbContext _dbContext;
        private readonly TokenIssuer _tokenIssuer;
        private readonly TimeProvider _timeProvider;
        private readonly TokenSettings _settings;
        private readonly ILogger<SessionService> _logger;

        public SessionService(
            IdentityDbContext dbContext,
            TokenIssuer tokenIssuer,
            TimeProvider timeProvider,
            IOptions<TokenSettings> settings,
            ILogger<SessionService> logger)
        {
            _dbContext = dbContext;
            _tokenIssuer = tokenIssuer;
            _timeProvider = timeProvider;
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task<TokenResponse> StartAsync(User user, CancellationToken cancellationToken)
        {
            DateTimeOffset now = _timeProvider.GetUtcNow();
            await _dbContext.RefreshTokens
                .Where(token => token.UserId == user.Id && token.ExpiresAt < now)
                .ExecuteDeleteAsync(cancellationToken);

            return await IssueAsync(user, Guid.CreateVersion7(), cancellationToken);
        }

        /// <summary>
        /// Exchanges a refresh token for a new pair of tokens. Returns null if the token is not valid
        /// </summary>
        /// <param name="refreshToken">Token received at login or at the previous refresh</param>
        /// <param name="cancellationToken">Cancels the operation</param>
        public async Task<TokenResponse?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
        {
            DateTimeOffset now = _timeProvider.GetUtcNow();
            await using IDbContextTransaction transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            RefreshToken? token = await LockAsync(refreshToken, cancellationToken);
            if (token is null || token.RevokedAt is not null || token.ExpiresAt <= now)
            {
                return null;
            }

            if (token.UsedAt is not null)
            {
                _logger.LogWarning("Refresh token of user {UserId} is used again, the session is revoked", token.UserId);
                await RevokeFamilyAsync(token.FamilyId, now, cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return null;
            }

            await _dbContext.RefreshTokens
                .Where(item => item.Id == token.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.UsedAt, now), cancellationToken);
            User user = await _dbContext.Users.AsNoTracking().SingleAsync(item => item.Id == token.UserId, cancellationToken);
            TokenResponse response = await IssueAsync(user, token.FamilyId, cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return response;
        }

        public async Task EndAsync(string refreshToken, CancellationToken cancellationToken)
        {
            await using IDbContextTransaction transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            RefreshToken? token = await LockAsync(refreshToken, cancellationToken);
            if (token is not null)
            {
                await RevokeFamilyAsync(token.FamilyId, _timeProvider.GetUtcNow(), cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
        }

        /// <summary>
        /// Finds a token and locks its family until the end of the transaction.
        /// Otherwise a token issued at the same moment could survive the revocation of the family
        /// </summary>
        /// <param name="refreshToken">Token received from the client</param>
        /// <param name="cancellationToken">Cancels the operation</param>
        private async Task<RefreshToken?> LockAsync(string refreshToken, CancellationToken cancellationToken)
        {
            string hash = TokenIssuer.HashRefreshToken(refreshToken);
            IQueryable<RefreshToken> query = _dbContext.RefreshTokens.AsNoTracking().Where(item => item.TokenHash == hash);
            RefreshToken? token = await query.FirstOrDefaultAsync(cancellationToken);
            if (token is null)
            {
                return null;
            }

            await _dbContext.Database.ExecuteSqlAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({token.FamilyId.ToString()}, 0))", cancellationToken);

            // Another request could have changed the token while this one was waiting
            return await query.FirstOrDefaultAsync(cancellationToken);
        }

        private Task RevokeFamilyAsync(Guid familyId, DateTimeOffset revokedAt, CancellationToken cancellationToken)
        {
            return _dbContext.RefreshTokens
                .Where(item => item.FamilyId == familyId && item.RevokedAt == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.RevokedAt, revokedAt), cancellationToken);
        }

        private async Task<TokenResponse> IssueAsync(User user, Guid familyId, CancellationToken cancellationToken)
        {
            string refreshToken = TokenIssuer.CreateRefreshToken();
            _dbContext.RefreshTokens.Add(new RefreshToken(
                Guid.CreateVersion7(),
                user.Id,
                familyId,
                TokenIssuer.HashRefreshToken(refreshToken),
                _timeProvider.GetUtcNow() + _settings.RefreshTokenLifetime));
            await _dbContext.SaveChangesAsync(cancellationToken);

            return new TokenResponse
            {
                AccessToken = _tokenIssuer.CreateAccessToken(user),
                ExpiresInSeconds = (int)_settings.AccessTokenLifetime.TotalSeconds,
                RefreshToken = refreshToken
            };
        }
    }
}
