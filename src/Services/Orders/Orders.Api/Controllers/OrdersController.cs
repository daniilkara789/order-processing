using System;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Orders.Application.Contracts;
using Orders.Application.Services;

namespace Orders.Api.Controllers
{
    [ApiController]
    [Route("api/orders")]
    public class OrdersController : ControllerBase
    {
        private const string GET_BY_ID_ROUTE = "GetOrderById";

        private readonly IOrderService _orderService;

        public OrdersController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpPost]
        [ProducesResponseType<OrderResponse>(StatusCodes.Status201Created)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<OrderResponse>> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken)
        {
            OrderResponse order = await _orderService.CreateAsync(request, cancellationToken);

            return CreatedAtRoute(GET_BY_ID_ROUTE, new { id = order.Id }, order);
        }

        [HttpGet("{id:guid}", Name = GET_BY_ID_ROUTE)]
        [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<OrderResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return await _orderService.GetByIdAsync(id, cancellationToken);
        }

        [HttpGet]
        [ProducesResponseType<PagedResponse<OrderSummaryResponse>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResponse<OrderSummaryResponse>>> GetPageAsync(
            [FromQuery] OrderListRequest request,
            CancellationToken cancellationToken)
        {
            return await _orderService.GetPageAsync(request, cancellationToken);
        }

        [HttpPost("{id:guid}/confirm")]
        [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<OrderResponse>> ConfirmAsync(Guid id, CancellationToken cancellationToken)
        {
            return await _orderService.ConfirmAsync(id, cancellationToken);
        }

        [HttpPost("{id:guid}/ship")]
        [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<OrderResponse>> ShipAsync(Guid id, CancellationToken cancellationToken)
        {
            return await _orderService.ShipAsync(id, cancellationToken);
        }

        [HttpPost("{id:guid}/complete")]
        [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<OrderResponse>> CompleteAsync(Guid id, CancellationToken cancellationToken)
        {
            return await _orderService.CompleteAsync(id, cancellationToken);
        }

        [HttpPost("{id:guid}/cancel")]
        [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<OrderResponse>> CancelAsync(Guid id, CancellationToken cancellationToken)
        {
            return await _orderService.CancelAsync(id, cancellationToken);
        }
    }
}
