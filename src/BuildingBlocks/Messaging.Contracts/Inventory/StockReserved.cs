using System;

using Messaging.Abstractions;

namespace Messaging.Contracts.Inventory
{
    /// <summary>
    /// Event: all lines of the order are reserved
    /// </summary>
    [MessageName("inventory.stock-reserved")]
    public class StockReserved
    {
        public required Guid OrderId { get; init; }
    }
}
