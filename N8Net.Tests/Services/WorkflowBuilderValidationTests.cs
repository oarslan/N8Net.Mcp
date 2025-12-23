using N8Net.Mcp.Services;
using N8Net.Mcp.Exceptions;

namespace N8Net.Tests.Services;

public class WorkflowBuilderValidationTests
{
    private readonly WorkflowBuilder _builder;

    public WorkflowBuilderValidationTests()
    {
        _builder = new WorkflowBuilder();
    }

    #region Workflow Input Validation Tests

    [Fact]
    public void BuildWorkflow_EmptyWorkflowName_ThrowsWorkflowValidationException()
    {
        // Arrange
        string emptyName = "";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = "code";

        // Act & Assert
        var exception = Assert.Throws<WorkflowValidationException>(() =>
            _builder.BuildWorkflow(emptyName, description, triggerType, nodes));

        Assert.Contains("Workflow name cannot be empty", exception.Message);
        Assert.Equal(emptyName, exception.InvalidInput);
    }

    [Fact]
    public void BuildWorkflow_NullWorkflowName_ThrowsWorkflowValidationException()
    {
        // Arrange
        string? nullName = null;
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = "code";

        // Act & Assert
        var exception = Assert.Throws<WorkflowValidationException>(() =>
            _builder.BuildWorkflow(nullName!, description, triggerType, nodes));

        Assert.Contains("Workflow name cannot be empty", exception.Message);
    }

    [Fact]
    public void BuildWorkflow_TooLongWorkflowName_ThrowsWorkflowValidationException()
    {
        // Arrange
        string longName = new string('a', 201); // 201 characters
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = "code";

        // Act & Assert
        var exception = Assert.Throws<WorkflowValidationException>(() =>
            _builder.BuildWorkflow(longName, description, triggerType, nodes));

        Assert.Contains("too long", exception.Message);
        Assert.Contains("200 characters", exception.Message);
    }

    [Fact]
    public void BuildWorkflow_EmptyDescription_ThrowsWorkflowValidationException()
    {
        // Arrange
        string name = "Test Workflow";
        string emptyDescription = "";
        string triggerType = "webhook";
        string nodes = "code";

        // Act & Assert
        var exception = Assert.Throws<WorkflowValidationException>(() =>
            _builder.BuildWorkflow(name, emptyDescription, triggerType, nodes));

        Assert.Contains("description cannot be empty", exception.Message);
    }

    [Fact]
    public void BuildWorkflow_EmptyTriggerType_ThrowsWorkflowValidationException()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string emptyTriggerType = "";
        string nodes = "code";

        // Act & Assert
        var exception = Assert.Throws<WorkflowValidationException>(() =>
            _builder.BuildWorkflow(name, description, emptyTriggerType, nodes));

