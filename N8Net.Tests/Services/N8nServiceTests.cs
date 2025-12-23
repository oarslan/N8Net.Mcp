using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using N8Net.Mcp.Models;
using N8Net.Mcp.Services;
using Xunit;

namespace N8Net.Tests.Services;

public class N8nServiceTests
{
    private readonly Mock<IOptions<N8nConfiguration>> _configMock;
    private readonly Mock<IWorkflowBuilder> _workflowBuilderMock;
    private readonly Mock<ILogger<N8nService>> _loggerMock;
    private readonly N8nConfiguration _testConfig;

    public N8nServiceTests()
    {
        _configMock = new Mock<IOptions<N8nConfiguration>>();
        _workflowBuilderMock = new Mock<IWorkflowBuilder>();
        _loggerMock = new Mock<ILogger<N8nService>>();

        // Try to read from environment variables first, fall back to test defaults
        var serviceUrl = Environment.GetEnvironmentVariable("N8n__ServiceUrl")
                         ?? "http://localhost:5678/api/v1/";
        var apiKey = Environment.GetEnvironmentVariable("N8n__ApiKey")
                     ?? "test-api-key-minimum-length";

        _testConfig = new N8nConfiguration
        {
            ServiceUrl = serviceUrl,
            ApiKey = apiKey
        };

        _configMock.Setup(x => x.Value).Returns(_testConfig);
    }

    [Fact]
    public void GetConfiguration_ShouldReturnConfiguration()
    {
        // Arrange
        var httpClientFactory = CreateMockHttpClientFactory(HttpStatusCode.OK, "{}");
        var sut = new N8nService(httpClientFactory, _configMock.Object, _workflowBuilderMock.Object, _loggerMock.Object);

        // Act
        var result = sut.GetConfiguration();

        // Assert
        result.Should().NotBeNull();
        result.Should().Contain(_testConfig.ServiceUrl);
        result.Should().Contain("apiKeyConfigured");
    }

    [Fact]
    public async Task GetActiveWorkflowsAsync_ShouldReturnWorkflows_WhenApiCallSucceeds()
    {
        // Arrange
        var expectedResponse = "{\"data\": [{\"id\": \"1\", \"name\": \"Test Workflow\"}]}";
        var httpClientFactory = CreateMockHttpClientFactory(HttpStatusCode.OK, expectedResponse);
        var sut = new N8nService(httpClientFactory, _configMock.Object, _workflowBuilderMock.Object, _loggerMock.Object);

        // Act
        var result = await sut.GetActiveWorkflowsAsync(10);

        // Assert
        var apiResponse = ParseApiResponse(result);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().Be(expectedResponse);
        apiResponse.Error.Should().BeNull();
    }

