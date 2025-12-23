# N8Net.Tests

Unit test suite for the N8Net.Mcp project.

## Running Tests

### Basic Test Run
```bash
dotnet test
```

### Run Tests from Project Root
```bash
# From N8Net.Mcp directory
dotnet test N8Net.Tests/N8Net.Tests.csproj
```

### Run Tests with Detailed Output
```bash
dotnet test --verbosity detailed
```

### Run Specific Test Class
```bash
dotnet test --filter "FullyQualifiedName~N8nServiceTests"
```

### Run Specific Test Method
```bash
dotnet test --filter "FullyQualifiedName~CreateWorkflowAsync_ShouldCreateWorkflow_WithDefaultWebhookTrigger"
```

### With Custom Configuration
You can override the test configuration using environment variables:

```bash
# Using environment variables (single line)
N8n__ServiceUrl="http://localhost:5678/api/v1/" N8n__ApiKey="your-real-api-key" dotnet test

# Or multiline
N8n__ServiceUrl="http://localhost:5678/api/v1/" \
N8n__ApiKey="your-real-api-key" \
dotnet test
```

### Using Real n8n Instance
If you want to test against a real n8n instance:

```bash
# Export environment variables
export N8n__ServiceUrl="https://your-n8n-instance.com/api/v1/"
export N8n__ApiKey="your-actual-api-key"

# Run tests
dotnet test
```

**Note**: Most tests use mocked HTTP clients and don't make real API calls. The configuration is mainly used for constructor validation tests.

## Test Coverage

### N8nServiceTests (21 tests)
- Configuration management
- Workflow CRUD operations
- Workflow activation/deactivation
- Execution management with filters
- Error handling scenarios

### ServiceCollectionExtensionsTests (6 tests)
- Dependency injection configuration
- HttpClient factory setup
- N8n configuration binding

### N8nConfigurationTests (8 tests)
- Configuration validation
- Data annotations testing
- URL and API key validation

## Test Dependencies

- **xUnit**: Test framework
- **Moq**: Mocking framework for HTTP clients
- **FluentAssertions**: Readable assertions

## Configuration Priority

Tests use the following priority for configuration:

1. **Environment Variables** (highest priority)
   - `N8n__ServiceUrl`
   - `N8n__ApiKey`

2. **Default Test Values** (fallback)
   - ServiceUrl: `http://localhost:5678/api/v1/`
   - ApiKey: `test-api-key`

## CI/CD Integration

For CI/CD pipelines, you can set environment variables:

```yaml
# GitHub Actions example
- name: Run Tests
  run: dotnet test
  env:
    N8n__ServiceUrl: ${{ secrets.N8N_SERVICE_URL }}
    N8n__ApiKey: ${{ secrets.N8N_API_KEY }}
```

```yaml
# Azure DevOps example
- task: DotNetCoreCLI@2
  displayName: 'Run Tests'
  inputs:
    command: 'test'
  env:
    N8n__ServiceUrl: $(N8N_SERVICE_URL)
    N8n__ApiKey: $(N8N_API_KEY)
```

## Test Results

All tests should pass:
```
Passed!  - Failed: 0, Passed: 35, Skipped: 0, Total: 35
```
