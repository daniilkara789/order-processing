using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using Orders.Application.Contracts;

namespace Orders.Application.Abstractions
{
    /// <summary>
    /// Catalog for showing to customers. It can be slightly outdated, so orders take the prices from the repository
    /// </summary>
    public interface IProductCatalog
    {
        public Task<List<ProductResponse>> GetActiveAsync(CancellationToken cancellationToken);
    }
}
