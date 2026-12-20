using System.Security.Cryptography;
using System.Text;

namespace CleanArch.Api.Configuration;

/// <summary>
/// Makes sure JwtSettings:Key holds a usable signing key before authentication is configured.
/// The key is a secret: it never lives in appsettings.json. It comes from user secrets in
/// Development and from an environment variable (JwtSettings__Key) or a secret store elsewhere.
/// </summary>
public static class JwtSigningKey
{
    public const string ConfigurationKey = "JwtSettings:Key";

    /// <summary>HMAC-SHA256 needs a key of at least 256 bits.</summary>
    public const int MinimumLengthInBytes = 32;

    /// <summary>
    /// Validates the configured key. In Development only, a missing key is replaced by a random one
    /// for the lifetime of the process (tokens stop being valid on restart).
    /// </summary>
    /// <returns><c>true</c> when a temporary key was generated.</returns>
    public static bool Ensure(IConfiguration configuration, IHostEnvironment environment)
    {
        var key = configuration[ConfigurationKey];

        if (string.IsNullOrWhiteSpace(key))
        {
            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException(
                    $"{ConfigurationKey} is not configured. Provide it through the JwtSettings__Key environment variable or a secret store.");
            }

            configuration[ConfigurationKey] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
            return true;
        }

        if (Encoding.UTF8.GetByteCount(key) < MinimumLengthInBytes)
        {
            throw new InvalidOperationException(
                $"{ConfigurationKey} must be at least {MinimumLengthInBytes} bytes long.");
        }

        return false;
    }
}
