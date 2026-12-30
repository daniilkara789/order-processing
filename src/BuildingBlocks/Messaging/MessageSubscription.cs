using System;
using System.Threading;
using System.Threading.Tasks;

namespace Messaging
{
    public class MessageSubscription
    {
        public Type MessageType { get; }
        public Func<IServiceProvider, object, CancellationToken, Task> Handle { get; }

        public MessageSubscription(Type messageType, Func<IServiceProvider, object, CancellationToken, Task> handle)
        {
            MessageType = messageType;
            Handle = handle;
        }
    }
}
