using System;
using System.Threading;
using System.Threading.Tasks;

namespace Payments.Api.Gateway
{
    /// <summary>
    /// External payment provider. Both operations use the order id as an idempotency key, so they can be safely repeated
    /// </summary>
    public interface IPaymentGateway
    {
        public Task<ChargeResult> ChargeAsync(Guid orderId, decimal amount, CancellationToken cancellationToken);

        /// <summary>
        /// Returns the money. Does nothing if the order was not charged
        /// </summary>
        /// <param name="orderId">Order whose payment is returned</param>
        /// <param name="cancellationToken">Cancels the operation</param>
        public Task RefundAsync(Guid orderId, CancellationToken cancellationToken);
    }
}
