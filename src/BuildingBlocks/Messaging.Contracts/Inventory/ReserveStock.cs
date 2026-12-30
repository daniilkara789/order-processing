using System;
using System.Collections.Generic;

using Messaging.Abstractions;

namespace Messaging.Contracts.Inventory
{
    /// <summary>
    /// Command: reserve all lines of the order or nothing
    /// </summary>
    [MessageName("inventory.reserve-stock")]
    public class ReserveStock
    {
        public required Guid OrderId { get; init; }
        public required List<StockLine> Lines { get; init; }
    }
}
