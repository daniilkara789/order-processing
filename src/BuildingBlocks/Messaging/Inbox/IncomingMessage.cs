using System;

namespace Messaging.Inbox
{
    public class IncomingMessage
    {
        public Guid Id { get; }
        public string Name { get; }
        public ReadOnlyMemory<byte> Body { get; }

        public IncomingMessage(Guid id, string name, ReadOnlyMemory<byte> body)
        {
            Id = id;
            Name = name;
            Body = body;
        }
    }
}
