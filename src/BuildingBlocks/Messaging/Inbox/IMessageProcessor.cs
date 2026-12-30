using System.Threading;
using System.Threading.Tasks;

namespace Messaging.Inbox
{
    public interface IMessageProcessor
    {
        /// <summary>
        /// Handles the message. A repeated message with the same id is skipped
        /// </summary>
        /// <param name="message">Message received from the broker</param>
        /// <param name="cancellationToken">Cancels the operation</param>
        public Task ProcessAsync(IncomingMessage message, CancellationToken cancellationToken);
    }
}
