using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;

using Orders.Application.Abstractions;
using Orders.Application.Contracts;
using Orders.Domain.Entities;

namespace Orders.Api.Controllers
{
    [ApiController]
    [Route("api/products")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductRepository _productRepository;

        public ProductsController(IProductRepository productRepository)
        {
            _productRepository = productRepository;
        }

        [HttpGet]
        public async Task<ActionResult<List<ProductResponse>>> GetAllAsync(CancellationToken cancellationToken)
        {
            List<Product> products = await _productRepository.GetActiveAsync(cancellationToken);

            return products.Select(ProductResponse.FromEntity).ToList();
        }
    }
}
