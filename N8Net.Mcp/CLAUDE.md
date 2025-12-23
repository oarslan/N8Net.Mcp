# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

N8Net.Mcp is a .NET 8.0 MCP (Model Context Protocol) server that enables seamless integration between Claude Desktop and n8n workflow automation platform. Users can create, manage, and monitor n8n workflows through natural language conversations with Claude.

### Purpose
- **MCP Server for Claude Desktop**: Provides tools that Claude can invoke to manage n8n workflows
- **Natural Language Workflow Creation**: Users can describe workflows in plain English; the server translates to n8n JSON
- **Advanced Node Support**: Supports HTTP requests with full configuration, IF nodes with branching logic, and various trigger types
- **Production Ready**: Comprehensive error handling, validation, logging, and test coverage

### Key Capabilities
- Create workflows with complex node configurations (HTTP, IF, Code, Set, etc.)
- Support for conditional branching with parenthesis syntax: `if[condition], (true_nodes), (false_nodes)`
- HTTP nodes with methods, headers, query params, and body
- Multiple trigger types: webhook, manual, schedule, Slack, GitHub, Discord, etc.
- Workflow activation/deactivation and execution monitoring

## Build and Run Commands

### Development
```bash
# Build the project
dotnet build

# Run the MCP server
dotnet run

# Watch mode (auto-rebuild on file changes)
dotnet watch
```

### Testing
```bash
# Run tests (when test project exists)
dotnet test

# Run specific test
dotnet test --filter "FullyQualifiedName~TestName"
```

### Other Commands
```bash
# Restore dependencies
dotnet restore

# Clean build artifacts
dotnet clean

# Format code
dotnet format
```

## Architecture

This is an MCP server implemented using the Generic Host pattern with a clean, layered architecture:

### Project Structure
```
N8Net/
├── Exceptions/         # Custom exception types for validation
│   ├── WorkflowValidationException.cs  # Base validation exception
│   └── NodeParsingException.cs         # Node-specific parsing errors
├── Extensions/         # Service registration and configuration extensions
│   ├── ServiceCollectionExtensions.cs  # Service registration logic
│   └── HostBuilderExtensions.cs        # Host configuration with environment-based logging
├── Models/             # Configuration and data models
│   ├── N8nConfiguration.cs
│   └── N8n*.cs         # n8n workflow and node models
├── Services/           # Business logic layer
│   ├── IN8nService.cs     # Service interface
│   ├── N8nService.cs      # MCP tools implementation
│   └── WorkflowBuilder.cs # Workflow building and validation logic
└── Program.cs          # Clean entry point with error handling
```

### MCP Server Architecture
- **MCP Protocol Implementation**: Uses ModelContextProtocol SDK with Stdio transport
- **Tool Registration**: Automatic tool discovery from assembly with `[Tool]` attributes
- **n8n Integration**: HttpClient-based communication with n8n API
- **Input Validation**: Comprehensive validation with custom exceptions (`WorkflowValidationException`, `NodeParsingException`)
- **Configuration Validation**: Startup validation using Data Annotations
- **Environment-Based Logging**: Debug level in Development, Information level in Production (Serilog to file)
- **Graceful Shutdown**: Configured with 30-second shutdown timeout

### Design Patterns
- **Extension Methods**: Clean service registration in `ServiceCollectionExtensions`
- **Options Pattern**: Strongly-typed configuration with validation
- **Factory Pattern**: `IHttpClientFactory` for HTTP client management
- **Dependency Injection**: Full DI container usage throughout
- **Generic Host**: Modern .NET hosting model with lifecycle management

### Key Components
- **ServiceCollectionExtensions**: Registers n8n services and MCP server
- **HostBuilderExtensions**: Configures environment-based logging (Debug/Information) and host options
- **WorkflowBuilder**: Builds n8n workflows from natural language specs with comprehensive validation
- **N8nService**: Implements MCP tools for n8n operations (marked with `[Tool]` attribute)
- **Custom Exceptions**: Structured error handling with `WorkflowValidationException` and `NodeParsingException`
- **Program.cs**: Entry point with top-level exception handling

## Configuration

### Application Settings
Configuration is stored in:
- **appsettings.json**: Production settings (empty API key, committed to git)
- **appsettings.Development.json**: Development settings with actual credentials (excluded from git)

### Environment Configuration
Set the environment using:
```bash
# Linux/macOS
export ASPNETCORE_ENVIRONMENT=Development  # or Production

# Windows PowerShell
$env:ASPNETCORE_ENVIRONMENT="Development"
```

Or configure in Claude Desktop's `claude_desktop_config.json`:
```json
{
  "mcpServers": {
    "n8n": {
      "command": "dotnet",
      "args": ["/path/to/N8Net.dll"],
      "env": {
        "ASPNETCORE_ENVIRONMENT": "Production"
      }
    }
  }
}
```

### n8n Configuration
The `N8n` section in appsettings.json configures the n8n integration:
```json
{
  "N8n": {
    "ServiceUrl": "https://your-n8n-instance.com/api/v1/",
    "ApiKey": ""
  }
}
```

For development, create `appsettings.Development.json` (not committed to git):
```json
{
  "N8n": {
    "ServiceUrl": "http://localhost:5678/api/v1/",
    "ApiKey": "your-actual-api-key"
  }
}
```

