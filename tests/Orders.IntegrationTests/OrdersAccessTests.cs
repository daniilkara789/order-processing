using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

using ServiceDefaults.Security;

using TestSupport;

using Xunit;

namespace Orders.IntegrationTests
{
    /// <summary>
    /// Who can do what with the orders
    /// </summary>
    public class OrdersAccessTests : IClassFixture<OrdersApiFactory>
    {
        private const string ORDERS_URL = "/api/orders";

        private static readonly Guid _keyboardId = new Guid("0197a000-0000-7000-8000-000000000001");

        private readonly OrdersApiFactory _factory;

        public OrdersAccessTests(OrdersApiFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task WithoutToken_OnlyCatalogIsAvailable()
        {
            using HttpClient client = _factory.CreateClient();

            Assert.Equal(HttpStatusCode.OK, await GetStatusAsync(client, "/api/products"));
            await AssertUnauthorizedAsync(client);
        }

        [Fact]
        public async Task InvalidToken_IsRejected()
        {
            Guid userId = Guid.NewGuid();
            string[] tokens = new[]
            {
                "not-a-token",
                TestTokens.CreateExpired(userId, Roles.ADMIN),
                TestTokens.CreateWithWrongSignature(userId, Roles.ADMIN),
                TestTokens.CreateForOtherAudience(userId, Roles.ADMIN)
            };

            for (int i = 0; i < tokens.Length; i++)
            {
                using HttpClient client = _factory.CreateClient(tokens[i]);
                await AssertUnauthorizedAsync(client);
            }

            // The same token without defects is accepted, so the defects are the reason
            using HttpClient validClient = _factory.CreateClient(userId, Roles.ADMIN);
            Assert.Equal(HttpStatusCode.OK, await GetStatusAsync(validClient, ORDERS_URL));
        }

        [Fact]
        public async Task CreatedOrder_BelongsToUserFromToken()
        {
            Guid userId = Guid.NewGuid();
            using HttpClient client = _factory.CreateClient(userId, Roles.CUSTOMER);

            // The customer in the body is ignored
            HttpResponseMessage response = await client.PostAsJsonAsync(
                ORDERS_URL,
                new { customerId = Guid.NewGuid(), items = new[] { new { productId = _keyboardId, quantity = 1 } } },
                TestContext.Current.CancellationToken);

            JsonElement order = await ReadAsync(response);
            Assert.Equal(userId, order.GetProperty("customerId").GetGuid());
        }

        [Fact]
        public async Task SomeoneElsesOrder_LooksLikeMissing()
        {
            using HttpClient owner = _factory.CreateClient(Guid.NewGuid(), Roles.CUSTOMER);
            using HttpClient stranger = _factory.CreateClient(Guid.NewGuid(), Roles.CUSTOMER);
            Guid orderId = await CreateOrderAsync(owner);

            Assert.Equal(HttpStatusCode.OK, await GetStatusAsync(owner, $"{ORDERS_URL}/{orderId}"));
            Assert.Equal(HttpStatusCode.NotFound, await GetStatusAsync(stranger, $"{ORDERS_URL}/{orderId}"));
            Assert.Equal(HttpStatusCode.NotFound, await PostActionAsync(stranger, orderId, "cancel"));
            Assert.Equal(HttpStatusCode.OK, await PostActionAsync(owner, orderId, "cancel"));
        }

        [Fact]
        public async Task OrderList_ShowsCustomerOnlyOwnOrders()
        {
            Guid ownerId = Guid.NewGuid();
            using HttpClient owner = _factory.CreateClient(ownerId, Roles.CUSTOMER);
            using HttpClient stranger = _factory.CreateClient(Guid.NewGuid(), Roles.CUSTOMER);
            using HttpClient admin = _factory.CreateClient(Guid.NewGuid(), Roles.ADMIN);
            await CreateOrderAsync(owner);
            string filteredUrl = $"{ORDERS_URL}?customerId={ownerId}";

            Assert.Equal(1, await CountAsync(owner, ORDERS_URL));
            Assert.Equal(0, await CountAsync(stranger, ORDERS_URL));
            Assert.Equal(0, await CountAsync(stranger, filteredUrl));
            Assert.Equal(1, await CountAsync(admin, filteredUrl));
        }

        [Theory]
        [InlineData("ship")]
        [InlineData("complete")]
        public async Task ShipAndComplete_NeedAdmin(string action)
        {
            using HttpClient owner = _factory.CreateClient(Guid.NewGuid(), Roles.CUSTOMER);
            using HttpClient admin = _factory.CreateClient(Guid.NewGuid(), Roles.ADMIN);
            Guid orderId = await CreateOrderAsync(owner);

            Assert.Equal(HttpStatusCode.Forbidden, await PostActionAsync(owner, orderId, action));

            // The order is not confirmed yet, so the administrator passes the check of the role and gets a conflict
            Assert.Equal(HttpStatusCode.Conflict, await PostActionAsync(admin, orderId, action));
        }

        private static async Task AssertUnauthorizedAsync(HttpClient client)
        {
            HttpResponseMessage response = await client.GetAsync(ORDERS_URL, TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal("Bearer", response.Headers.WwwAuthenticate.ToString().Split(' ')[0]);
        }

        private static async Task<HttpStatusCode> GetStatusAsync(HttpClient client, string url)
        {
            return (await client.GetAsync(url, TestContext.Current.CancellationToken)).StatusCode;
        }

        private static async Task<HttpStatusCode> PostActionAsync(HttpClient client, Guid orderId, string action)
        {
            HttpResponseMessage response = await client.PostAsync(
                $"{ORDERS_URL}/{orderId}/{action}", null, TestContext.Current.CancellationToken);

            return response.StatusCode;
        }

        private static async Task<Guid> CreateOrderAsync(HttpClient client)
        {
            HttpResponseMessage response = await client.PostAsJsonAsync(
                ORDERS_URL,
                new { items = new[] { new { productId = _keyboardId, quantity = 1 } } },
                TestContext.Current.CancellationToken);

            return (await ReadAsync(response)).GetProperty("id").GetGuid();
        }

        private static async Task<int> CountAsync(HttpClient client, string url)
        {
            JsonElement page = await ReadAsync(await client.GetAsync(url, TestContext.Current.CancellationToken));

            return page.GetProperty("totalCount").GetInt32();
        }

        private static Task<JsonElement> ReadAsync(HttpResponseMessage response)
        {
            response.EnsureSuccessStatusCode();

            return response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        }
    }
}
