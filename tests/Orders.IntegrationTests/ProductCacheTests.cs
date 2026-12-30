using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Orders.Api;
using Orders.Application.Contracts;
using Orders.Infrastructure.Persistence;

using ServiceDefaults.Security;

using StackExchange.Redis;

using Xunit;

namespace Orders.IntegrationTests
{
    /// <summary>
    /// The instances have different databases and one Redis, so the price shows where the catalog came from
    /// </summary>
    public class ProductCacheTests : IClassFixture<CachedOrdersApiFactory>
    {
        private const string CACHE_KEY = "orders:products:active";
        private const decimal OLD_PRICE = 89.90m;
        private const decimal NEW_PRICE = 95.00m;

        private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);
        private static readonly Guid _keyboardId = new Guid("0197a000-0000-7000-8000-000000000001");

        private readonly CachedOrdersApiFactory _factory;

        public ProductCacheTests(CachedOrdersApiFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Catalog_IsSharedThroughRedisAndSurvivesItsFailure()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Assert.Equal(OLD_PRICE, await GetKeyboardPriceAsync(_factory));
            await WaitForCacheAsync();

            await using WebApplicationFactory<Program> second = _factory.WithWebHostBuilder(builder => { });
            await SetKeyboardPriceAsync(second);
            Assert.Equal(OLD_PRICE, await GetKeyboardPriceAsync(second));

            // The price in the catalog can be outdated, the price in the order cannot
            using HttpClient client = second.CreateClient();
            TestSupport.TestTokens.Authorize(client, TestSupport.TestTokens.Create(Guid.NewGuid(), Roles.CUSTOMER));
            HttpResponseMessage response = await client.PostAsJsonAsync(
                "/api/orders",
                new { items = new[] { new { productId = _keyboardId, quantity = 1 } } },
                cancellationToken);
            response.EnsureSuccessStatusCode();
            Assert.Contains("95.00", await response.Content.ReadAsStringAsync(cancellationToken), StringComparison.Ordinal);

            await _factory.Redis.StopAsync();
            await using WebApplicationFactory<Program> third = _factory.WithWebHostBuilder(builder => { });
            await SetKeyboardPriceAsync(third);
            Stopwatch stopwatch = Stopwatch.StartNew();
            Assert.Equal(NEW_PRICE, await GetKeyboardPriceAsync(third));
            Assert.True(stopwatch.Elapsed < _timeout, $"The answer without Redis took {stopwatch.Elapsed}.");
        }

        private static async Task SetKeyboardPriceAsync(WebApplicationFactory<Program> factory)
        {
            await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
            OrdersDbContext dbContext = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
            int count = await dbContext.Products
                .Where(product => product.Id == _keyboardId)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(product => product.Price, NEW_PRICE),
                    TestContext.Current.CancellationToken);

            Assert.Equal(1, count);
        }

        private static async Task<decimal> GetKeyboardPriceAsync(WebApplicationFactory<Program> factory)
        {
            using HttpClient client = factory.CreateClient();
            List<ProductResponse>? products = await client.GetFromJsonAsync<List<ProductResponse>>(
                "/api/products", TestContext.Current.CancellationToken);

            return products!.Single(product => product.Id == _keyboardId).Price;
        }

        /// <summary>
        /// The value is written to Redis after the answer is sent
        /// </summary>
        private async Task WaitForCacheAsync()
        {
            await using ConnectionMultiplexer connection = await ConnectionMultiplexer.ConnectAsync(_factory.Redis.ConnectionString);
            Stopwatch stopwatch = Stopwatch.StartNew();
            while (!await connection.GetDatabase().KeyExistsAsync(CACHE_KEY))
            {
                Assert.True(stopwatch.Elapsed < _timeout, "The catalog is not in Redis.");
                await Task.Delay(50, TestContext.Current.CancellationToken);
            }
        }
    }
}
