using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Orders.Application.Abstractions;
using Orders.Application.Contracts;

namespace Orders.Api.Controllers
{
    [ApiController]
    [AllowAnonymous]
    [Route("api/products")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductCatalog _catalog;

        public ProductsController(IProductCatalog catalog)
        {
            _catalog = catalog;
        }

        [HttpGet]
        public async Task<ActionResult<List<ProductResponse>>> GetAllAsync(CancellationToken cancellationToken)
        {
            return await _catalog.GetActiveAsync(cancellationToken);
        }
    }
}