        Assert.Contains("Trigger type cannot be empty", exception.Message);
    }

    [Fact]
    public void BuildWorkflow_ValidInputs_Succeeds()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = "code";

        // Act
        var workflow = _builder.BuildWorkflow(name, description, triggerType, nodes);

        // Assert
        Assert.NotNull(workflow);
        Assert.Equal(name, workflow.Name);
    }

    #endregion

    #region HTTP Node Validation Tests

    [Fact]
    public void BuildWorkflow_HttpNodeWithoutUrl_ThrowsNodeParsingException()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = "http[]"; // Empty HTTP spec

        // Act & Assert
        var exception = Assert.Throws<NodeParsingException>(() =>
            _builder.BuildWorkflow(name, description, triggerType, nodes));

        Assert.Contains("empty or malformed", exception.Message);
        Assert.Contains("http", exception.NodeSpec?.ToLower());
    }

    [Fact]
    public void BuildWorkflow_HttpNodeWithInvalidUrl_ThrowsNodeParsingException()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = "http[GET:invalid-url]"; // Invalid URL format

        // Act & Assert
        var exception = Assert.Throws<NodeParsingException>(() =>
            _builder.BuildWorkflow(name, description, triggerType, nodes));

        Assert.Contains("Invalid URL format", exception.Message);
        Assert.Contains("absolute", exception.Message);
    }

    [Fact]
    public void BuildWorkflow_HttpNodeWithMalformedUrl_ThrowsNodeParsingException()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = "http[GET:not-a-url]"; // Malformed URL (no protocol)

        // Act & Assert
        var exception = Assert.Throws<NodeParsingException>(() =>
            _builder.BuildWorkflow(name, description, triggerType, nodes));

        Assert.Contains("Invalid URL format", exception.Message);
        Assert.Contains("absolute", exception.Message);
    }

    [Fact]
    public void BuildWorkflow_HttpNodeWithValidUrl_Succeeds()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = "http[GET:https://api.example.com]";

        // Act
        var workflow = _builder.BuildWorkflow(name, description, triggerType, nodes);

        // Assert
        Assert.NotNull(workflow);
        Assert.Contains(workflow.Nodes, n => n.Type == "n8n-nodes-base.httpRequest");
    }

    [Fact]
    public void BuildWorkflow_HttpNodeWithQueryParams_Succeeds()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = "http[GET:https://api.example.com?id=1&name=test]";

        // Act
        var workflow = _builder.BuildWorkflow(name, description, triggerType, nodes);

        // Assert
        Assert.NotNull(workflow);
        var httpNode = workflow.Nodes.FirstOrDefault(n => n.Type == "n8n-nodes-base.httpRequest");
        Assert.NotNull(httpNode);
    }

    [Fact]
    public void BuildWorkflow_HttpNodeWithJsonBody_UsesJsonBodyFormat()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = @"http[POST:https://api.example.com|body:{""name"":""John"",""age"":30}]";

        // Act
        var workflow = _builder.BuildWorkflow(name, description, triggerType, nodes);

        // Assert
        Assert.NotNull(workflow);
        var httpNode = workflow.Nodes.FirstOrDefault(n => n.Type == "n8n-nodes-base.httpRequest");
        Assert.NotNull(httpNode);

        // Verify JSON body parameters are set
        Assert.True(httpNode.Parameters.ContainsKey("sendBody"));
        Assert.True(httpNode.Parameters.ContainsKey("specifyBody"));
        Assert.True(httpNode.Parameters.ContainsKey("jsonBody"));

        Assert.Equal(true, httpNode.Parameters["sendBody"]);
        Assert.Equal("json", httpNode.Parameters["specifyBody"]);
        Assert.Equal(@"{""name"":""John"",""age"":30}", httpNode.Parameters["jsonBody"]);

        // Verify bodyParametersUi is NOT present
        Assert.False(httpNode.Parameters.ContainsKey("bodyParametersUi"));
    }

    [Fact]
    public void BuildWorkflow_HttpNodeWithFormBody_UsesBodyParametersUi()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = "http[POST:https://api.example.com|body:name=John]";

        // Act
        var workflow = _builder.BuildWorkflow(name, description, triggerType, nodes);

        // Assert
        Assert.NotNull(workflow);
        var httpNode = workflow.Nodes.FirstOrDefault(n => n.Type == "n8n-nodes-base.httpRequest");
        Assert.NotNull(httpNode);

        // Verify form parameters are set
        Assert.True(httpNode.Parameters.ContainsKey("bodyParametersUi"));

        // Verify JSON body parameters are NOT present
        Assert.False(httpNode.Parameters.ContainsKey("sendBody"));
        Assert.False(httpNode.Parameters.ContainsKey("specifyBody"));
        Assert.False(httpNode.Parameters.ContainsKey("jsonBody"));
    }

    [Fact]
    public void BuildWorkflow_HttpNodeWithJsonArray_UsesJsonBodyFormat()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = @"http[POST:https://api.example.com|body:[{""id"":1},{""id"":2}]]";

        // Act
        var workflow = _builder.BuildWorkflow(name, description, triggerType, nodes);

        // Assert
        Assert.NotNull(workflow);
        var httpNode = workflow.Nodes.FirstOrDefault(n => n.Type == "n8n-nodes-base.httpRequest");
        Assert.NotNull(httpNode);

        // Verify JSON body parameters are set
        Assert.True(httpNode.Parameters.ContainsKey("jsonBody"));
        Assert.Equal(@"[{""id"":1},{""id"":2}]", httpNode.Parameters["jsonBody"]);
    }

    [Fact]
    public void BuildWorkflow_HttpNodeWithComplexJson_Succeeds()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = @"http[POST:https://api.example.com|body:{""user"":{""name"":""John"",""email"":""john@example.com""},""active"":true}]";

        // Act
        var workflow = _builder.BuildWorkflow(name, description, triggerType, nodes);

        // Assert
        Assert.NotNull(workflow);
        var httpNode = workflow.Nodes.FirstOrDefault(n => n.Type == "n8n-nodes-base.httpRequest");
        Assert.NotNull(httpNode);

        // Verify JSON body is preserved
        Assert.Equal(@"{""user"":{""name"":""John"",""email"":""john@example.com""},""active"":true}",
                     httpNode.Parameters["jsonBody"]);
    }

    [Fact]
    public void BuildWorkflow_HttpNodeWithJsonAndHeaders_Succeeds()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = @"http[POST:https://api.example.com|header:Content-Type=application/json|body:{""test"":""data""}]";

        // Act
        var workflow = _builder.BuildWorkflow(name, description, triggerType, nodes);

        // Assert
        Assert.NotNull(workflow);
        var httpNode = workflow.Nodes.FirstOrDefault(n => n.Type == "n8n-nodes-base.httpRequest");
        Assert.NotNull(httpNode);

        // Verify both JSON body and headers are set
        Assert.Equal(@"{""test"":""data""}", httpNode.Parameters["jsonBody"]);
        Assert.True(httpNode.Parameters.ContainsKey("headerParametersUi"));
    }

    #endregion

    #region IF Node Validation Tests

    [Fact]
    public void BuildWorkflow_IfNodeWithoutBrackets_CreatesDefaultIfNode()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = "if"; // No brackets - treated as simple node with defaults

        // Act
        var workflow = _builder.BuildWorkflow(name, description, triggerType, nodes);

        // Assert - Simple "if" without brackets creates a default IF node
        Assert.NotNull(workflow);
        var ifNode = workflow.Nodes.FirstOrDefault(n => n.Type == "n8n-nodes-base.if");
        Assert.NotNull(ifNode);
    }

    [Fact]
    public void BuildWorkflow_IfNodeWithEmptyCondition_ThrowsNodeParsingException()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = "if[]"; // Empty condition

        // Act & Assert
        var exception = Assert.Throws<NodeParsingException>(() =>
            _builder.BuildWorkflow(name, description, triggerType, nodes));

        Assert.Contains("condition cannot be empty", exception.Message);
    }

    [Fact]
    public void BuildWorkflow_IfNodeWithOnlyOneValue_ThrowsNodeParsingException()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = "if[$json.value]"; // Only one value

        // Act & Assert
        var exception = Assert.Throws<NodeParsingException>(() =>
            _builder.BuildWorkflow(name, description, triggerType, nodes));

        Assert.Contains("at least two values", exception.Message);
    }

    [Fact]
    public void BuildWorkflow_IfNodeWithEmptyValue1_ThrowsNodeParsingException()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = "if[:value2:equal]"; // Empty value1

        // Act & Assert
        var exception = Assert.Throws<NodeParsingException>(() =>
            _builder.BuildWorkflow(name, description, triggerType, nodes));

        Assert.Contains("value1 cannot be empty", exception.Message);
    }

    [Fact]
    public void BuildWorkflow_IfNodeWithValidCondition_Succeeds()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = "if[$json.name:test:equal]";

        // Act
        var workflow = _builder.BuildWorkflow(name, description, triggerType, nodes);

        // Assert
        Assert.NotNull(workflow);
        var ifNode = workflow.Nodes.FirstOrDefault(n => n.Type == "n8n-nodes-base.if");
        Assert.NotNull(ifNode);
    }

    [Fact]
    public void BuildWorkflow_IfNodeWithTwoValuesNoOperator_UsesDefaultEqual()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = "if[$json.status:success]"; // No operator specified

        // Act
        var workflow = _builder.BuildWorkflow(name, description, triggerType, nodes);

        // Assert
        Assert.NotNull(workflow);
        var ifNode = workflow.Nodes.FirstOrDefault(n => n.Type == "n8n-nodes-base.if");
        Assert.NotNull(ifNode);
    }

    #endregion

    #region Complex Workflow Tests

    [Fact]
    public void BuildWorkflow_MixedValidAndInvalidNodes_ThrowsOnFirstInvalid()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = "code, http[invalid], set"; // Invalid HTTP node in the middle

        // Act & Assert
        var exception = Assert.Throws<NodeParsingException>(() =>
            _builder.BuildWorkflow(name, description, triggerType, nodes));

        Assert.NotNull(exception);
    }

    [Fact]
    public void BuildWorkflow_IfNodeWithBranches_ValidatesAllBranchNodes()
    {
        // Arrange
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        string nodes = "if[$json.status:success:equal], (set, code), (http[GET:https://api.example.com])";

        // Act
        var workflow = _builder.BuildWorkflow(name, description, triggerType, nodes);

        // Assert
        Assert.NotNull(workflow);
        Assert.True(workflow.Nodes.Count >= 4); // Webhook + IF + branches
    }

    [Fact]
    public void BuildWorkflow_IfNodeWithBranchesAndFollowingNode_UsesCorrectIndices()
    {
        // Arrange - Test that node counter doesn't skip indices after IF branches
        string name = "Test Workflow";
        string description = "Test description";
        string triggerType = "webhook";
        // IF (index 0) + True(HTTP=1, Set=2) + False(Code=3) + Email should be index 4
        string nodes = "if[$json.x:10:larger], (http[GET:https://api1.com], set), (code), email";

        // Act
        var workflow = _builder.BuildWorkflow(name, description, triggerType, nodes);

        // Assert
        Assert.NotNull(workflow);

        // Total nodes: Webhook trigger + IF + HTTP + Set + Code + Email = 6
        Assert.Equal(6, workflow.Nodes.Count);

        // Check positions - nodes are created with index-based grid positions
        // Grid: xStart=450, xGap=220, yStart=300, yGap=180, 3 nodes per row
        // Formula: x = 450 + (index % 3) * 220, y = 300 + (index / 3) * 180

        var ifNode = workflow.Nodes.First(n => n.Type == "n8n-nodes-base.if");
        var httpNode = workflow.Nodes.First(n => n.Type == "n8n-nodes-base.httpRequest");
        var setNode = workflow.Nodes.First(n => n.Name.StartsWith("Set"));
        var codeNode = workflow.Nodes.First(n => n.Name.StartsWith("Code"));
        var emailNode = workflow.Nodes.First(n => n.Name.StartsWith("Email"));

        // IF at index 0: [450, 300]
        Assert.Equal(450, ifNode.Position[0]);
        Assert.Equal(300, ifNode.Position[1]);

        // HTTP at index 1: [670, 300]
        Assert.Equal(670, httpNode.Position[0]);
        Assert.Equal(300, httpNode.Position[1]);

        // Set at index 2: [890, 300]
        Assert.Equal(890, setNode.Position[0]);
        Assert.Equal(300, setNode.Position[1]);

        // Code at index 3: [450, 480] (row 1, col 0)
        Assert.Equal(450, codeNode.Position[0]);
        Assert.Equal(480, codeNode.Position[1]);

        // Email at index 4: [670, 480] (row 1, col 1)
        // If bug existed, this would be at [890, 480] (index 5 skipped)
        Assert.Equal(670, emailNode.Position[0]);
        Assert.Equal(480, emailNode.Position[1]);
    }

    #endregion
}
