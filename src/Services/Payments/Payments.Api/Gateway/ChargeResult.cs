namespace Payments.Api.Gateway
{
    public class ChargeResult
    {
        public bool IsApproved { get { return DeclineReason is null; } }
        public string? DeclineReason { get; }

        private ChargeResult(string? declineReason)
        {
            DeclineReason = declineReason;
        }

        public static ChargeResult Approve()
        {
            return new ChargeResult(null);
        }

        public static ChargeResult Decline(string reason)
        {
            return new ChargeResult(reason);
        }
    }
}
