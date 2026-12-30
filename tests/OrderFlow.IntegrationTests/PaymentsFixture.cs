using Payments.Api.Persistence;

namespace OrderFlow.IntegrationTests
{
    public class PaymentsFixture : SingleServiceFixture<Payments.Api.Program, PaymentsDbContext>
    {
        public PaymentsFixture()
            : base("payments", "PaymentsDb")
        {
        }
    }
}
