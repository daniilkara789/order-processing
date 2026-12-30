using System;
using System.Reflection;
using System.Text.Json;

using Messaging.Abstractions;

namespace Messaging
{
    public static class MessageSerializer
    {
        private static readonly JsonSerializerOptions _options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        public static string GetName(Type messageType)
        {
            MessageNameAttribute? attribute = messageType.GetCustomAttribute<MessageNameAttribute>();

            return attribute?.Name
                ?? throw new InvalidOperationException($"{messageType.Name} has no {nameof(MessageNameAttribute)}.");
        }

        public static string Serialize<TMessage>(TMessage message)
            where TMessage : class
        {
            return JsonSerializer.Serialize(message, _options);
        }

        public static object Deserialize(ReadOnlySpan<byte> body, Type messageType)
        {
            try
            {
                return JsonSerializer.Deserialize(body, messageType, _options)
                    ?? throw new UnreadableMessageException("Message body is null.");
            }
            catch (JsonException exception)
            {
                throw new UnreadableMessageException($"Message body is not a valid {messageType.Name}.", exception);
            }
        }
    }
}
