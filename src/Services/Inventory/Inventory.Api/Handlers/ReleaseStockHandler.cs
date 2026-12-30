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
    public class ReleaseStockHandler : IMessageHandler<ReleaseStock>
    {
        private readonly InventoryDbContext _dbContext;
        private readonly IOutbox _outbox;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<ReleaseStockHandler> _logger;

        public ReleaseStockHandler(
            InventoryDbContext dbContext,
            IOutbox outbox,
            TimeProvider timeProvider,
            ILogger<ReleaseStockHandler> logger)
        {
            _dbContext = dbContext;
            _outbox = outbox;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task HandleAsync(ReleaseStock message, CancellationToken cancellationToken)
        {
            Reservation? reservation = await _dbContext.Reservations
                .FirstOrDefaultAsync(item => item.OrderId == message.OrderId, cancellationToken);

            if (reservation is null)
            {
                _dbContext.Reservations.Add(Reservation.CreateReleased(message.OrderId, _timeProvider.GetUtcNow()));
            }
            else if (reservation.Status == ReservationStatus.Reserved)
            {
                await ReturnStockAsync(reservation, cancellationToken);
            }

            _outbox.Add(new StockReleased { OrderId = message.OrderId });
            _logger.LogInformation("Stock for order {OrderId} is released", message.OrderId);
        }

        private async Task ReturnStockAsync(Reservation reservation, CancellationToken cancellationToken)
        {
            Dictionary<Guid, StockItem> stock = await _dbContext.LockStockAsync(
                reservation.Lines.Select(line => line.ProductId), cancellationToken);
            for (int i = 0; i < reservation.Lines.Count; i++)
            {
                stock[reservation.Lines[i].ProductId].Release(reservation.Lines[i].Quantity);
            }

            reservation.Release(_timeProvider.GetUtcNow());
        }
    }
}
