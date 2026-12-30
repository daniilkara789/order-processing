using System;
using System.Threading;
using System.Threading.Tasks;

using Messaging;

using Microsoft.EntityFrameworkCore;

using Payments.Api.Domain;

namespace Payments.Api.Persistence
{
    public class PaymentsDbContext : DbContext
    {
        public DbSet<Payment> Payments { get { return Set<Payment>(); } }

        public PaymentsDbContext(DbContextOptions<PaymentsDbContext> options)
            : base(options)
        {
        }

        /// <summary>
        /// Loads the payment and locks the order until the end of the transaction, even if there is no payment yet.
        /// Otherwise a cancellation could miss a charge that is being made at the same moment
        /// </summary>
        /// <param name="orderId">Order to lock</param>
        /// <param name="cancellationToken">Cancels the operation</param>
        public async Task<Payment?> LockPaymentAsync(Guid orderId, CancellationToken cancellationToken)
        {
            await Database.ExecuteSqlAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({orderId.ToString()}, 0))", cancellationToken);

            return await Payments.FirstOrDefaultAsync(payment => payment.OrderId == orderId, cancellationToken);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(PaymentsDbContext).Assembly);
            modelBuilder.AddMessaging();
        }
    }
}
