using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using Orders.Application.Abstractions;
using Orders.Application.Contracts;
using Orders.Domain.Entities;

namespace Orders.Infrastructure.Persistence.Queries
{
    public class OrderQueries : IOrderQueries
    {
        private readonly OrdersDbContext _dbContext;

        public OrderQueries(OrdersDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<PagedResponse<OrderSummaryResponse>> GetPageAsync(
            OrderListRequest request,
            Guid? customerId,
            CancellationToken cancellationToken)
        {
            IQueryable<Order> query = _dbContext.Orders.AsNoTracking();

            if (customerId is not null)
            {
                query = query.Where(order => order.CustomerId == customerId);
            }

            if (request.Status is not null)
            {
                query = query.Where(order => order.Status == request.Status);
            }

            int totalCount = await query.CountAsync(cancellationToken);

            // Id makes the sorting stable when several orders have the same creation time
            List<OrderSummaryResponse> items = await query
                .OrderByDescending(order => order.CreatedAt)
                .ThenByDescending(order => order.Id)
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(order => new OrderSummaryResponse
                {
                    Id = order.Id,
                    CustomerId = order.CustomerId,
                    Status = order.Status,
                    TotalAmount = order.TotalAmount,
                    CreatedAt = order.CreatedAt
                })
                .ToListAsync(cancellationToken);

            return new PagedResponse<OrderSummaryResponse>
            {
                Items = items,
                Page = request.Page,
                PageSize = request.PageSize,
                TotalCount = totalCount
            };
        }
    }
}
