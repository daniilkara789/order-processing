using System;

namespace Inventory.Api.Domain
{
    public class ReservationLine
    {
        public Guid ProductId { get; private set; }
        public int Quantity { get; private set; }

        public ReservationLine(Guid productId, int quantity)
        {
            ProductId = productId;
            Quantity = quantity;
        }
    }
}
