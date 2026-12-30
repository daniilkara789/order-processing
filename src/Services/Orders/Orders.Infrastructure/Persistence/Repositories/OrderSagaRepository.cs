using System;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using Orders.Application.Abstractions;
using Orders.Domain.Entities;

namespace Orders.Infrastructure.Persistence.Repositories
{
    public class OrderSagaRepository : IOrderSagaRepository
    {
        private readonly OrdersDbContext _dbContext;

        public OrderSagaRepository(OrdersDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public void Add(OrderSaga saga)
        {
            _dbContext.OrderSagas.Add(saga);
        }

        public Task<OrderSaga?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken)
        {
            return _dbContext.OrderSagas.FirstOrDefaultAsync(saga => saga.OrderId == orderId, cancellationToken);
        }
    }
}
