using System.Threading;
using System.Threading.Tasks;

using Orders.Application.Contracts;

namespace Orders.Application.Abstractions
{
    /// <summary>
    /// Read side: returns ready-made projections and does not load the aggregates
    /// </summary>
    public interface IOrderQueries
    {
        public Task<PagedResponse<OrderSummaryResponse>> GetPageAsync(OrderListRequest request, CancellationToken cancellationToken);
    }
}
