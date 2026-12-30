using System;
using System.Threading;
using System.Threading.Tasks;

using Messaging.Abstractions;
using Messaging.Contracts.Payments;

using Payments.Api.Domain;
using Payments.Api.Gateway;
using Payments.Api.Persistence;

namespace Payments.Api.Handlers
{
    public class CancelPaymentHandler : IMessageHandler<CancelPayment>
    {
        private readonly PaymentsDbContext _dbContext;
        private readonly IPaymentGateway _gateway;
        private readonly IOutbox _outbox;
        private readonly TimeProvider _timeProvider;

        public CancelPaymentHandler(
            PaymentsDbContext dbContext,
            IPaymentGateway gateway,
            IOutbox outbox,
            TimeProvider timeProvider)
        {
            _dbContext = dbContext;
            _gateway = gateway;
            _outbox = outbox;
            _timeProvider = timeProvider;
        }

        public async Task HandleAsync(CancelPayment message, CancellationToken cancellationToken)
        {
            Payment? payment = await _dbContext.LockPaymentAsync(message.OrderId, cancellationToken);
            if (payment is null)
            {
                // The provider could have charged the customer just before a crash, when the payment was not saved yet
                await _gateway.RefundAsync(message.OrderId, cancellationToken);
                _dbContext.Payments.Add(Payment.CreateCancelled(message.OrderId, _timeProvider.GetUtcNow()));
            }
            else if (payment.Status == PaymentStatus.Succeeded)
            {
                await _gateway.RefundAsync(message.OrderId, cancellationToken);
                payment.Refund(_timeProvider.GetUtcNow());
            }

            _outbox.Add(new PaymentCancelled { OrderId = message.OrderId });
        }
    }
}
