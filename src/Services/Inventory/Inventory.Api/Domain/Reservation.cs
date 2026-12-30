using System;
using System.Collections.Generic;

namespace Inventory.Api.Domain
{
    /// <summary>
    /// Stock held for one order
    /// </summary>
    public class Reservation
    {
        private readonly List<ReservationLine> _lines = new List<ReservationLine>();

        public Guid OrderId { get; private set; }
        public ReservationStatus Status { get; private set; }
        public DateTimeOffset UpdatedAt { get; private set; }
        public IReadOnlyList<ReservationLine> Lines { get { return _lines; } }

        private Reservation(Guid orderId, ReservationStatus status, DateTimeOffset updatedAt)
        {
            OrderId = orderId;
            Status = status;
            UpdatedAt = updatedAt;
        }

        public static Reservation CreateReserved(Guid orderId, IEnumerable<ReservationLine> lines, DateTimeOffset createdAt)
        {
            Reservation reservation = new Reservation(orderId, ReservationStatus.Reserved, createdAt);
            reservation._lines.AddRange(lines);

            return reservation;
        }

        public static Reservation CreateRejected(Guid orderId, DateTimeOffset createdAt)
        {
            return new Reservation(orderId, ReservationStatus.Rejected, createdAt);
        }

        /// <summary>
        /// The order was cancelled before its reservation. This record forbids the reservation that will come later
        /// </summary>
        /// <param name="orderId">Cancelled order</param>
        /// <param name="createdAt">Creation time in UTC</param>
        public static Reservation CreateReleased(Guid orderId, DateTimeOffset createdAt)
        {
            return new Reservation(orderId, ReservationStatus.Released, createdAt);
        }

        public void Release(DateTimeOffset changedAt)
        {
            if (Status != ReservationStatus.Reserved)
            {
                throw new InvalidOperationException($"Reservation of order '{OrderId}' is {Status} and can not be released.");
            }

            Status = ReservationStatus.Released;
            UpdatedAt = changedAt;
        }
    }
}
