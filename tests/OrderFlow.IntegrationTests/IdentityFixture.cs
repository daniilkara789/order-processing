using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

using TestSupport;

using Xunit;

namespace OrderFlow.IntegrationTests
{
    public class IdentityFixture : IAsyncLifetime
    {
        private readonly PostgresServer _database = new PostgresServer();
        private readonly DirectoryInfo _keyDirectory = Directory.CreateTempSubdirectory("identity-tests");
        private ServiceFactory<Identity.Api.Program>? _factory;

        public ServiceFactory<Identity.Api.Program> Factory
        {
            get { return _factory ?? throw new InvalidOperationException("The service is not started."); }
        }

        public async ValueTask InitializeAsync()
        {
            await _database.StartAsync();
            _factory = new ServiceFactory<Identity.Api.Program>(new Dictionary<string, string>
            {
                ["ConnectionStrings:IdentityDb"] = _database.CreateConnectionString("identity"),
                [ServiceFactorySettings.APPLY_MIGRATIONS_KEY] = "true",
                ["Tokens:SigningKeyPath"] = Path.Combine(_keyDirectory.FullName, "signing-key.pem")
            });
        }

        public async ValueTask DisposeAsync()
        {
            if (_factory is not null)
            {
                await _factory.DisposeAsync();
            }

            await _database.DisposeAsync();
            _keyDirectory.Delete(recursive: true);
            GC.SuppressFinalize(this);
        }
    }
}