- **ServiceUrl**: The base URL of your n8n instance (must end with `/api/v1/`)
- **ApiKey**: API key for authenticating with n8n (get from n8n Settings > API)
- Configuration is bound to `N8nConfiguration` class via dependency injection
- Use `IOptions<N8nConfiguration>` to inject configuration into services/endpoints

## Development Notes

### General
- The project uses implicit usings and nullable reference types
- Logging is file-based (Serilog) to avoid interfering with MCP Stdio transport
  - Logs location: `~/.n8net/logs/n8net-YYYYMMDD.log`
  - Development: Debug level
  - Production: Information level
  - Automatic daily rotation, keeps last 7 days
- Configuration validation occurs on startup - invalid config will prevent application start
- Uses exit codes: 0 for success, 1 for configuration/startup errors

### Error Handling and Validation
The project includes comprehensive input validation with descriptive error messages:

- **Workflow Validation**: Name, description, and trigger type validation
- **HTTP Node Validation**: URL format, method, headers, query params, and body validation
- **IF Node Validation**: Condition format, branching syntax, and value validation
- **Custom Exceptions**:
  - `WorkflowValidationException`: Base exception with context
  - `NodeParsingException`: Node-specific errors with node spec and index
- All validation errors include helpful messages explaining what's wrong and how to fix it

### MCP Server Development
- Follow MCP specification: https://spec.modelcontextprotocol.io/
- MCP uses Stdio transport - all communication happens via stdin/stdout
- Tool definitions must include name, description, and input schema
- Add new tools by creating methods with `[Tool]` attribute in service classes
- Tools are automatically discovered from assembly on startup
- Error responses must conform to MCP error format

### Adding New MCP Tools
1. Create a new method in a service class (e.g., `N8nService.cs`)
2. Add the `[Tool]` attribute with name and description
3. Define input parameters as method parameters
4. Return appropriate response types
5. Rebuild - tool will be automatically registered

### n8n Integration
- HttpClient is configured with n8n base URL and API key from settings
- All n8n API calls use the configured `X-N8N-API-KEY` header
- Implement proper error handling for n8n API failures
- Use `IN8nService` interface for dependency injection and testing

### API Response Format
All MCP tool responses use a structured JSON envelope to preserve error details:

**Success Response:**
```json
{
  "success": true,
  "data": "{n8n API response data}",
  "error": null
}
```

**Error Response:**
```json
{
  "success": false,
  "data": null,
  "error": {
    "statusCode": 404,
    "message": "N8n API Error: Not Found",
    "details": "{n8n error response body}"
  }
}
```

**Validation Error Response:**
```json
{
  "success": false,
  "data": null,
  "error": {
    "statusCode": 400,
    "message": "Workflow name cannot be empty",
    "details": "BuildWorkflow"
  }
}
```

Benefits:
- HTTP status codes are preserved (404, 500, etc.)
- n8n error response bodies are included in `details`
- Claude can parse and interpret errors accurately
- Consistent response format across all tools

### Workflow Syntax Examples
The server supports natural language workflow descriptions with special syntax:

**Simple Workflow**:
```
webhook, http[get:https://api.example.com], set[name=result]
```

**HTTP Node with Form Parameters**:
```
webhook, http[POST:https://api.example.com/users?active=true|header:Authorization=Bearer token|body:name=John|body:email=john@example.com]
```

**HTTP Node with JSON Body** (Auto-detected):
```
webhook, http[POST:https://api.example.com/users|header:Content-Type=application/json|body:{"name":"John","email":"john@example.com","age":30}]
```

**HTTP Node with Complex JSON**:
```
webhook, http[POST:https://api.example.com/api|body:{"user":{"name":"John","email":"test@example.com"},"metadata":{"source":"api","active":true}}]
```

**HTTP Node with JSON Array**:
```
webhook, http[POST:https://api.example.com/bulk|body:[{"id":1,"name":"Item1"},{"id":2,"name":"Item2"}]]
```

**IF Node with Branching**:
```
webhook, if[{{$json.value}} > 100], (http[get:https://api.high.com]), (http[get:https://api.low.com])
```

**Multiple Trigger Types**:
- `webhook` - Webhook trigger
- `manual` - Manual trigger
- `schedule[interval=1h]` - Scheduled trigger
- `slack`, `github`, `discord` - Platform-specific triggers

### HTTP Body Format Auto-Detection
The system automatically detects JSON body format based on syntax:
- **JSON Detection**: If body content starts with `{` and ends with `}` (object) OR starts with `[` and ends with `]` (array), it's treated as JSON
- **JSON Format**: Uses n8n's `sendBody: true`, `specifyBody: "json"`, and `jsonBody` parameters
- **Form Parameters**: Otherwise, uses `bodyParametersUi` for form-urlencoded format
- **Backwards Compatible**: Existing form parameter syntax continues to work

Examples:
- `body:{"key":"value"}` → JSON body (auto-detected)
- `body:[{"id":1}]` → JSON array (auto-detected)
- `body:key=value` → Form parameter
- `body:name=John|body:age=30` → Multiple form parameters

### Testing
- Comprehensive test coverage with 60+ tests
- Unit tests for workflow building and validation
- Tests for error handling and edge cases
- Tests for JSON body auto-detection
- Run tests with `dotnet test` from project root