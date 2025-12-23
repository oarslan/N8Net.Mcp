using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using N8Net.Mcp.Models;
using N8Net.Mcp.Exceptions;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace N8Net.Mcp.Services;

[McpServerToolType]
public class N8nService : IN8nService
{
    private readonly HttpClient _httpClient;
    private readonly N8nConfiguration _config;
    private readonly IWorkflowBuilder _workflowBuilder;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly ILogger<N8nService> _logger;

    public N8nService(IHttpClientFactory httpClientFactory, IOptions<N8nConfiguration> config, IWorkflowBuilder workflowBuilder, ILogger<N8nService> logger)
    {
        _logger = logger;
        _httpClient = httpClientFactory.CreateClient("N8nAPI");
        _config = config.Value;
        _workflowBuilder = workflowBuilder;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        if (string.IsNullOrEmpty(_config.ServiceUrl))
        {
            _logger.LogError("N8n ServiceUrl is not configured");
            throw new InvalidOperationException("N8n ServiceUrl is not configured.");
        }

        if (string.IsNullOrEmpty(_config.ApiKey))
        {
            _logger.LogError("N8n ApiKey is not configured");
            throw new InvalidOperationException("N8n ApiKey is not configured.");
        }

        _logger.LogInformation("N8nService initialized with ServiceUrl: {ServiceUrl}", _config.ServiceUrl);
    }

