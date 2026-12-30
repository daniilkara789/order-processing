using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

using Identity.Api.Contracts;
using Identity.Api.Domain;
using Identity.Api.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;

using ServiceDefaults.Security;

using Xunit;

namespace OrderFlow.IntegrationTests
{
    public class IdentityTests : IClassFixture<IdentityFixture>
    {
        private const string PASSWORD = "correct-password";

        private readonly IdentityFixture _fixture;
        private readonly HttpClient _client;

        public IdentityTests(IdentityFixture fixture)
        {
            _fixture = fixture;
            _client = fixture.Factory.CreateClient();
        }

        [Fact]
        public async Task RegisterAndLogin_ReturnTokenOfCustomer()
        {
            string email = await RegisterAsync();

            TokenResponse tokens = await LoginAsync(email.ToUpperInvariant());

            JsonWebToken token = new JsonWebToken(tokens.AccessToken);
            Assert.True(Guid.TryParse(token.Subject, out Guid userId));
            Assert.NotEqual(Guid.Empty, userId);
            Assert.Equal(Roles.CUSTOMER, token.GetClaim(TokenClaims.ROLE).Value);
            Assert.Equal("RS256", token.Alg);
            Assert.Equal(TimeSpan.FromSeconds(tokens.ExpiresInSeconds), token.ValidTo - token.IssuedAt);
        }

        [Fact]
        public async Task Register_WithTakenEmail_ReturnsConflict()
        {
            string email = await RegisterAsync();

            Assert.Equal(HttpStatusCode.Conflict, await PostAsync("register", CreateCredentials(email.ToUpperInvariant(), PASSWORD)));
        }

        [Theory]
        [InlineData("not-an-email", PASSWORD)]
        [InlineData("short@example.com", "1234567")]
        [InlineData("", "")]
        public async Task Register_WithInvalidData_ReturnsBadRequest(string email, string password)
        {
            Assert.Equal(HttpStatusCode.BadRequest, await PostAsync("register", CreateCredentials(email, password)));
        }

        [Fact]
        public async Task Login_WithWrongCredentials_ReturnsUnauthorized()
        {
            string email = await RegisterAsync();

            Assert.Equal(HttpStatusCode.Unauthorized, await PostAsync("login", CreateCredentials(email, "wrong-password")));
            Assert.Equal(HttpStatusCode.Unauthorized, await PostAsync("login", CreateCredentials("nobody@example.com", PASSWORD)));
        }

        [Fact]
        public async Task Refresh_GivesNewTokenEveryTime()
        {
            TokenResponse first = await LoginAsync(await RegisterAsync());

            TokenResponse second = await RefreshAsync(first.RefreshToken);
            TokenResponse third = await RefreshAsync(second.RefreshToken);

            Assert.Equal(3, new[] { first.RefreshToken, second.RefreshToken, third.RefreshToken }.Distinct().Count());
            Assert.Equal(new JsonWebToken(first.AccessToken).Subject, new JsonWebToken(third.AccessToken).Subject);
        }

        [Fact]
        public async Task Refresh_WithUsedToken_RevokesOnlyThisSession()
        {
            string email = await RegisterAsync();
            TokenResponse stolen = await LoginAsync(email);
            TokenResponse otherSession = await LoginAsync(email);
            TokenResponse current = await RefreshAsync(stolen.RefreshToken);

            Assert.Equal(HttpStatusCode.Unauthorized, await PostRefreshAsync(stolen.RefreshToken));

            Assert.Equal(HttpStatusCode.Unauthorized, await PostRefreshAsync(current.RefreshToken));
            Assert.Equal(HttpStatusCode.OK, await PostRefreshAsync(otherSession.RefreshToken));
        }

        [Fact]
        public async Task Refresh_InParallel_SucceedsOnce()
        {
            TokenResponse tokens = await LoginAsync(await RegisterAsync());

            HttpStatusCode[] statuses = await Task.WhenAll(
                Enumerable.Range(0, 5).Select(index => PostRefreshAsync(tokens.RefreshToken)));

            Assert.Equal(1, statuses.Count(status => status == HttpStatusCode.OK));
            Assert.Equal(4, statuses.Count(status => status == HttpStatusCode.Unauthorized));
        }

