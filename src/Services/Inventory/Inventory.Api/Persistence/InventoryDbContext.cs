using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Inventory.Api.Domain;

using Messaging;

using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Persistence
{
    public class InventoryDbContext : DbContext
    {
        public DbSet<StockItem> StockItems { get { return Set<StockItem>(); } }
        public DbSet<Reservation> Reservations { get { return Set<Reservation>(); } }

        public InventoryDbContext(DbContextOptions<InventoryDbContext> options)
            : base(options)
        {
        }

        /// <summary>
        /// Loads the stock and locks it until the end of the transaction. The rows are always locked in the same order,
        /// so two orders with the same products can not block each other forever
        /// </summary>
        /// <param name="productIds">Products to lock</param>
        /// <param name="cancellationToken">Cancels the operation</param>
        public Task<Dictionary<Guid, StockItem>> LockStockAsync(IEnumerable<Guid> productIds, CancellationToken cancellationToken)
        {
            Guid[] ids = productIds.ToArray();

            return StockItems
                .FromSql($"""SELECT * FROM stock_items WHERE "ProductId" = ANY({ids}) ORDER BY "ProductId" FOR UPDATE""")
                .ToDictionaryAsync(item => item.ProductId, cancellationToken);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(InventoryDbContext).Assembly);
            modelBuilder.AddMessaging();
        }
    }
}
