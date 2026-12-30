using System;

using Messaging.Abstractions;

namespace Messaging.Contracts.Inventory
{
    /// <summary>
    /// Event: the order does not hold any stock and never will
    /// </summary>
    [MessageName("inventory.stock-released")]
    public class StockReleased
    {
        public required Guid OrderId { get; init; }
    }
}
