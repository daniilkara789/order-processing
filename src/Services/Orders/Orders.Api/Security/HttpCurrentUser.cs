using System;
using System.Security.Claims;

using Microsoft.AspNetCore.Http;

using Orders.Application.Abstractions;

using ServiceDefaults.Security;

namespace Orders.Api.Security
{
    /// <summary>
    /// Takes the user from the validated access token
    /// </summary>
    public class HttpCurrentUser : ICurrentUser
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public Guid Id { get { return User.GetUserId(); } }
        public bool IsAdmin { get { return User.IsInRole(Roles.ADMIN); } }

        private ClaimsPrincipal User
        {
            get
            {
                return _httpContextAccessor.HttpContext?.User
                    ?? throw new InvalidOperationException("There is no current HTTP request.");
            }
        }

        public HttpCurrentUser(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }
    }
}
