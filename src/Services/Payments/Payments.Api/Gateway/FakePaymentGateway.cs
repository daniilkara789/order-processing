using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Payments.Api.Gateway
{
    /// <summary>
    /// Demo replacement of a payment provider. It moves no money and declines large amounts
    /// </summary>
    public class FakePaymentGateway : IPaymentGateway
    {
        private readonly FakePaymentGatewayOptions _options;
        private readonly ILogger<FakePaymentGateway> _logger;

        public FakePaymentGateway(IOptions<FakePaymentGatewayOptions> options, ILogger<FakePaymentGateway> logger)
        {
            _options = options.Value;
            _logger = logger;
        }

        public Task<ChargeResult> ChargeAsync(Guid orderId, decimal amount, CancellationToken cancellationToken)
        {
            if (amount > _options.DeclineAboveAmount)
            {
                string limit = _options.DeclineAboveAmount.ToString(CultureInfo.InvariantCulture);

                return Task.FromResult(ChargeResult.Decline($"Payment declined: the amount is above the limit of {limit}."));
            }

            _logger.LogInformation("Fake charge of {Amount} for order {OrderId}", amount, orderId);

            return Task.FromResult(ChargeResult.Approve());
        }

        public Task RefundAsync(Guid orderId, CancellationToken cancellationToken)
        {
            _logger.LogInformation("Fake refund for order {OrderId}", orderId);

            return Task.CompletedTask;
        }
    }
}
