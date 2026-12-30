using System;
using System.Threading;
using System.Threading.Tasks;

using Orders.Domain.Entities;

namespace Orders.Application.Abstractions
{
    public interface IOrderSagaRepository
    {
        public void Add(OrderSaga saga);

        public Task<OrderSaga?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken);
    }
}
