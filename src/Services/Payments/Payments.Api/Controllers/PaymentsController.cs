using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Payments.Api.Contracts;
using Payments.Api.Persistence;

using ServiceDefaults.Security;

namespace Payments.Api.Controllers
{
    [ApiController]
    [Route("api/payments")]
    public class PaymentsController : ControllerBase
    {
        private readonly PaymentsDbContext _dbContext;

        public PaymentsController(PaymentsDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpGet("{orderId:guid}")]
        [ProducesResponseType<PaymentResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<PaymentResponse>> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken)
        {
            bool isAdmin = User.IsInRole(Roles.ADMIN);
            Guid userId = User.GetUserId();
            PaymentResponse? payment = await _dbContext.Payments
                .AsNoTracking()
                .Where(item => item.OrderId == orderId && (isAdmin || item.CustomerId == userId))
                .Select(item => new PaymentResponse
                {
                    OrderId = item.OrderId,
                    Amount = item.Amount,
                    Status = item.Status,
                    DeclineReason = item.DeclineReason,
                    UpdatedAt = item.UpdatedAt
                })
                .FirstOrDefaultAsync(cancellationToken);
            if (payment is null)
            {
                return NotFound();
            }

            return payment;
        }
    }
}
