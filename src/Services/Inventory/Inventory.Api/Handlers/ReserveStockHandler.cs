using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Inventory.Api.Domain;
using Inventory.Api.Persistence;

using Messaging.Abstractions;
using Messaging.Contracts.Inventory;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Inventory.Api.Handlers
{
    /// <summary>
    /// Reserves all lines of the order or nothing
    /// </summary>
    public class ReserveStockHandler : IMessageHandler<ReserveStock>
    {
        private readonly InventoryDbContext _dbContext;
        private readonly IOutbox _outbox;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<ReserveStockHandler> _logger;

        public ReserveStockHandler(
            InventoryDbContext dbContext,
            IOutbox outbox,
            TimeProvider timeProvider,
            ILogger<ReserveStockHandler> logger)
        {
            _dbContext = dbContext;
            _outbox = outbox;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task HandleAsync(ReserveStock message, CancellationToken cancellationToken)
        {
            if (await _dbContext.Reservations.AnyAsync(item => item.OrderId == message.OrderId, cancellationToken))
            {
                _logger.LogInformation("Order {OrderId} is already processed or cancelled, nothing is reserved", message.OrderId);

                return;
            }

            Dictionary<Guid, StockItem> stock = await _dbContext.LockStockAsync(
                message.Lines.Select(line => line.ProductId), cancellationToken);
            string? rejectionReason = FindRejectionReason(message.Lines, stock);
            if (rejectionReason is not null)
            {
                _dbContext.Reservations.Add(Reservation.CreateRejected(message.OrderId, _timeProvider.GetUtcNow()));
                _outbox.Add(new StockReservationFailed { OrderId = message.OrderId, Reason = rejectionReason });
                _logger.LogInformation("Order {OrderId} is not reserved: {Reason}", message.OrderId, rejectionReason);

                return;
            }

            for (int i = 0; i < message.Lines.Count; i++)
            {
                stock[message.Lines[i].ProductId].Reserve(message.Lines[i].Quantity);
            }

            _dbContext.Reservations.Add(Reservation.CreateReserved(
                message.OrderId,
                message.Lines.Select(line => new ReservationLine(line.ProductId, line.Quantity)),
                _timeProvider.GetUtcNow()));
            _outbox.Add(new StockReserved { OrderId = message.OrderId });
            _logger.LogInformation("Stock for order {OrderId} is reserved", message.OrderId);
        }

        private static string? FindRejectionReason(List<StockLine> lines, Dictionary<Guid, StockItem> stock)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                if (!stock.TryGetValue(lines[i].ProductId, out StockItem? item))
                {
                    return $"Product '{lines[i].ProductId}' is not in stock.";
                }

                if (!item.CanReserve(lines[i].Quantity))
                {
                    return $"Not enough stock of {item.Sku}: requested {lines[i].Quantity}, available {item.AvailableQuantity}.";
                }
            }

            return null;
        }
    }
}
