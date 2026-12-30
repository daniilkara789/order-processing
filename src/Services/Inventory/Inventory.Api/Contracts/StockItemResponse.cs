using System;

namespace Inventory.Api.Contracts
{
    public class StockItemResponse
    {
        public required Guid ProductId { get; init; }
        public required string Sku { get; init; }
        public required int AvailableQuantity { get; init; }
    }
}
