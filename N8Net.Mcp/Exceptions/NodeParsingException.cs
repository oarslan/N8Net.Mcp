namespace N8Net.Mcp.Exceptions;


public class NodeParsingException : WorkflowValidationException
{
    public string? NodeSpec { get; }
    public int? NodeIndex { get; }

    public NodeParsingException(string message, string nodeSpec, int nodeIndex)
        : base(message, nodeSpec, $"Node index: {nodeIndex}")
    {
        NodeSpec = nodeSpec;
        NodeIndex = nodeIndex;
    }

    public NodeParsingException(string message, string nodeSpec)
        : base(message, nodeSpec, "Node parsing")
    {
        NodeSpec = nodeSpec;
    }

    public NodeParsingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
