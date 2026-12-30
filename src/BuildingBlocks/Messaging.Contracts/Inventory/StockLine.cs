using System;

namespace Messaging.Contracts.Inventory
{
    public class StockLine
    {
        public required Guid ProductId { get; init; }
        public required Int32 Quantity { get; init; }
    }
}
