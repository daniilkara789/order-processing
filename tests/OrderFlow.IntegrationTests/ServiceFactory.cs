using System.Collections.Generic;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace OrderFlow.IntegrationTests
{
    /// <summary>
    /// Runs one service with the given settings
    /// </summary>
    public class ServiceFactory<TProgram> : WebApplicationFactory<TProgram>
        where TProgram : class
    {
        private readonly IReadOnlyDictionary<string, string> _settings;

        public ServiceFactory(IReadOnlyDictionary<string, string> settings)
        {
            _settings = settings;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            foreach (KeyValuePair<string, string> setting in _settings)
            {
                builder.UseSetting(setting.Key, setting.Value);
            }
        }
    }
}
