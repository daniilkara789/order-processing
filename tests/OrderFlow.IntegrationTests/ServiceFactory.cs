using System;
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
        private readonly Action<IWebHostBuilder>? _configure;

        public ServiceFactory(IReadOnlyDictionary<string, string> settings, Action<IWebHostBuilder>? configure = null)
        {
            _settings = settings;
            _configure = configure;
        }

        /// <summary>
        /// Starts the service on a free port, so the other services can call it. Returns its address
        /// </summary>
        public string Listen()
        {
            UseKestrel(0);
            StartServer();

            return ClientOptions.BaseAddress.ToString();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            foreach (KeyValuePair<string, string> setting in _settings)
            {
                builder.UseSetting(setting.Key, setting.Value);
            }

            _configure?.Invoke(builder);
        }
    }
}
