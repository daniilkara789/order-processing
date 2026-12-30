using System.Threading;
using System.Threading.Tasks;

using Messaging;

using Microsoft.EntityFrameworkCore;

using Orders.Application.Abstractions;
using Orders.Application.Exceptions;
using Orders.Domain.Entities;

namespace Orders.Infrastructure.Persistence
{
    public class OrdersDbContext : DbContext, IUnitOfWork
    {
        public DbSet<Order> Orders { get { return Set<Order>(); } }
        public DbSet<OrderSaga> OrderSagas { get { return Set<OrderSaga>(); } }
        public DbSet<Product> Products { get { return Set<Product>(); } }

        public OrdersDbContext(DbContextOptions<OrdersDbContext> options)
            : base(options)
        {
        }

        async Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
        {
            try
            {
                await SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException exception)
            {
                throw new ConcurrencyConflictException(exception);
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrdersDbContext).Assembly);
            modelBuilder.AddMessaging();
        }
    }
}
