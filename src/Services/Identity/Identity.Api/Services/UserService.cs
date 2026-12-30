using System;
using System.Threading;
using System.Threading.Tasks;

using Identity.Api.Domain;
using Identity.Api.Persistence;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace Identity.Api.Services
{
    public class UserService
    {
        private readonly IdentityDbContext _dbContext;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly TimeProvider _timeProvider;

        public UserService(IdentityDbContext dbContext, IPasswordHasher<User> passwordHasher, TimeProvider timeProvider)
        {
            _dbContext = dbContext;
            _passwordHasher = passwordHasher;
            _timeProvider = timeProvider;
        }

        /// <summary>
        /// Creates a user. Returns false if the email is already registered
        /// </summary>
        /// <param name="email">Email, used as the login</param>
        /// <param name="password">Password, only its hash is saved</param>
        /// <param name="role">Role of the user</param>
        /// <param name="cancellationToken">Cancels the operation</param>
        public async Task<bool> TryCreateAsync(string email, string password, string role, CancellationToken cancellationToken)
        {
            // The hasher does not use the user, it only has such a parameter
            string passwordHash = _passwordHasher.HashPassword(null!, password);
            _dbContext.Users.Add(new User(
                Guid.CreateVersion7(), User.NormalizeEmail(email), passwordHash, role, _timeProvider.GetUtcNow()));
            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);

                return true;
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                return false;
            }
        }

        public async Task<User?> FindByCredentialsAsync(string email, string password, CancellationToken cancellationToken)
        {
            string normalizedEmail = User.NormalizeEmail(email);
            User? user = await _dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Email == normalizedEmail, cancellationToken);
            if (user is null)
            {
                // Takes as long as a real check, so the response time does not reveal which emails are registered
                _passwordHasher.HashPassword(null!, password);

                return null;
            }

            PasswordVerificationResult result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);

            return result == PasswordVerificationResult.Failed ? null : user;
        }
    }
}
