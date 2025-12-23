using System.Text.Json.Serialization;

namespace N8Net.Mcp.Models;

public class N8nWorkflow
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("nodes")]
    public List<N8nNode> Nodes { get; set; } = new();

    [JsonPropertyName("connections")]
    public Dictionary<string, N8nConnection> Connections { get; set; } = new();

    [JsonPropertyName("settings")]
    public N8nSettings Settings { get; set; } = new();

    [JsonPropertyName("active")]
    [JsonIgnore]
    public bool Active { get; set; } = false;
}

public class N8nNode
{
    [JsonPropertyName("parameters")]
    public Dictionary<string, object> Parameters { get; set; } = new();

    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("typeVersion")]
    public double TypeVersion { get; set; } = 1;

    [JsonPropertyName("position")]
    public double[] Position { get; set; } = new double[] { 0, 0 };

    [JsonPropertyName("webhookId")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? WebhookId { get; set; }
}

public class N8nConnection
{
    [JsonPropertyName("main")]
    public List<List<N8nConnectionData>> Main { get; set; } = new();
}

public class N8nConnectionData
{
    [JsonPropertyName("node")]
    public string Node { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = "main";

    [JsonPropertyName("index")]
    public int Index { get; set; } = 0;
}

public class N8nSettings
{
    [JsonPropertyName("executionOrder")]
    public string ExecutionOrder { get; set; } = "v1";
}
