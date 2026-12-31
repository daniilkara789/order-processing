using System;

namespace Orders.Application.Abstractions
{
    /// <summary>
    /// User who sent the current request
    /// </summary>
    public interface ICurrentUser
    {
        public Guid Id { get; }
        public bool IsAdmin { get; }
    }
}