        [Fact]
        public async Task Refresh_WithExpiredOrUnknownToken_ReturnsUnauthorized()
        {
            TokenResponse tokens = await LoginAsync(await RegisterAsync());
            Guid userId = Guid.Parse(new JsonWebToken(tokens.AccessToken).Subject);
            await using AsyncServiceScope scope = _fixture.Factory.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().RefreshTokens
                .Where(token => token.UserId == userId)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(token => token.ExpiresAt, DateTimeOffset.UtcNow.AddSeconds(-1)),
                    TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.Unauthorized, await PostRefreshAsync(tokens.RefreshToken));
            Assert.Equal(HttpStatusCode.Unauthorized, await PostRefreshAsync("unknown"));
        }

        [Fact]
        public async Task Logout_RevokesSession()
        {
            TokenResponse tokens = await LoginAsync(await RegisterAsync());

            Assert.Equal(
                HttpStatusCode.NoContent,
                await PostAsync("logout", new RefreshRequest { RefreshToken = tokens.RefreshToken }));

            Assert.Equal(HttpStatusCode.Unauthorized, await PostRefreshAsync(tokens.RefreshToken));
        }

        [Fact]
        public async Task Secrets_AreNotStoredOpenly()
        {
            string email = await RegisterAsync();
            TokenResponse tokens = await LoginAsync(email);

            await using AsyncServiceScope scope = _fixture.Factory.Services.CreateAsyncScope();
            IdentityDbContext dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            User user = await dbContext.Users.SingleAsync(item => item.Email == email, TestContext.Current.CancellationToken);
            RefreshToken token = await dbContext.RefreshTokens.SingleAsync(
                item => item.UserId == user.Id, TestContext.Current.CancellationToken);

            Assert.DoesNotContain(PASSWORD, user.PasswordHash, StringComparison.Ordinal);
            Assert.NotEqual(tokens.RefreshToken, token.TokenHash);
        }

        [Fact]
        public async Task PublishedKey_HasNoPrivatePart()
        {
            JsonElement keys = await _client.GetFromJsonAsync<JsonElement>(
                "/.well-known/jwks.json", TestContext.Current.CancellationToken);

            JsonElement key = Assert.Single(keys.GetProperty("keys").EnumerateArray());
            Assert.Equal(
                new[] { "alg", "e", "kid", "kty", "n", "use" },
                key.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
        }

        private static LoginRequest CreateCredentials(string email, string password)
        {
            return new LoginRequest { Email = email, Password = password };
        }

        private async Task<string> RegisterAsync()
        {
            string email = $"{Guid.NewGuid():N}@example.com";
            Assert.Equal(HttpStatusCode.NoContent, await PostAsync("register", CreateCredentials(email, PASSWORD)));

            return email;
        }

        private async Task<TokenResponse> LoginAsync(string email)
        {
            return await ReadAsync(await SendAsync("login", CreateCredentials(email, PASSWORD)));
        }

        private async Task<TokenResponse> RefreshAsync(string refreshToken)
        {
            return await ReadAsync(await SendAsync("refresh", new RefreshRequest { RefreshToken = refreshToken }));
        }

        private Task<HttpStatusCode> PostRefreshAsync(string refreshToken)
        {
            return PostAsync("refresh", new RefreshRequest { RefreshToken = refreshToken });
        }

        private async Task<HttpStatusCode> PostAsync<TRequest>(string action, TRequest request)
        {
            return (await SendAsync(action, request)).StatusCode;
        }

        private Task<HttpResponseMessage> SendAsync<TRequest>(string action, TRequest request)
        {
            return _client.PostAsJsonAsync($"/api/auth/{action}", request, TestContext.Current.CancellationToken);
        }

        private static async Task<TokenResponse> ReadAsync(HttpResponseMessage response)
        {
            response.EnsureSuccessStatusCode();
            TokenResponse? tokens = await response.Content.ReadFromJsonAsync<TokenResponse>(TestContext.Current.CancellationToken);

            return tokens ?? throw new InvalidOperationException("Response body is empty.");
        }
    }
}
