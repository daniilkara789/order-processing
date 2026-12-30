using System.Threading;
using System.Threading.Tasks;

namespace Messaging.Outbox
{
    public interface IMessagePublisher
    {
        /// <summary>
        /// Sends the message and waits for the confirmation. Throws if the broker is unavailable
        /// </summary>
        /// <param name="message">Message to send</param>
        /// <param name="cancellationToken">Cancels the operation</param>
        /// <returns>False if the broker is available but did not accept the message, for example no queue is bound to it</returns>
        public Task<bool> TryPublishAsync(OutboxMessage message, CancellationToken cancellationToken);
    }
}
