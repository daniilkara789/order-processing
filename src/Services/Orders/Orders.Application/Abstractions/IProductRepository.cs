using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using Orders.Domain.Entities;

namespace Orders.Application.Abstractions
{
    public interface IProductRepository
    {
        public Task<List<Product>> GetActiveAsync(CancellationToken cancellationToken);

        public Task<List<Product>> GetActiveByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
    }
}
