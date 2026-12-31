namespace Gateway.Api.RateLimiting
{
    /// <summary>
    /// Number of requests per minute from one address
    /// </summary>
    public class RateLimitOptions
    {
        public const string SECTION_NAME = "RateLimit";

        public int RequestsPerMinute { get; set; } = 300;

        /// <summary>
        /// Login and registration are limited more strictly to make guessing of passwords useless
        /// </summary>
        public int AuthRequestsPerMinute { get; set; } = 20;
    }
}
