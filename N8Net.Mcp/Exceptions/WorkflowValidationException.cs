namespace N8Net.Mcp.Exceptions;


public class WorkflowValidationException : Exception
{
    public string? InvalidInput { get; }
    public string? ValidationContext { get; }

    public WorkflowValidationException(string message) : base(message)
    {
    }

    public WorkflowValidationException(string message, string invalidInput, string validationContext)
        : base(message)
    {
        InvalidInput = invalidInput;
        ValidationContext = validationContext;
    }

    public WorkflowValidationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
