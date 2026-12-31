using System;
using System.Net;
using System.Threading.Tasks;

using Messaging.Contracts.Payments;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Payments.Api.Domain;
using Payments.Api.Persistence;

using ServiceDefaults.Security;

using TestSupport;

using Xunit;

namespace OrderFlow.IntegrationTests
{
    public class PaymentsTests : IClassFixture<PaymentsFixture>
    {
        private const string SUCCEEDED = "payments.payment-succeeded";
        private const string FAILED = "payments.payment-failed";
        private const string CANCELLED = "payments.payment-cancelled";

        private readonly PaymentsFixture _fixture;

        public PaymentsTests(PaymentsFixture fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task Pay_Twice_ChargesOnce()
        {
            Guid orderId = Guid.NewGuid();

            await _fixture.ProcessAsync(CreateProcessPayment(orderId, 100m));
            await _fixture.ProcessAsync(CreateProcessPayment(orderId, 100m));

            Assert.Equal(PaymentStatus.Succeeded, (await GetPaymentAsync(orderId)).Status);
            Assert.Equal(new[] { SUCCEEDED }, await _fixture.GetSentMessagesAsync(orderId));
        }

        [Theory]
        [InlineData("1000", PaymentStatus.Succeeded, SUCCEEDED)]
        [InlineData("1000.01", PaymentStatus.Declined, FAILED)]
        public async Task Pay_DeclinesOnlyAboveLimit(string amount, PaymentStatus status, string answer)
        {
            Guid orderId = Guid.NewGuid();

            await _fixture.ProcessAsync(CreateProcessPayment(
                orderId, decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));

            Assert.Equal(status, (await GetPaymentAsync(orderId)).Status);
            Assert.Equal(new[] { answer }, await _fixture.GetSentMessagesAsync(orderId));
        }

        [Fact]
        public async Task Cancel_AfterPayment_Refunds()
        {
            Guid orderId = Guid.NewGuid();

            await _fixture.ProcessAsync(CreateProcessPayment(orderId, 100m));
            await _fixture.ProcessAsync(new CancelPayment { OrderId = orderId });

            Assert.Equal(PaymentStatus.Refunded, (await GetPaymentAsync(orderId)).Status);
            Assert.Equal(new[] { SUCCEEDED, CANCELLED }, await _fixture.GetSentMessagesAsync(orderId));
        }

        [Fact]
        public async Task Cancel_BeforePayment_ForbidsPayment()
        {
            Guid orderId = Guid.NewGuid();

            await _fixture.ProcessAsync(new CancelPayment { OrderId = orderId });
            await _fixture.ProcessAsync(CreateProcessPayment(orderId, 100m));

            Assert.Equal(PaymentStatus.Cancelled, (await GetPaymentAsync(orderId)).Status);
            Assert.Equal(new[] { CANCELLED }, await _fixture.GetSentMessagesAsync(orderId));
        }

        [Fact]
        public async Task PayAndCancel_InParallel_NeverLeavesCharge()
        {
            for (int i = 0; i < 20; i++)
            {
                Guid orderId = Guid.NewGuid();

                await Task.WhenAll(
                    _fixture.ProcessAsync(CreateProcessPayment(orderId, 100m)),
                    _fixture.ProcessAsync(new CancelPayment { OrderId = orderId }));

                PaymentStatus status = (await GetPaymentAsync(orderId)).Status;
                Assert.True(status == PaymentStatus.Refunded || status == PaymentStatus.Cancelled, $"Payment is {status}.");
            }
        }

        [Fact]
        public async Task Payment_IsVisibleToOwnerAndAdmin()
        {
            ProcessPayment message = CreateProcessPayment(Guid.NewGuid(), 100m);
            await _fixture.ProcessAsync(message);
            string url = $"/api/payments/{message.OrderId}";

            Assert.Equal(HttpStatusCode.Unauthorized, await _fixture.GetStatusAsync(url, null));
            Assert.Equal(HttpStatusCode.OK, await _fixture.GetStatusAsync(url, TestTokens.Create(message.CustomerId, Roles.CUSTOMER)));
            Assert.Equal(HttpStatusCode.NotFound, await _fixture.GetStatusAsync(url, TestTokens.Create(Guid.NewGuid(), Roles.CUSTOMER)));
            Assert.Equal(HttpStatusCode.OK, await _fixture.GetStatusAsync(url, TestTokens.Create(Guid.NewGuid(), Roles.ADMIN)));
        }

        private static ProcessPayment CreateProcessPayment(Guid orderId, decimal amount)
        {
            return new ProcessPayment { OrderId = orderId, CustomerId = Guid.NewGuid(), Amount = amount };
        }

        private async Task<Payment> GetPaymentAsync(Guid orderId)
        {
            await using AsyncServiceScope scope = _fixture.Services.CreateAsyncScope();
            PaymentsDbContext dbContext = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();

            return await dbContext.Payments.SingleAsync(
                payment => payment.OrderId == orderId, TestContext.Current.CancellationToken);
        }
    }
}
