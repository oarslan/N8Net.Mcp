using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using N8Net.Mcp.Models;
using Xunit;

namespace N8Net.Tests.Models;

public class N8nConfigurationTests
{
    [Fact]
    public void N8nConfiguration_ShouldBeValid_WithCorrectValues()
    {
        // Arrange
        var config = new N8nConfiguration
        {
            ServiceUrl = "http://localhost:5678/api/v1/",
            ApiKey = "n8n_api_1234567890123456789012345678901234567890123456789012345678901234567890123456789012345678"
        };

        // Act
        var validationResults = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(config, new ValidationContext(config), validationResults, true);

        // Assert
        isValid.Should().BeTrue();
        validationResults.Should().BeEmpty();
    }

    [Fact]
    public void N8nConfiguration_ShouldBeInvalid_WhenServiceUrlIsEmpty()
    {
        // Arrange
        var config = new N8nConfiguration
        {
            ServiceUrl = "",
            ApiKey = "valid-api-key"
        };

        // Act
        var validationResults = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(config, new ValidationContext(config), validationResults, true);

        // Assert
        isValid.Should().BeFalse();
        validationResults.Should().ContainSingle(vr => vr.ErrorMessage!.Contains("ServiceUrl is required"));
    }

    [Fact]
    public void N8nConfiguration_ShouldBeInvalid_WhenServiceUrlIsNotValidUrl()
    {
        // Arrange
        var config = new N8nConfiguration
        {
            ServiceUrl = "not-a-valid-url",
            ApiKey = "valid-api-key"
        };

        // Act
        var validationResults = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(config, new ValidationContext(config), validationResults, true);

        // Assert
        isValid.Should().BeFalse();
        validationResults.Should().ContainSingle(vr => vr.ErrorMessage!.Contains("must be a valid URL"));
    }

    [Fact]
    public void N8nConfiguration_ShouldBeInvalid_WhenApiKeyIsEmpty()
    {
        // Arrange
        var config = new N8nConfiguration
        {
            ServiceUrl = "http://localhost:5678/api/v1/",
            ApiKey = ""
        };

        // Act
        var validationResults = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(config, new ValidationContext(config), validationResults, true);

        // Assert
        isValid.Should().BeFalse();
        validationResults.Should().ContainSingle(vr => vr.ErrorMessage!.Contains("ApiKey is required"));
    }

    [Fact]
    public void N8nConfiguration_ShouldBeInvalid_WhenApiKeyIsTooShort()
    {
        // Arrange
        var config = new N8nConfiguration
        {
            ServiceUrl = "http://localhost:5678/api/v1/",
            ApiKey = "short"
        };

        // Act
        var validationResults = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(config, new ValidationContext(config), validationResults, true);

        // Assert
        isValid.Should().BeFalse();
        validationResults.Should().ContainSingle(vr => vr.ErrorMessage!.Contains("at least 80 characters"));
    }

    [Theory]
    [InlineData("http://localhost:5678/api/v1/")]
    [InlineData("https://n8n.example.com/api/v1/")]
    [InlineData("http://192.168.1.100:5678/api/v1/")]
    public void N8nConfiguration_ShouldAcceptValidUrls(string url)
    {
        // Arrange
        var config = new N8nConfiguration
        {
            ServiceUrl = url,
            ApiKey = "n8n_api_1234567890123456789012345678901234567890123456789012345678901234567890123456789012345678"
        };

        // Act
        var validationResults = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(config, new ValidationContext(config), validationResults, true);

        // Assert
        isValid.Should().BeTrue();
        validationResults.Should().BeEmpty();
    }

    [Fact]
    public void N8nConfiguration_ShouldInitializeWithEmptyStrings()
    {
        // Arrange & Act
        var config = new N8nConfiguration();

        // Assert
        config.ServiceUrl.Should().Be(string.Empty);
        config.ApiKey.Should().Be(string.Empty);
    }

    [Fact]
    public void N8nConfiguration_ShouldAllowPropertyAssignment()
    {
        // Arrange
        var config = new N8nConfiguration();

        // Act
        config.ServiceUrl = "http://localhost:5678/api/v1/";
        config.ApiKey = "test-api-key";

        // Assert
        config.ServiceUrl.Should().Be("http://localhost:5678/api/v1/");
        config.ApiKey.Should().Be("test-api-key");
    }
}
