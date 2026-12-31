using System;
using System.Threading;
using System.Threading.Tasks;

using Identity.Api.Domain;
using Identity.Api.Persistence;
using Identity.Api.Services;
using Identity.Api.Tokens;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using ServiceDefaults;
using ServiceDefaults.Security;

namespace Identity.Api
{
    public class Program
    {
        private const string SERVICE_NAME = "identity";
        private const string CONNECTION_STRING_NAME = "IdentityDb";

        public static async Task Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
            string connectionString = builder.Configuration.GetConnectionString(CONNECTION_STRING_NAME)
                ?? throw new InvalidOperationException($"Connection string '{CONNECTION_STRING_NAME}' is not configured.");

            builder.AddServiceDefaults(SERVICE_NAME);
            builder.Services.Configure<TokenSettings>(builder.Configuration.GetSection(TokenSettings.SECTION_NAME));
            builder.Services.AddDbContext<IdentityDbContext>(options => options.UseNpgsql(connectionString));
            builder.Services.AddHealthChecks().AddDbContextCheck<IdentityDbContext>();
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
            builder.Services.AddSingleton<SigningKeyProvider>();
            builder.Services.AddSingleton<TokenIssuer>();
            builder.Services.AddScoped<UserService>();
            builder.Services.AddScoped<SessionService>();

            WebApplication app = builder.Build();
            app.UseServiceDefaults();

            // A wrong key must stop the start, not the first login
            app.Services.GetRequiredService<SigningKeyProvider>();
            await app.ApplyMigrationsIfEnabledAsync<IdentityDbContext>();
            await CreateAdminAsync(app);

            await app.RunAsync();
        }

        private static async Task CreateAdminAsync(WebApplication app)
        {
            AdminOptions? admin = app.Configuration.GetSection(AdminOptions.SECTION_NAME).Get<AdminOptions>();
            if (string.IsNullOrWhiteSpace(admin?.Email))
            {
                return;
            }

            await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
            IdentityDbContext dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            string email = User.NormalizeEmail(admin.Email);
            if (!await dbContext.Users.AnyAsync(user => user.Email == email))
            {
                UserService userService = scope.ServiceProvider.GetRequiredService<UserService>();
                await userService.TryCreateAsync(email, admin.Password, Roles.ADMIN, CancellationToken.None);
            }
        }
    }
}