    [Fact]
    public async Task GetActiveWorkflowsAsync_ShouldUseDefaultLimit_WhenNoLimitProvided()
    {
        // Arrange
        var expectedResponse = "{\"data\": []}";
        var httpMessageHandlerMock = new Mock<HttpMessageHandler>();
        var httpClient = new HttpClient(httpMessageHandlerMock.Object)
        {
            BaseAddress = new Uri(_testConfig.ServiceUrl)
        };

        httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.RequestUri!.ToString().Contains("limit=10")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(expectedResponse)
            });

        var httpClientFactoryMock = new Mock<IHttpClientFactory>();
        httpClientFactoryMock.Setup(x => x.CreateClient("N8nAPI")).Returns(httpClient);
        var sut = new N8nService(httpClientFactoryMock.Object, _configMock.Object, _workflowBuilderMock.Object, _loggerMock.Object);

        // Act
        var result = await sut.GetActiveWorkflowsAsync();

        // Assert
        var apiResponse = ParseApiResponse(result);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().Be(expectedResponse);
    }

    [Fact]
    public async Task GetWorkflowByIdAsync_ShouldReturnWorkflow_WhenWorkflowExists()
    {
        // Arrange
        var workflowId = "test-workflow-id";
        var expectedResponse = "{\"id\": \"test-workflow-id\", \"name\": \"Test Workflow\"}";
        var httpClientFactory = CreateMockHttpClientFactory(HttpStatusCode.OK, expectedResponse);
        var sut = new N8nService(httpClientFactory, _configMock.Object, _workflowBuilderMock.Object, _loggerMock.Object);

        // Act
        var result = await sut.GetWorkflowByIdAsync(workflowId);

        // Assert
        var apiResponse = ParseApiResponse(result);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().Be(expectedResponse);
    }

    [Fact]
    public async Task CreateWorkflowAsync_ShouldCreateWorkflow_WithDefaultWebhookTrigger()
    {
        // Arrange
        var workflowName = "Test Workflow";
        var description = "Test Description";
        var expectedResponse = "{\"id\": \"new-workflow-id\", \"name\": \"Test Workflow\"}";

        var mockWorkflow = new N8nWorkflow { Name = workflowName };
        _workflowBuilderMock.Setup(x => x.BuildWorkflow(workflowName, description, "webhook", ""))
            .Returns(mockWorkflow);

        var httpClientFactory = CreateMockHttpClientFactory(HttpStatusCode.OK, expectedResponse);
        var sut = new N8nService(httpClientFactory, _configMock.Object, _workflowBuilderMock.Object, _loggerMock.Object);

        // Act
        var result = await sut.CreateWorkflowAsync(workflowName, description);

        // Assert
        var apiResponse = ParseApiResponse(result);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().Be(expectedResponse);
        _workflowBuilderMock.Verify(x => x.BuildWorkflow(workflowName, description, "webhook", ""), Times.Once);
    }

    [Fact]
    public async Task CreateWorkflowAsync_ShouldCreateWorkflow_WithManualTrigger()
    {
        // Arrange
        var workflowName = "Manual Test";
        var description = "Manual Trigger Test";
        var expectedResponse = "{\"id\": \"manual-workflow-id\"}";

        var mockWorkflow = new N8nWorkflow { Name = workflowName };
        _workflowBuilderMock.Setup(x => x.BuildWorkflow(workflowName, description, "manual", ""))
            .Returns(mockWorkflow);

        var httpClientFactory = CreateMockHttpClientFactory(HttpStatusCode.OK, expectedResponse);
        var sut = new N8nService(httpClientFactory, _configMock.Object, _workflowBuilderMock.Object, _loggerMock.Object);

        // Act
        var result = await sut.CreateWorkflowAsync(workflowName, description, "manual");

        // Assert
        var apiResponse = ParseApiResponse(result);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().Be(expectedResponse);
        _workflowBuilderMock.Verify(x => x.BuildWorkflow(workflowName, description, "manual", ""), Times.Once);
    }

    [Fact]
    public async Task CreateWorkflowAsync_ShouldCreateWorkflow_WithNodesSpecified()
    {
        // Arrange
        var workflowName = "Multi-Node Workflow";
        var description = "Workflow with multiple nodes";
        var nodes = "2 slack, 1 gmail";
        var expectedResponse = "{\"id\": \"multi-node-id\"}";

        var mockWorkflow = new N8nWorkflow { Name = workflowName };
        _workflowBuilderMock.Setup(x => x.BuildWorkflow(workflowName, description, "webhook", nodes))
            .Returns(mockWorkflow);

        var httpClientFactory = CreateMockHttpClientFactory(HttpStatusCode.OK, expectedResponse);
        var sut = new N8nService(httpClientFactory, _configMock.Object, _workflowBuilderMock.Object, _loggerMock.Object);

        // Act
        var result = await sut.CreateWorkflowAsync(workflowName, description, "webhook", nodes);

        // Assert
        var apiResponse = ParseApiResponse(result);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().Be(expectedResponse);
        _workflowBuilderMock.Verify(x => x.BuildWorkflow(workflowName, description, "webhook", nodes), Times.Once);
    }

    [Fact]
    public async Task DeleteWorkflowAsync_ShouldReturnSuccessMessage_WhenWorkflowDeleted()
    {
        // Arrange
        var workflowId = "workflow-to-delete";
        var httpClientFactory = CreateMockHttpClientFactory(HttpStatusCode.OK, "{}");
        var sut = new N8nService(httpClientFactory, _configMock.Object, _workflowBuilderMock.Object, _loggerMock.Object);

        // Act
        var result = await sut.DeleteWorkflowAsync(workflowId);

        // Assert
        var apiResponse = ParseApiResponse(result);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
    }

    [Fact]
    public async Task ActivateWorkflowAsync_ShouldActivateWorkflow()
    {
        // Arrange
        var workflowId = "workflow-to-activate";
        var expectedResponse = "{\"active\": true}";
        var httpClientFactory = CreateMockHttpClientFactory(HttpStatusCode.OK, expectedResponse);
        var sut = new N8nService(httpClientFactory, _configMock.Object, _workflowBuilderMock.Object, _loggerMock.Object);

        // Act
        var result = await sut.ActivateWorkflowAsync(workflowId);

        // Assert
        var apiResponse = ParseApiResponse(result);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().Be(expectedResponse);
    }

    [Fact]
    public async Task DeactivateWorkflowAsync_ShouldDeactivateWorkflow()
    {
        // Arrange
        var workflowId = "workflow-to-deactivate";
        var expectedResponse = "{\"active\": false}";
        var httpClientFactory = CreateMockHttpClientFactory(HttpStatusCode.OK, expectedResponse);
        var sut = new N8nService(httpClientFactory, _configMock.Object, _workflowBuilderMock.Object, _loggerMock.Object);

        // Act
        var result = await sut.DeactivateWorkflowAsync(workflowId);

        // Assert
        var apiResponse = ParseApiResponse(result);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().Be(expectedResponse);
    }

    [Fact]
    public async Task GetExecutionsAsync_ShouldReturnExecutions_WithDefaultParameters()
    {
        // Arrange
        var expectedResponse = "{\"data\": [{\"id\": \"exec1\"}]}";
        var httpClientFactory = CreateMockHttpClientFactory(HttpStatusCode.OK, expectedResponse);
        var sut = new N8nService(httpClientFactory, _configMock.Object, _workflowBuilderMock.Object, _loggerMock.Object);

        // Act
        var result = await sut.GetExecutionsAsync();

        // Assert
        var apiResponse = ParseApiResponse(result);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().Be(expectedResponse);
    }

    [Fact]
    public async Task GetExecutionsAsync_ShouldReturnExecutions_WithAllFilters()
    {
        // Arrange
        var expectedResponse = "{\"data\": [{\"id\": \"exec1\", \"status\": \"error\"}]}";
        var httpMessageHandlerMock = new Mock<HttpMessageHandler>();
        var httpClient = new HttpClient(httpMessageHandlerMock.Object)
        {
            BaseAddress = new Uri(_testConfig.ServiceUrl)
        };

        httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.RequestUri!.ToString().Contains("limit=10") &&
                    req.RequestUri!.ToString().Contains("includeData=true") &&
                    req.RequestUri!.ToString().Contains("status=error") &&
                    req.RequestUri!.ToString().Contains("workflowId=wf123") &&
                    req.RequestUri!.ToString().Contains("projectId=proj456")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(expectedResponse)
            });

        var httpClientFactoryMock = new Mock<IHttpClientFactory>();
        httpClientFactoryMock.Setup(x => x.CreateClient("N8nAPI")).Returns(httpClient);
        var sut = new N8nService(httpClientFactoryMock.Object, _configMock.Object, _workflowBuilderMock.Object, _loggerMock.Object);

        // Act
        var result = await sut.GetExecutionsAsync(10, true, "error", "wf123", "proj456");

        // Assert
        var apiResponse = ParseApiResponse(result);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().Be(expectedResponse);
    }

    [Fact]
    public async Task GetExecutionByIdAsync_ShouldReturnExecution_WhenExists()
    {
        // Arrange
        var executionId = "exec123";
        var expectedResponse = "{\"id\": \"exec123\", \"status\": \"success\"}";
        var httpClientFactory = CreateMockHttpClientFactory(HttpStatusCode.OK, expectedResponse);
        var sut = new N8nService(httpClientFactory, _configMock.Object, _workflowBuilderMock.Object, _loggerMock.Object);

        // Act
        var result = await sut.GetExecutionByIdAsync(executionId);

        // Assert
        var apiResponse = ParseApiResponse(result);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().Be(expectedResponse);
    }

    [Fact]
    public async Task GetExecutionByIdAsync_ShouldIncludeData_WhenRequested()
    {
        // Arrange
        var executionId = "exec123";
        var expectedResponse = "{\"id\": \"exec123\", \"data\": {}}";
        var httpMessageHandlerMock = new Mock<HttpMessageHandler>();
        var httpClient = new HttpClient(httpMessageHandlerMock.Object)
        {
            BaseAddress = new Uri(_testConfig.ServiceUrl)
        };

        httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.RequestUri!.ToString().Contains("includeData=true")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(expectedResponse)
            });

        var httpClientFactoryMock = new Mock<IHttpClientFactory>();
        httpClientFactoryMock.Setup(x => x.CreateClient("N8nAPI")).Returns(httpClient);
        var sut = new N8nService(httpClientFactoryMock.Object, _configMock.Object, _workflowBuilderMock.Object, _loggerMock.Object);

        // Act
        var result = await sut.GetExecutionByIdAsync(executionId, true);

        // Assert
        var apiResponse = ParseApiResponse(result);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().Be(expectedResponse);
    }

    [Fact]
    public async Task DeleteExecutionAsync_ShouldReturnSuccessMessage()
    {
        // Arrange
        var executionId = "exec-to-delete";
        var httpClientFactory = CreateMockHttpClientFactory(HttpStatusCode.OK, "{}");
        var sut = new N8nService(httpClientFactory, _configMock.Object, _workflowBuilderMock.Object, _loggerMock.Object);

        // Act
        var result = await sut.DeleteExecutionAsync(executionId);

        // Assert
        var apiResponse = ParseApiResponse(result);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task GetActiveWorkflowsAsync_ShouldReturnError_WhenApiReturnsError(HttpStatusCode statusCode)
    {
        // Arrange
        var httpClientFactory = CreateMockHttpClientFactory(statusCode, "Error");
        var sut = new N8nService(httpClientFactory, _configMock.Object, _workflowBuilderMock.Object, _loggerMock.Object);

        // Act
        var result = await sut.GetActiveWorkflowsAsync();

        // Assert
        var apiResponse = ParseApiResponse(result);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeFalse();
        apiResponse.Error.Should().NotBeNull();
        apiResponse.Error!.StatusCode.Should().Be((int)statusCode);
        apiResponse.Error.Message.Should().Contain("N8n API Error");
    }

    private HttpClient CreateMockHttpClient(HttpStatusCode statusCode, string content)
    {
        var httpMessageHandlerMock = new Mock<HttpMessageHandler>();
        httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = statusCode,
                Content = new StringContent(content)
            });

        return new HttpClient(httpMessageHandlerMock.Object)
        {
            BaseAddress = new Uri(_testConfig.ServiceUrl)
        };
    }

    private static ApiResponse? ParseApiResponse(string json)
    {
        return JsonSerializer.Deserialize<ApiResponse>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
    }

    private IHttpClientFactory CreateMockHttpClientFactory(HttpStatusCode statusCode, string content)
    {
        var httpClient = CreateMockHttpClient(statusCode, content);
        var httpClientFactoryMock = new Mock<IHttpClientFactory>();
        httpClientFactoryMock.Setup(x => x.CreateClient("N8nAPI")).Returns(httpClient);
        return httpClientFactoryMock.Object;
    }
}
