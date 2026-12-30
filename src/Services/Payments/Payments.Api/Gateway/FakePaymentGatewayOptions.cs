namespace Payments.Api.Gateway
{
    public class FakePaymentGatewayOptions
    {
        public const string SECTION_NAME = "FakePaymentGateway";

        public decimal DeclineAboveAmount { get; set; } = 1000m;
    }
}
