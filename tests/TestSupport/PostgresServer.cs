using System;
using System.Threading.Tasks;

using Npgsql;

using Testcontainers.PostgreSql;

namespace TestSupport
{
    /// <summary>
    /// PostgreSQL in a container, or an existing server if its connection string is in the environment variable
    /// </summary>
    public sealed class PostgresServer : IAsyncDisposable
    {
        private const string EXISTING_SERVER_VARIABLE = "TEST_POSTGRES";

        private readonly string? _existingConnectionString = Environment.GetEnvironmentVariable(EXISTING_SERVER_VARIABLE);
        private PostgreSqlContainer? _container;

        public async Task StartAsync()
        {
            if (string.IsNullOrEmpty(_existingConnectionString))
            {
                _container = new PostgreSqlBuilder("postgres:17-alpine").Build();
                await _container.StartAsync();
            }
        }

        /// <summary>
        /// Returns the connection string of a new database. The database itself is created by the migrations
        /// </summary>
        /// <param name="namePrefix">Beginning of the database name</param>
        public string CreateConnectionString(string namePrefix)
        {
            string serverConnectionString = _container?.GetConnectionString()
                ?? _existingConnectionString
                ?? throw new InvalidOperationException("The server is not started.");
            NpgsqlConnectionStringBuilder builder = new NpgsqlConnectionStringBuilder(serverConnectionString)
            {
                Database = $"{namePrefix}_{Guid.NewGuid():N}"
            };

            return builder.ConnectionString;
        }

        public async ValueTask DisposeAsync()
        {
            if (_container is not null)
            {
                await _container.DisposeAsync();
            }
        }
    }
}
