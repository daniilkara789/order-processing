using System.Threading;
using System.Threading.Tasks;

namespace Messaging.Abstractions
{
    /// <summary>
    /// Handles one type of incoming message. The caller saves the changes and commits the transaction
    /// </summary>
    public interface IMessageHandler<in TMessage>
        where TMessage : class
    {
        public Task HandleAsync(TMessage message, CancellationToken cancellationToken);
    }
}
