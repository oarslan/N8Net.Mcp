using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using System.Diagnostics;


var currentDir = new DirectoryInfo(AppContext.BaseDirectory);
while (currentDir != null && !File.Exists(Path.Combine(currentDir.FullName, "N8Net.Mcp.sln")))
{
    currentDir = currentDir.Parent;
}

if (currentDir == null)
{
    Console.WriteLine("ERROR: Could not find N8Net.sln in parent directories.");
    return;
}

var solutionDir = currentDir.FullName;
Console.WriteLine($"Solution Directory: {solutionDir}");


var serverDllPath = Path.Combine(solutionDir, "N8Net", "bin", "Debug", "net8.0", "N8Net.dll");

Console.WriteLine($"Starting server from: {serverDllPath}");
if (!File.Exists(serverDllPath))
{
    Console.WriteLine($"ERROR: Server DLL not found at {serverDllPath}");
    return;
}

var transport = new StdioClientTransport(new StdioClientTransportOptions
{
    Command = "dotnet",
    Arguments = [serverDllPath],
    WorkingDirectory = Path.GetDirectoryName(serverDllPath)
});

var client = await McpClient.CreateAsync(transport);

Console.WriteLine("Connected to MCP Server!");
Console.Out.Flush();


Console.WriteLine("\nAvailable Tools:");
var tools = await client.ListToolsAsync();
foreach (var tool in tools)
{
    Console.WriteLine($"- {tool.Name}: {tool.Description}");
}
Console.Out.Flush();


Console.WriteLine("\nCalling get_active_workflows...");
Console.Out.Flush();
try
{

    var result = await client.CallToolAsync("get_active_workflows");
    Console.WriteLine("Result:");
    Console.Out.Flush();

    foreach (var content in result.Content)
    {
        Console.WriteLine($"Content Type: {content.GetType().Name}");
        try
        {
            dynamic d = content;
            Console.WriteLine($"Text: {d.Text}");
        }
        catch
        {
            Console.WriteLine($"Content: {content}");
        }
    }
}
catch (Exception ex)
{
    Console.WriteLine($"Error calling tool: {ex.Message}");
    Console.Out.Flush();
}

await client.DisposeAsync();
