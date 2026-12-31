using System;

namespace Messaging.Outbox
{
    /// <summary>
    /// Message that waits for sending. The row is deleted after the broker has confirmed the message
    /// </summary>
    public class OutboxMessage
    {
        public const int TRACE_PARENT_LENGTH = 55;
        private const int MAX_RETRY_DELAY_SECONDS = 60;

        // Sequential, so messages are sent in the order in which they were added
        public long Id { get; private set; }
        public Guid MessageId { get; private set; }
        public string Name { get; private set; }
        public string Payload { get; private set; }

        // Trace of the request that added the message, in the W3C format
        public string? TraceParent { get; private set; }

        public DateTimeOffset CreatedAt { get; private set; }
        public int Attempts { get; private set; }
        public DateTimeOffset NextAttemptAt { get; private set; }

        public OutboxMessage(Guid messageId, string name, string payload, string? traceParent, DateTimeOffset createdAt)
        {
            MessageId = messageId;
            Name = name;
            Payload = payload;
            TraceParent = traceParent;
            CreatedAt = createdAt;
            NextAttemptAt = createdAt;
        }

        /// <summary>
        /// Postpones the message, so it does not block the others
        /// </summary>
        /// <param name="failedAt">Time of the failed attempt in UTC</param>
        public void Postpone(DateTimeOffset failedAt)
        {
            Attempts++;
            NextAttemptAt = failedAt.AddSeconds(Math.Min(Math.Pow(2, Attempts), MAX_RETRY_DELAY_SECONDS));
        }
    }
}
