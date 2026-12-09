using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace OrderService.Tests;

public class EndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public EndpointTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Health_ReturnsOk_WithHealthyStatus()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = JsonDocument.Parse(body);
        Assert.Equal("healthy", json.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Version_ReturnsOk_WithApplicationAndVersion()
    {
        const string expectedVersion = "test-version-123";
        var previous = Environment.GetEnvironmentVariable("APP_VERSION");
        Environment.SetEnvironmentVariable("APP_VERSION", expectedVersion);

        try
        {
            using var client = _factory.CreateClient();

            var response = await client.GetAsync("/version");
            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var json = JsonDocument.Parse(body);
            Assert.Equal("OrderService", json.RootElement.GetProperty("application").GetString());
            Assert.Equal(expectedVersion, json.RootElement.GetProperty("version").GetString());
        }
        finally
        {
            Environment.SetEnvironmentVariable("APP_VERSION", previous);
        }
    }
}
