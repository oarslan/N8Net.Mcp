using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using N8Net.Mcp.Extensions;
using N8Net.Mcp.Models;
using Xunit;

namespace N8Net.Tests.Extensions;

public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddN8nServices_ShouldRegisterN8nConfiguration()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();

        // Act
        services.AddN8nServices(configuration);
        var serviceProvider = services.BuildServiceProvider();

        // Assert
        var n8nConfig = serviceProvider.GetService<IOptions<N8nConfiguration>>();
        n8nConfig.Should().NotBeNull();
        n8nConfig!.Value.ServiceUrl.Should().Be("http://localhost:5678/api/v1/");
        n8nConfig.Value.ApiKey.Should().StartWith("n8n_api_");
        n8nConfig.Value.ApiKey.Length.Should().BeGreaterThanOrEqualTo(80);
    }

    [Fact]
    public void AddN8nServices_ShouldRegisterHttpClient()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();

        // Act
        services.AddN8nServices(configuration);
        var serviceProvider = services.BuildServiceProvider();

        // Assert
        var httpClientFactory = serviceProvider.GetService<IHttpClientFactory>();
        httpClientFactory.Should().NotBeNull();

        var httpClient = httpClientFactory!.CreateClient("N8nAPI");
        httpClient.Should().NotBeNull();
        httpClient.BaseAddress.Should().Be("http://localhost:5678/api/v1/");
        httpClient.DefaultRequestHeaders.Contains("X-N8N-API-KEY").Should().BeTrue();
    }

    [Fact]
    public void AddN8nServices_ShouldReturnServiceCollection()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();

        // Act
        var result = services.AddN8nServices(configuration);

        // Assert
        result.Should().BeSameAs(services);
    }

    [Fact]
    public void AddMcpServices_ShouldRegisterMcpServer()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddMcpServices();

        // Assert
        services.Should().NotBeEmpty();
    }

    [Fact]
    public void AddMcpServices_ShouldReturnServiceCollection()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.AddMcpServices();

        // Assert
        result.Should().BeSameAs(services);
    }

    [Fact]
    public void AddN8nServices_ShouldConfigureHttpClientWithApiKey()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();

        // Act
        services.AddN8nServices(configuration);
        var serviceProvider = services.BuildServiceProvider();

        // Assert
        var httpClientFactory = serviceProvider.GetService<IHttpClientFactory>();
        var httpClient = httpClientFactory!.CreateClient("N8nAPI");

        var apiKeyHeader = httpClient.DefaultRequestHeaders.GetValues("X-N8N-API-KEY").FirstOrDefault();
        apiKeyHeader.Should().StartWith("n8n_api_");
        apiKeyHeader!.Length.Should().BeGreaterThanOrEqualTo(80);
    }

    private IConfiguration CreateConfiguration()
    {
        // N8n API keys are typically 80+ characters
        var testApiKey = "n8n_api_1234567890123456789012345678901234567890123456789012345678901234567890123456";

        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["N8n:ServiceUrl"] = "http://localhost:5678/api/v1/",
                ["N8n:ApiKey"] = testApiKey
            })
            .Build();
    }
}
