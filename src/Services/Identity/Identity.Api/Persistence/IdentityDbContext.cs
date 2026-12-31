using Identity.Api.Domain;

using Microsoft.EntityFrameworkCore;

namespace Identity.Api.Persistence
{
    public class IdentityDbContext : DbContext
    {
        public DbSet<User> Users { get { return Set<User>(); } }
        public DbSet<RefreshToken> RefreshTokens { get { return Set<RefreshToken>(); } }

        public IdentityDbContext(DbContextOptions<IdentityDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
        }
    }
}
