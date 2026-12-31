using System.Threading;
using System.Threading.Tasks;

using Identity.Api.Contracts;
using Identity.Api.Domain;
using Identity.Api.Services;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using ServiceDefaults.Security;

namespace Identity.Api.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly UserService _userService;
        private readonly SessionService _sessionService;

        public AuthController(UserService userService, SessionService sessionService)
        {
            _userService = userService;
            _sessionService = sessionService;
        }

        [HttpPost("register")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
        {
            if (!await _userService.TryCreateAsync(request.Email, request.Password, Roles.CUSTOMER, cancellationToken))
            {
                return Problem(statusCode: StatusCodes.Status409Conflict, detail: "The email is already registered.");
            }

            return NoContent();
        }

        [HttpPost("login")]
        [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<TokenResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
        {
            User? user = await _userService.FindByCredentialsAsync(request.Email, request.Password, cancellationToken);
            if (user is null)
            {
                return Problem(statusCode: StatusCodes.Status401Unauthorized, detail: "Wrong email or password.");
            }

            return await _sessionService.StartAsync(user, cancellationToken);
        }

        [HttpPost("refresh")]
        [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<TokenResponse>> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken)
        {
            TokenResponse? response = await _sessionService.RefreshAsync(request.RefreshToken, cancellationToken);
            if (response is null)
            {
                return Problem(statusCode: StatusCodes.Status401Unauthorized, detail: "The refresh token is not valid.");
            }

            return response;
        }

        [HttpPost("logout")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> LogoutAsync(RefreshRequest request, CancellationToken cancellationToken)
        {
            await _sessionService.EndAsync(request.RefreshToken, cancellationToken);

            return NoContent();
        }
    }
}
