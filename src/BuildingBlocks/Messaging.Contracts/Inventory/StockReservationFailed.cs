using System;

using Messaging.Abstractions;

namespace Messaging.Contracts.Inventory
{
    /// <summary>
    /// Event: nothing is reserved
    /// </summary>
    [MessageName("inventory.stock-reservation-failed")]
    public class StockReservationFailed
    {
        public required Guid OrderId { get; init; }
        public required string Reason { get; init; }
    }
}
