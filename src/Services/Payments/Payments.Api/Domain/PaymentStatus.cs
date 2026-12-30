namespace Payments.Api.Domain
{
    public enum PaymentStatus
    {
        Succeeded = 0,
        Declined = 1,
        Refunded = 2,

        /// <summary>
        /// The order was cancelled before the payment
        /// </summary>
        Cancelled = 3
    }
}
