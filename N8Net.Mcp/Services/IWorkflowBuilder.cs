using N8Net.Mcp.Models;

namespace N8Net.Mcp.Services;

public interface IWorkflowBuilder
{
    N8nWorkflow BuildWorkflow(string workflowName, string description, string triggerType, string nodes);
}
