using System;
using System.IO;
using System.Security.Cryptography;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Identity.Api.Tokens
{
    /// <summary>
    /// Loads the private key that signs the access tokens
    /// </summary>
    public sealed class SigningKeyProvider : IDisposable
    {
        private const int KEY_SIZE_BITS = 2048;

        private readonly RSA _rsa;

        public RsaSecurityKey Key { get; }

        public SigningKeyProvider(
            IOptions<TokenSettings> settings,
            IHostEnvironment environment,
            ILogger<SigningKeyProvider> logger)
        {
            string path = settings.Value.SigningKeyPath;
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new InvalidOperationException(
                    $"'{TokenSettings.SECTION_NAME}:{nameof(TokenSettings.SigningKeyPath)}' is not configured.");
            }

            path = Path.GetFullPath(path, environment.ContentRootPath);
            if (!File.Exists(path))
            {
                // Silently replacing a lost production key would make all issued tokens invalid
                if (!environment.IsDevelopment())
                {
                    throw new InvalidOperationException($"Signing key '{path}' does not exist.");
                }

                CreateKey(path);
                logger.LogWarning("Development signing key is created in {Path}", path);
            }

            _rsa = RSA.Create();
            _rsa.ImportFromPem(File.ReadAllText(path));
            Key = new RsaSecurityKey(_rsa)
            {
                KeyId = Base64UrlEncoder.Encode(SHA256.HashData(_rsa.ExportSubjectPublicKeyInfo()))
            };
        }

        public void Dispose()
        {
            _rsa.Dispose();
        }

        private static void CreateKey(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using RSA rsa = RSA.Create(KEY_SIZE_BITS);
            FileStreamOptions options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows())
            {
                options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            }

            using StreamWriter writer = new StreamWriter(path, options);
            writer.Write(rsa.ExportPkcs8PrivateKeyPem());
        }
    }
}
