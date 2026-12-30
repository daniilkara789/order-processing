using System;

namespace Messaging.Inbox
{
    /// <summary>
    /// Mark that the message has already been handled
    /// </summary>
    public class InboxMessage
    {
        public Guid MessageId { get; private set; }
        public string Name { get; private set; }
        public DateTimeOffset ProcessedAt { get; private set; }

        public InboxMessage(Guid messageId, string name, DateTimeOffset processedAt)
        {
            MessageId = messageId;
            Name = name;
            ProcessedAt = processedAt;
        }
    }
}
