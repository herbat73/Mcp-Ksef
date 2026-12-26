using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HostFiltering;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Shared.Consts;

namespace Shared.Security;

/// <summary>
/// Access control for the HTTP transport. The tools act with the operator's KSeF credentials, so every caller
/// must present the API key.
/// </summary>
public static class HttpAccess
{
    /// <summary>Shortest accepted API key.</summary>
    public const int MinApiKeyLength = 32;

    /// <summary>The only path served without the API key, so that container health checks work.</summary>
    public const string HealthPath = "/health";

    /// <summary>Host names accepted when the AllowedHosts setting is missing.</summary>
    public const string DefaultAllowedHosts = "localhost;127.0.0.1;[::1]";

    /// <summary>
    /// Returns a description of what is wrong with the API key, or null when it is usable.
    /// The description never contains the key.
    /// </summary>
    public static string? GetApiKeyError(string? apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return $"Tryb HTTP wymaga klucza dostępu w zmiennej środowiskowej {EnvironmentConsts.McpApiKey}. Wygeneruj go np. poleceniem: openssl rand -hex 32";
        }
        if (apiKey.Length < MinApiKeyLength)
        {
            return $"Klucz w zmiennej {EnvironmentConsts.McpApiKey} jest za krótki - wymagane są co najmniej {MinApiKeyLength} znaki.";
        }
        if (apiKey.Any(c => c is < '!' or > '~'))
        {
            // Such a key could not be sent in an HTTP header, so every request would fail.
            return $"Klucz w zmiennej {EnvironmentConsts.McpApiKey} może zawierać tylko drukowalne znaki ASCII bez spacji.";
        }
        return null;
    }

    /// <summary>
    /// Rejects requests from foreign web pages (403) and requests without <c>Authorization: Bearer</c> and the
    /// API key (401). Applies to every path except <see cref="HealthPath"/>, including endpoints mapped later.
    /// </summary>
    public static void UseHttpAccess(this WebApplication app, string apiKey)
    {
        var expectedHash = Hash(apiKey);
        var allowedHosts = app.Services.GetRequiredService<IOptionsMonitor<HostFilteringOptions>>();

        app.Use(async (context, next) =>
        {
            if (string.Equals(context.Request.Path.Value, HealthPath, StringComparison.OrdinalIgnoreCase))
            {
                await next(context);
                return;
            }

            if (!IsOriginAllowed(context.Request.Headers.Origin, allowedHosts.CurrentValue.AllowedHosts))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            if (!HasApiKey(context.Request.Headers.Authorization, expectedHash))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.Headers.WWWAuthenticate = "Bearer";
                return;
            }

            await next(context);
        });
    }

    private static bool HasApiKey(StringValues authorization, byte[] expectedHash)
    {
        const string scheme = "Bearer ";
        if (authorization.Count != 1 || authorization[0] is not { } value ||
            !value.StartsWith(scheme, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        // Hashes have equal length, so the comparison time does not depend on the key.
        return CryptographicOperations.FixedTimeEquals(Hash(value[scheme.Length..].Trim()), expectedHash);
    }

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));

    /// <summary>
    /// Checks the Origin header, which browsers add and web pages cannot forge. Clients that are not browsers
    /// send none, and desktop clients may send their own scheme (e.g. vscode-file://), which no web page can have.
    /// </summary>
    private static bool IsOriginAllowed(StringValues origin, IList<string> allowedHosts)
    {
        if (origin.Count == 0)
        {
            return true;
        }
        if (origin.Count != 1 || !Uri.TryCreate(origin[0], UriKind.Absolute, out var uri))
        {
            return false; // includes "null", sent by sandboxed pages and local files
        }
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            return true;
        }

        return allowedHosts.Contains("*") ||
               HostString.MatchesAny(uri.Host, allowedHosts.Select(host => new StringSegment(host)).ToList());
    }
}
