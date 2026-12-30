using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

using Xunit;

namespace OrderFlow.IntegrationTests
{
    /// <summary>
    /// The gateway without the services behind it. Its work with them is checked by <see cref="OrderFlowTests"/>
    /// </summary>
    public class GatewayTests
    {
        private const string UNAVAILABLE_SERVICE = "http://localhost:1";

        [Fact]
        public async Task AuthRequests_AreLimitedMoreStrictly()
        {
            await using ServiceFactory<Gateway.Api.Program> gateway = CreateGateway(requestsPerMinute: 100, authRequestsPerMinute: 2);
            using HttpClient client = gateway.CreateClient();

            for (int i = 0; i < 2; i++)
            {
                Assert.Equal(HttpStatusCode.BadGateway, (await PostLoginAsync(client)).StatusCode);
            }

            await AssertRejectedAsync(await PostLoginAsync(client));
            Assert.Equal(HttpStatusCode.BadGateway, (await GetProductsAsync(client)).StatusCode);
        }

        [Fact]
        public async Task AllRequests_AreLimited()
        {
            await using ServiceFactory<Gateway.Api.Program> gateway = CreateGateway(requestsPerMinute: 1, authRequestsPerMinute: 1);
            using HttpClient client = gateway.CreateClient();

            Assert.Equal(HttpStatusCode.BadGateway, (await GetProductsAsync(client)).StatusCode);

            await AssertRejectedAsync(await GetProductsAsync(client));
        }

        [Theory]
        [InlineData("/.well-known/jwks.json")]
        [InlineData("/health/unknown")]
        [InlineData("/api/unknown")]
        public async Task UnknownPath_IsNotForwarded(string path)
        {
            await using ServiceFactory<Gateway.Api.Program> gateway = CreateGateway(requestsPerMinute: 100, authRequestsPerMinute: 100);
            using HttpClient client = gateway.CreateClient();

            HttpResponseMessage response = await client.GetAsync(path, TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        private static ServiceFactory<Gateway.Api.Program> CreateGateway(int requestsPerMinute, int authRequestsPerMinute)
        {
            return new ServiceFactory<Gateway.Api.Program>(new Dictionary<string, string>
            {
                ["ReverseProxy:Clusters:identity:Destinations:default:Address"] = UNAVAILABLE_SERVICE,
                ["ReverseProxy:Clusters:orders:Destinations:default:Address"] = UNAVAILABLE_SERVICE,
                ["RateLimit:RequestsPerMinute"] = $"{requestsPerMinute}",
                ["RateLimit:AuthRequestsPerMinute"] = $"{authRequestsPerMinute}"
            });
        }

        private static async Task<HttpResponseMessage> PostLoginAsync(HttpClient client)
        {
            using StringContent content = new StringContent("{}");

            return await client.PostAsync("/api/auth/login", content, TestContext.Current.CancellationToken);
        }

        private static Task<HttpResponseMessage> GetProductsAsync(HttpClient client)
        {
            return client.GetAsync("/api/products", TestContext.Current.CancellationToken);
        }

        private static async Task AssertRejectedAsync(HttpResponseMessage response)
        {
            Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            Assert.InRange(response.Headers.RetryAfter?.Delta ?? TimeSpan.Zero, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1));
            Assert.Contains(
                "Too many requests",
                await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken),
                StringComparison.Ordinal);
        }
    }
}
