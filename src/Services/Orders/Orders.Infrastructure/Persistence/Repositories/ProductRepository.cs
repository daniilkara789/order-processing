using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using Orders.Application.Abstractions;
using Orders.Domain.Entities;

namespace Orders.Infrastructure.Persistence.Repositories
{
    public class ProductRepository : IProductRepository
    {
        private readonly OrdersDbContext _dbContext;

        public ProductRepository(OrdersDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public Task<List<Product>> GetActiveAsync(CancellationToken cancellationToken)
        {
            return _dbContext.Products
                .AsNoTracking()
                .Where(product => product.IsActive)
                .OrderBy(product => product.Name)
                .ToListAsync(cancellationToken);
        }

        public Task<List<Product>> GetActiveByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
        {
            return _dbContext.Products
                .AsNoTracking()
                .Where(product => product.IsActive && ids.Contains(product.Id))
                .ToListAsync(cancellationToken);
        }
    }
}
