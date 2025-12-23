using N8Net.Mcp.Models;

namespace N8Net.Mcp.Services;

public interface IN8nService
{
    string GetConfiguration();
    Task<string> GetActiveWorkflowsAsync(int limit = 10);
    Task<string> GetWorkflowByIdAsync(string workflowId);
    Task<string> CreateWorkflowAsync(string workflowName, string description, string triggerType = "webhook", string nodes = "");
    Task<string> DeleteWorkflowAsync(string workflowId);
    Task<string> ActivateWorkflowAsync(string workflowId);
    Task<string> DeactivateWorkflowAsync(string workflowId);
    Task<string> GetExecutionsAsync(int limit = 5, bool includeData = false, string? status = null, string? workflowId = null, string? projectId = null);
    Task<string> GetExecutionByIdAsync(string executionId, bool includeData = false);
    Task<string> DeleteExecutionAsync(string executionId);
}
