using System;

namespace Orders.Domain.Exceptions
{
    /// <summary>
    /// Thrown when an operation violates a business rule
    /// </summary>
    public class DomainException : Exception
    {
        public DomainException(string message)
            : base(message)
        {
        }
    }
}
