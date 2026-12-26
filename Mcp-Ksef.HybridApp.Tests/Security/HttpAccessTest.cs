using System.Net;
using System.Net.Http.Headers;
using System.Text;
using McpKsef.HybridApp.Helpers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Shared.Extensions;
using Shared.Security;

namespace McpKsef.HybridApp.Tests.Security;

/// <summary>Sends real HTTP requests to the app on a free loopback port.</summary>
public class HttpAccessTest
{
    private const string ApiKey = "0123456789abcdef0123456789abcdef";
    private const string Initialize =
        """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"test","version":"1"}}}""";

    private static async Task<HttpResponseMessage> Send(
        string path, string? authorization = null, string? origin = null, string? host = null, string? allowedHosts = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration["AllowedHosts"] = allowedHosts;
        await using var app = (WebApplication)builder.BuildApp(true, ApiKey);
        app.MapGet("/openapi.json", () => "document"); // Program maps OpenAPI after BuildApp
        app.Urls.Clear();
        app.Urls.Add("http://127.0.0.1:0");
        await app.StartAsync();

        using var client = new HttpClient();
        using var request = new HttpRequestMessage(path == "/mcp" ? HttpMethod.Post : HttpMethod.Get, app.Urls.Single() + path);
        if (path == "/mcp")
        {
            request.Content = new StringContent(Initialize, Encoding.UTF8, "application/json");
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        }
        if (authorization != null) request.Headers.TryAddWithoutValidation("Authorization", authorization);
        if (origin != null) request.Headers.TryAddWithoutValidation("Origin", origin);
        if (host != null) request.Headers.Host = host;

        return await client.SendAsync(request);
    }

    [Theory]
    [InlineData("/mcp")]
    [InlineData("/MCP/")]
    [InlineData("/info")]
    [InlineData("/openapi.json")]
    [InlineData("/health/other")]
    public async Task WithoutKey_Returns401(string path)
    {
        using var response = await Send(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Bearer", response.Headers.WwwAuthenticate.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("Bearer")]
    [InlineData("Bearer ")]
    [InlineData("Bearer wrong")]
    [InlineData("Bearer 0123456789abcdef0123456789abcdeF")]
    [InlineData("Bearer 0123456789abcdef0123456789abcdef0")]
    [InlineData("Basic 0123456789abcdef0123456789abcdef")]
    [InlineData(ApiKey)]
    public async Task WithWrongKey_Returns401(string authorization)
    {
        using var response = await Send("/mcp", authorization);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/mcp", "Bearer " + ApiKey)]
    [InlineData("/mcp", "bearer " + ApiKey)]
    [InlineData("/info", "Bearer " + ApiKey)]
    [InlineData("/openapi.json", "Bearer " + ApiKey)]
    [InlineData("/health", null)]
    public async Task AllowedRequest_Returns200(string path, string? authorization)
    {
        using var response = await Send(path, authorization);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("http://evil.example", HttpStatusCode.Forbidden)]
    [InlineData("https://localhost.evil.example", HttpStatusCode.Forbidden)]
    [InlineData("null", HttpStatusCode.Forbidden)]
    [InlineData("http://localhost:6274", HttpStatusCode.OK)]
    [InlineData("http://[::1]:6274", HttpStatusCode.OK)]
    [InlineData("vscode-file://vscode-app", HttpStatusCode.OK)]
    public async Task Origin_IsChecked(string origin, HttpStatusCode expected)
    {
        using var response = await Send("/mcp", "Bearer " + ApiKey, origin);

        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData("evil.example", null, HttpStatusCode.BadRequest)]
    [InlineData("localhost:8080", null, HttpStatusCode.OK)]
    [InlineData("mcp.example.com", "localhost;mcp.example.com", HttpStatusCode.OK)]
    [InlineData("anything.example", "*", HttpStatusCode.OK)]
    public async Task Host_IsChecked(string host, string? allowedHosts, HttpStatusCode expected)
    {
        using var response = await Send("/mcp", "Bearer " + ApiKey, host: host, allowedHosts: allowedHosts);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Origin_OfConfiguredHost_IsAllowed()
    {
        using var response = await Send("/mcp", "Bearer " + ApiKey, "https://mcp.example.com",
            allowedHosts: "127.0.0.1;mcp.example.com");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("                                        ")]
    [InlineData("0123456789abcdef0123456789abcde")]
    [InlineData("0123456789abcdef 0123456789abcdef")]
    [InlineData("0123456789abcdef0123456789abcdeż")]
    public void BuildApp_HttpWithUnusableKey_Throws(string? apiKey)
    {
        Assert.Throws<ArgumentException>(() => WebApplication.CreateBuilder().BuildApp(true, apiKey));
    }

    [Fact]
    public void GetApiKeyError_DoesNotRevealKey()
    {
        Assert.DoesNotContain("short-secret", HttpAccess.GetApiKeyError("short-secret"));
    }
}

[Collection(EnvironmentVariablesCollection.Name)]
public class CheckHttpAccessTest
{
    private const string ApiKey = "0123456789abcdef0123456789abcdef";

    [Theory]
    [InlineData(null, false, false, "MCP_API_KEY")]
    [InlineData("short", true, false, "MCP_API_KEY")]
    [InlineData(ApiKey, true, true, "UWAGA")]
    [InlineData(ApiKey, false, true, "")]
    public void ReportsToStderr(string? apiKey, bool production, bool expected, string message)
    {
        var original = Console.Error;
        using var error = new StringWriter();
        Console.SetError(error);
        try
        {
            Assert.Equal(expected, RunInfoHelper.CheckHttpAccess(apiKey, production));
        }
        finally
        {
            Console.SetError(original);
        }

        if (message == "") Assert.Empty(error.ToString());
        Assert.Contains(message, error.ToString());
        Assert.DoesNotContain(ApiKey, error.ToString());
    }
}
