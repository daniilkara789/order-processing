using System;
using System.Threading;
using System.Threading.Tasks;

using Orders.Domain.Entities;

namespace Orders.Application.Abstractions
{
    public interface IOrderRepository
    {
        public void Add(Order order);

        public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    }
}
