using System;

namespace Messaging
{
    public class MessagingOptions
    {
        public const string SECTION_NAME = "Messaging";

        public TimeSpan OutboxPollInterval { get; set; } = TimeSpan.FromMilliseconds(500);
        public TimeSpan ReconnectDelay { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>
        /// Pause before a failed message is handled again. It is a queue argument: to change it, delete the retry queue first
        /// </summary>
        public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(10);

        /// <summary>
        /// After this number of failed attempts the message goes to the error queue
        /// </summary>
        public int MaxAttempts { get; set; } = 30;
    }
}
