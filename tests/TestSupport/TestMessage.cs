using System;
using System.Text;

using Messaging;
using Messaging.Inbox;

namespace TestSupport
{
    public static class TestMessage
    {
        public static IncomingMessage Create<TMessage>(TMessage message)
            where TMessage : class
        {
            return new IncomingMessage(
                Guid.NewGuid(),
                MessageSerializer.GetName(typeof(TMessage)),
                Encoding.UTF8.GetBytes(MessageSerializer.Serialize(message)));
        }
    }
}
