using System;
using System.Threading;
using System.Threading.Tasks;

using Messaging.Abstractions;
using Messaging.Contracts.Payments;

using Microsoft.Extensions.Logging;

using Payments.Api.Domain;
using Payments.Api.Gateway;
using Payments.Api.Persistence;

namespace Payments.Api.Handlers
{
    public class ProcessPaymentHandler : IMessageHandler<ProcessPayment>
    {
        private readonly PaymentsDbContext _dbContext;
        private readonly IPaymentGateway _gateway;
        private readonly IOutbox _outbox;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<ProcessPaymentHandler> _logger;

        public ProcessPaymentHandler(
            PaymentsDbContext dbContext,
            IPaymentGateway gateway,
            IOutbox outbox,
            TimeProvider timeProvider,
            ILogger<ProcessPaymentHandler> logger)
        {
            _dbContext = dbContext;
            _gateway = gateway;
            _outbox = outbox;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task HandleAsync(ProcessPayment message, CancellationToken cancellationToken)
        {
            Payment? payment = await _dbContext.LockPaymentAsync(message.OrderId, cancellationToken);
            if (payment is not null)
            {
                _logger.LogInformation(
                    "Payment of order {OrderId} is already {Status}, the customer is not charged", message.OrderId, payment.Status);

                return;
            }

            ChargeResult result = await _gateway.ChargeAsync(message.OrderId, message.Amount, cancellationToken);
            DateTimeOffset createdAt = _timeProvider.GetUtcNow();
            if (result.IsApproved)
            {
                _dbContext.Payments.Add(Payment.CreateSucceeded(
                    message.OrderId, message.CustomerId, message.Amount, createdAt));
                _outbox.Add(new PaymentSucceeded { OrderId = message.OrderId });
            }
            else
            {
                _dbContext.Payments.Add(Payment.CreateDeclined(
                    message.OrderId, message.CustomerId, message.Amount, result.DeclineReason!, createdAt));
                _outbox.Add(new PaymentFailed { OrderId = message.OrderId, Reason = result.DeclineReason! });
            }
        }
    }
}
