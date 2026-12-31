namespace TestSupport
{
    public static class ServiceFactorySettings
    {
        public const string RABBIT_MQ_KEY = "ConnectionStrings:RabbitMq";
        public const string REDIS_KEY = "ConnectionStrings:Redis";
        public const string APPLY_MIGRATIONS_KEY = "Database:ApplyMigrationsOnStartup";
        public const string AUTHORITY_KEY = "Authentication:Authority";

        // Nothing listens here: the services must work and keep their messages while the broker is down
        public const string UNAVAILABLE_RABBIT_MQ = "amqp://localhost:1";

        // The same for the cache
        public const string UNAVAILABLE_REDIS = "localhost:1";
    }
}
