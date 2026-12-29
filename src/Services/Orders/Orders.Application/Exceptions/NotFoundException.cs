using System;

namespace Orders.Application.Exceptions
{
    public class NotFoundException : Exception
    {
        public NotFoundException(string entityName, Guid id)
            : base($"{entityName} '{id}' was not found.")
        {
        }
    }
}
