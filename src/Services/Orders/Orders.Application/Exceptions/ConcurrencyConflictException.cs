using System;

namespace Orders.Application.Exceptions
{
    /// <summary>
    /// Thrown when the data was changed by another request after it had been read
    /// </summary>
    public class ConcurrencyConflictException : Exception
    {
        public ConcurrencyConflictException(Exception innerException)
            : base("The data was changed by another request. Reload it and try again.", innerException)
        {
        }
    }
}
