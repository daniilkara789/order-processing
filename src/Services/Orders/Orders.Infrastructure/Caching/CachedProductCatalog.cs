using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;

using Orders.Application.Abstractions;
using Orders.Application.Contracts;
using Orders.Domain.Entities;

namespace Orders.Infrastructure.Caching
{
    /// <summary>
    /// Keeps the catalog in Redis, which is shared by all instances, and for a short time in memory.
    /// If Redis is unavailable, the catalog is read from the database
    /// </summary>
    public class CachedProductCatalog : IProductCatalog
    {
        private const string CACHE_KEY = "products:active";

        private static readonly HybridCacheEntryOptions _options = new HybridCacheEntryOptions
        {
            Expiration = TimeSpan.FromMinutes(5),
            LocalCacheExpiration = TimeSpan.FromSeconds(30)
        };

        private readonly HybridCache _cache;
        private readonly IServiceScopeFactory _scopeFactory;

        public CachedProductCatalog(HybridCache cache, IServiceScopeFactory scopeFactory)
        {
            _cache = cache;
            _scopeFactory = scopeFactory;
        }

        public async Task<List<ProductResponse>> GetActiveAsync(CancellationToken cancellationToken)
        {
            return await _cache.GetOrCreateAsync(CACHE_KEY, LoadAsync, _options, cancellationToken: cancellationToken);
        }

        private async ValueTask<List<ProductResponse>> LoadAsync(CancellationToken cancellationToken)
        {
            // Simultaneous requests share one load, so it must not depend on the scope of the request that started it
            await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
            IProductRepository repository = scope.ServiceProvider.GetRequiredService<IProductRepository>();
            List<Product> products = await repository.GetActiveAsync(cancellationToken);

            return products.Select(ProductResponse.FromEntity).ToList();
        }
    }
}
