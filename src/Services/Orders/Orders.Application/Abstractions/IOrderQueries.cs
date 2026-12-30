using System;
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
        /// <summary>
        /// Returns one page of orders
        /// </summary>
        /// <param name="request">Filters and the page</param>
        /// <param name="customerId">Owner of the orders, null for all orders. Replaces the customer from the request</param>
        /// <param name="cancellationToken">Cancels the operation</param>
        public Task<PagedResponse<OrderSummaryResponse>> GetPageAsync(
            OrderListRequest request,
            Guid? customerId,
            CancellationToken cancellationToken);
    }
}
