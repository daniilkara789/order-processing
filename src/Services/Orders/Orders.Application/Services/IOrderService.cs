using System;
using System.Threading;
using System.Threading.Tasks;

using Orders.Application.Contracts;

namespace Orders.Application.Services
{
    public interface IOrderService
    {
        public Task<OrderResponse> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken);

        public Task<OrderResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);

        public Task<PagedResponse<OrderSummaryResponse>> GetPageAsync(OrderListRequest request, CancellationToken cancellationToken);

        public Task<OrderResponse> ConfirmAsync(Guid id, CancellationToken cancellationToken);

        public Task<OrderResponse> ShipAsync(Guid id, CancellationToken cancellationToken);

        public Task<OrderResponse> CompleteAsync(Guid id, CancellationToken cancellationToken);

        public Task<OrderResponse> CancelAsync(Guid id, CancellationToken cancellationToken);
    }
}
