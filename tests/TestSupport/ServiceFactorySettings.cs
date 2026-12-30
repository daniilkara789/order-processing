namespace TestSupport
{
    public static class ServiceFactorySettings
    {
        public const string RABBIT_MQ_KEY = "ConnectionStrings:RabbitMq";
        public const string APPLY_MIGRATIONS_KEY = "Database:ApplyMigrationsOnStartup";

        // Nothing listens here: the services must work and keep their messages while the broker is down
        public const string UNAVAILABLE_RABBIT_MQ = "amqp://localhost:1";
    }
}
