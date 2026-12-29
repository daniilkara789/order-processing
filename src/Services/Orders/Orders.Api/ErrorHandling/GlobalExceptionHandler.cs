using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using FluentValidation;

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Orders.Application.Exceptions;
using Orders.Domain.Exceptions;

namespace Orders.Api.ErrorHandling
{
    /// <summary>
    /// Converts known exceptions to ProblemDetails. Unknown exceptions become a 500 response without internal details
    /// </summary>
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly IProblemDetailsService _problemDetailsService;

        public GlobalExceptionHandler(IProblemDetailsService problemDetailsService)
        {
            _problemDetailsService = problemDetailsService;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            ProblemDetails? problemDetails = CreateProblemDetails(exception);
            if (problemDetails is null)
            {
                return false;
            }

            httpContext.Response.StatusCode = problemDetails.Status!.Value;

            return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problemDetails,
                Exception = exception
            });
        }

        private static ProblemDetails? CreateProblemDetails(Exception exception)
        {
            switch (exception)
            {
                case ValidationException validationException:
                    return new HttpValidationProblemDetails(validationException.Errors
                        .GroupBy(error => error.PropertyName)
                        .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray()))
                    {
                        Status = StatusCodes.Status400BadRequest
                    };
                case NotFoundException:
                    return CreateProblemDetails(StatusCodes.Status404NotFound, "Resource not found", exception.Message);
                case DomainException:
                    return CreateProblemDetails(StatusCodes.Status409Conflict, "Business rule violation", exception.Message);
                case ConcurrencyConflictException:
                    return CreateProblemDetails(StatusCodes.Status409Conflict, "Concurrency conflict", exception.Message);
                default:
                    return null;
            }
        }

        private static ProblemDetails CreateProblemDetails(int status, string title, string detail)
        {
            return new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail
            };
        }
    }
}
