using System;

using Messaging.Abstractions;

namespace Messaging.Contracts.Inventory
{
    /// <summary>
    /// Command: return the reserved stock. Valid even if the reservation has not been made yet
    /// </summary>
    [MessageName("inventory.release-stock")]
    public class ReleaseStock
    {
        public required Guid OrderId { get; init; }
    }
}
