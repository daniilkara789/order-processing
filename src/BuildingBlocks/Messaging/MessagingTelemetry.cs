using System.Diagnostics;

namespace Messaging
{
    /// <summary>
    /// Carries the trace through the outbox and the broker, so one trace shows the way of an order through all services
    /// </summary>
    public static class MessagingTelemetry
    {
        public const string SOURCE_NAME = "OrderProcessing.Messaging";
        public const string TRACE_PARENT_HEADER = "traceparent";

        private const string SYSTEM_TAG = "messaging.system";
        private const string SYSTEM = "rabbitmq";
        private const string DESTINATION_TAG = "messaging.destination.name";
        private const string MESSAGE_ID_TAG = "messaging.message.id";

        private static readonly ActivitySource _source = new ActivitySource(SOURCE_NAME);

        /// <summary>
        /// Starts a part of the trace. Returns null if nobody collects the traces
        /// </summary>
        /// <param name="operation">What is done with the message</param>
        /// <param name="kind">Producer or consumer</param>
        /// <param name="messageName">Name of the message</param>
        /// <param name="messageId">Id of the message</param>
        /// <param name="traceParent">Parent in the W3C format or null</param>
        public static Activity? Start(
            string operation,
            ActivityKind kind,
            string messageName,
            string? messageId,
            string? traceParent)
        {
            ActivityContext.TryParse(traceParent, null, isRemote: true, out ActivityContext parent);
            Activity? activity = _source.StartActivity($"{operation} {messageName}", kind, parent);
            activity?.SetTag(SYSTEM_TAG, SYSTEM);
            activity?.SetTag(DESTINATION_TAG, messageName);
            activity?.SetTag(MESSAGE_ID_TAG, messageId);

            return activity;
        }
    }
}
