using System;

namespace Messaging
{
    /// <summary>
    /// Thrown when a message can never be handled, so there is no point in retrying
    /// </summary>
    public class UnreadableMessageException : Exception
    {
        public UnreadableMessageException(string message, Exception? innerException = null)
            : base(message, innerException)
        {
        }
    }
}
