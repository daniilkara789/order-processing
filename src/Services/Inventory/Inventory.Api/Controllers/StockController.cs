using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Inventory.Api.Contracts;
using Inventory.Api.Persistence;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using ServiceDefaults.Security;

namespace Inventory.Api.Controllers
{
    [ApiController]
    [Authorize(Roles = Roles.ADMIN)]
    [Route("api/stock")]
    public class StockController : ControllerBase
    {
        private readonly InventoryDbContext _dbContext;

        public StockController(InventoryDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpGet]
        public async Task<ActionResult<List<StockItemResponse>>> GetAllAsync(CancellationToken cancellationToken)
        {
            return await _dbContext.StockItems
                .AsNoTracking()
                .OrderBy(item => item.Sku)
                .Select(item => new StockItemResponse
                {
                    ProductId = item.ProductId,
                    Sku = item.Sku,
                    AvailableQuantity = item.AvailableQuantity
                })
                .ToListAsync(cancellationToken);
        }
    }
}
