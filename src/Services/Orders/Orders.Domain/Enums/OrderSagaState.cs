namespace Orders.Domain.Enums
{
    public enum OrderSagaState
    {
        ReservingStock = 0,
        ProcessingPayment = 1,
        Completed = 2,
        Compensating = 3,
        Cancelled = 4
    }
}
