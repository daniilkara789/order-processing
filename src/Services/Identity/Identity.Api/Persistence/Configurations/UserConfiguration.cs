using Identity.Api.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Api.Persistence.Configurations
{
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        private const int MAX_ROLE_LENGTH = 20;

        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.ToTable("users");
            builder.HasKey(user => user.Id);
            builder.Property(user => user.Id).ValueGeneratedNever();
            builder.Property(user => user.Email).HasMaxLength(User.MAX_EMAIL_LENGTH);
            builder.Property(user => user.Role).HasMaxLength(MAX_ROLE_LENGTH);
            builder.HasIndex(user => user.Email).IsUnique();
        }
    }
}