    [McpServerTool]
    [Description("Get the current n8n configuration")]
    public string GetConfiguration()
    {
        try
        {
            var config = new
            {
                ServiceUrl = _config.ServiceUrl,
                ApiKeyConfigured = !string.IsNullOrEmpty(_config.ApiKey)
            };
            var configJson = JsonSerializer.Serialize(config, _jsonOptions);
            var response = ApiResponse.FromSuccess(configJson);
            return JsonSerializer.Serialize(response, _jsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error serializing configuration");
            var response = ApiResponse.FromException(ex, "GetConfiguration");
            return JsonSerializer.Serialize(response, _jsonOptions);
        }
    }

    [McpServerTool]
    [Description("Get the list of active workflows from n8n")]
    public async Task<string> GetActiveWorkflowsAsync([System.ComponentModel.Description("Limit the number of workflows returned. Default is 10.")] int limit = 10)
    {
        return await ExecuteRequestAsync(async () => await _httpClient.GetAsync($"workflows?active=true&limit={limit}"));
    }

    [McpServerTool]
    [Description("Get a specific workflow by ID from n8n")]
    public async Task<string> GetWorkflowByIdAsync([System.ComponentModel.Description("The ID of the workflow to retrieve")] string workflowId)
    {
        return await ExecuteRequestAsync(async () => await _httpClient.GetAsync($"workflows/{workflowId}"));
    }

    [McpServerTool]
    [Description("Create a new workflow in n8n")]
    public async Task<string> CreateWorkflowAsync(
        [System.ComponentModel.Description("The name of the workflow to create")] string workflowName,
        [System.ComponentModel.Description("Description of what this workflow does")] string description,
        [System.ComponentModel.Description("Trigger type: webhook (default, leave empty for webhook), manual, schedule, slack, telegram, github, discord, email. IMPORTANT: Leave this empty or use 'webhook' unless user explicitly requests a different trigger type.")] string triggerType = "webhook",
        [System.ComponentModel.Description("Nodes specification. FORMATS: (1) Simple: '3 code, http, if'. (2) HTTP: 'http[METHOD:url|body:key=value]' - METHOD must match user request (PUT/POST/GET/DELETE/PATCH). (3) IF with branches: 'if[value1:value2:operator], (true_nodes), (false_nodes)' - use parentheses to group nodes for each branch. OPERATORS: equal, notEqual, larger, smaller, contains, startsWith, endsWith. EXAMPLES: 'http[PUT:http://example.com|body:name=value], if[$json.status:success:equal], (set, http[GET:api.com]), (code, set)' means IF true→Set→HTTP(GET), IF false→Code→Set. Each branch can have multiple nodes with detailed specs. CRITICAL: Match HTTP method exactly to user request.")] string nodes = "")
    {
        try
        {
            var workflow = _workflowBuilder.BuildWorkflow(workflowName, description, triggerType, nodes);
            var workflowJson = JsonSerializer.Serialize(workflow, _jsonOptions);

            var content = new StringContent(workflowJson, System.Text.Encoding.UTF8, "application/json");
            return await ExecuteRequestAsync(async () => await _httpClient.PostAsync("workflows", content));
        }
        catch (WorkflowValidationException ex)
        {
            _logger.LogWarning(ex, "Workflow validation failed: {Message}", ex.Message);
            var response = ApiResponse.FromError(400, ex.Message, ex.ValidationContext);
            return JsonSerializer.Serialize(response, _jsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create workflow");
            var response = ApiResponse.FromException(ex, "CreateWorkflow");
            return JsonSerializer.Serialize(response, _jsonOptions);
        }
    }

    [McpServerTool]
    [Description("Delete a workflow from n8n")]
    public async Task<string> DeleteWorkflowAsync(
        [System.ComponentModel.Description("The ID of the workflow to delete")] string workflowId)
    {
        return await ExecuteRequestAsync(async () => await _httpClient.DeleteAsync($"workflows/{workflowId}"));
    }

    [McpServerTool]
    [Description("Activate a workflow in n8n")]
    public async Task<string> ActivateWorkflowAsync(
        [System.ComponentModel.Description("The ID of the workflow to activate")] string workflowId)
    {
        return await ExecuteRequestAsync(async () => await _httpClient.PostAsync($"workflows/{workflowId}/activate", null));
    }

    [McpServerTool]
    [Description("Deactivate a workflow in n8n")]
    public async Task<string> DeactivateWorkflowAsync(
        [System.ComponentModel.Description("The ID of the workflow to deactivate")] string workflowId)
    {
        return await ExecuteRequestAsync(async () => await _httpClient.PostAsync($"workflows/{workflowId}/deactivate", null));
    }

    [McpServerTool]
    [Description("Get the list of executions from n8n")]
    public async Task<string> GetExecutionsAsync(
        [System.ComponentModel.Description("Limit the number of executions returned. Default is 5.")] int limit = 5,
        [System.ComponentModel.Description("Include execution data in response. Default is false.")] bool includeData = false,
        [System.ComponentModel.Description("Filter by execution status: error, success, or waiting (optional)")] string? status = null,
        [System.ComponentModel.Description("Filter by workflow ID (optional)")] string? workflowId = null,
        [System.ComponentModel.Description("Filter by project ID (optional)")] string? projectId = null)
    {
        var queryParams = new List<string> { $"limit={limit}", $"includeData={includeData.ToString().ToLower()}" };

        if (!string.IsNullOrEmpty(status))
        {
            queryParams.Add($"status={status}");
        }

        if (!string.IsNullOrEmpty(workflowId))
        {
            queryParams.Add($"workflowId={workflowId}");
        }

        if (!string.IsNullOrEmpty(projectId))
        {
            queryParams.Add($"projectId={projectId}");
        }

        var queryString = string.Join("&", queryParams);
        return await ExecuteRequestAsync(async () => await _httpClient.GetAsync($"executions?{queryString}"));
    }

    [McpServerTool]
    [Description("Get a specific execution by ID from n8n")]
    public async Task<string> GetExecutionByIdAsync(
        [System.ComponentModel.Description("The ID of the execution to retrieve")] string executionId,
        [System.ComponentModel.Description("Include execution data in response. Default is false.")] bool includeData = false)
    {
        return await ExecuteRequestAsync(async () => await _httpClient.GetAsync($"executions/{executionId}?includeData={includeData.ToString().ToLower()}"));
    }

    [McpServerTool]
    [Description("Delete an execution from n8n")]
    public async Task<string> DeleteExecutionAsync(
        [System.ComponentModel.Description("The ID of the execution to delete")] string executionId)
    {
        return await ExecuteRequestAsync(async () => await _httpClient.DeleteAsync($"executions/{executionId}"));
    }

    private async Task<string> ExecuteRequestAsync(Func<Task<HttpResponseMessage>> requestFunc)
    {
        try
        {
            var response = await requestFunc();

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError("N8n API returned error status {StatusCode}: {ErrorContent}",
                    response.StatusCode, errorContent);

                var apiResponse = ApiResponse.FromError(
                    (int)response.StatusCode,
                    $"N8n API Error: {response.ReasonPhrase}",
                    errorContent);

                return JsonSerializer.Serialize(apiResponse, _jsonOptions);
            }

            var result = await response.Content.ReadAsStringAsync();
            var successResponse = ApiResponse.FromSuccess(result);
            return JsonSerializer.Serialize(successResponse, _jsonOptions);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP request to n8n API failed");
            var apiResponse = ApiResponse.FromException(ex, "HTTP request failed");
            return JsonSerializer.Serialize(apiResponse, _jsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error executing n8n API request");
            var apiResponse = ApiResponse.FromException(ex, "N8n API request");
            return JsonSerializer.Serialize(apiResponse, _jsonOptions);
        }
    }
}
