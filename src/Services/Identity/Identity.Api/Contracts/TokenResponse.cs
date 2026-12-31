namespace Identity.Api.Contracts
{
    public class TokenResponse
    {
        public required string AccessToken { get; init; }
        public required int ExpiresInSeconds { get; init; }
        public required string RefreshToken { get; init; }
    }
}
