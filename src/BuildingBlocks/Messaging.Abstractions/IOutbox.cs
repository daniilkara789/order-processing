namespace Messaging.Abstractions
{
    /// <summary>
    /// Stores outgoing messages. They are saved in the same transaction as the business data and sent later
    /// </summary>
    public interface IOutbox
    {
        public void Add<TMessage>(TMessage message)
            where TMessage : class;
    }
}
