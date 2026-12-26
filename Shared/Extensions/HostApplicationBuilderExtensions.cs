using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shared.Consts;
using Shared.Security;

namespace Shared.Extensions;

/// <summary>
/// This represents the extension entity for <see cref="IHostApplicationBuilder"/>.
/// </summary>
public static class HostApplicationBuilderExtensions
{
    /// <summary>
    /// Builds the application with the specified <paramref name="useStreamableHttp"/> option.
    /// </summary>
    /// <param name="builder"><see cref="IHostApplicationBuilder"/> instance.</param>
    /// <param name="useStreamableHttp">Value indicating whether to use streamable HTTP or not.</param>
    /// <param name="apiKey">Key that HTTP callers must present. Required for streamable HTTP, unused otherwise.</param>
    /// <returns>Returns the <see cref="IHost"/> instance.</returns>
    /// <exception cref="ArgumentException">Streamable HTTP is used without a valid <paramref name="apiKey"/>.</exception>
    public static IHost BuildApp(this IHostApplicationBuilder builder, bool useStreamableHttp, string? apiKey = null)
    {
        if (useStreamableHttp)
        {
            if (HttpAccess.GetApiKeyError(apiKey) is { } apiKeyError)
            {
                throw new ArgumentException(apiKeyError, nameof(apiKey));
            }

            // Without this setting (e.g. appsettings.json not found) ASP.NET Core would accept any Host.
            if (string.IsNullOrWhiteSpace(builder.Configuration["AllowedHosts"]))
            {
                builder.Configuration["AllowedHosts"] = HttpAccess.DefaultAllowedHosts;
            }

            builder.Services.AddMcpServer()
                            .WithHttpTransport(o => o.Stateless = true)
                            .WithPromptsFromAssembly(Assembly.GetEntryAssembly())
                            .WithResourcesFromAssembly(Assembly.GetEntryAssembly())
                            .WithToolsFromAssembly(Assembly.GetEntryAssembly());

            var webApp = (builder as WebApplicationBuilder)!.Build();

            // First in the pipeline, so it covers every endpoint, including those mapped by the caller.
            webApp.UseHttpAccess(apiKey!);

            // Disable HTTPS redirection in development environment to avoid issues with self-signed certificates
            if (!webApp.Environment.IsDevelopment())
            {
                webApp.UseHttpsRedirection();
            }

            webApp.MapGet(HttpAccess.HealthPath, () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));
            
            webApp.MapGet("/info", () => Results.Json(new 
            { 
                name = AppConsts.AppName,
                version = AppConsts.AppVersion,
                transport = "streamable-http",
                endpoints = new 
                {
                    mcp = "/mcp",
                    health = "/health"
                },
                description = AppConsts.AppDescription
            }));
            
            webApp.MapMcp("/mcp");

            return webApp;
        }

        builder.Services.AddMcpServer()
                        .WithStdioServerTransport()
                        .WithPromptsFromAssembly(Assembly.GetEntryAssembly())
                        .WithResourcesFromAssembly(Assembly.GetEntryAssembly())
                        .WithToolsFromAssembly(Assembly.GetEntryAssembly());

        var consoleApp = (builder as HostApplicationBuilder)!.Build();

        return consoleApp;
    }
}