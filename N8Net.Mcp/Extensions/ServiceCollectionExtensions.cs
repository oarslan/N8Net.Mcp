using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using ModelContextProtocol;
using N8Net.Mcp.Models;
using N8Net.Mcp.Services;

namespace N8Net.Mcp.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddN8nServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {

        services.AddOptions<N8nConfiguration>()
            .Bind(configuration.GetSection("N8n"))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient("N8nAPI", (serviceProvider, client) =>
        {
            var n8nConfig = serviceProvider.GetRequiredService<IOptions<N8nConfiguration>>().Value;

            if (!string.IsNullOrEmpty(n8nConfig.ServiceUrl))
            {
                client.BaseAddress = new Uri(n8nConfig.ServiceUrl);
            }

            if (!string.IsNullOrEmpty(n8nConfig.ApiKey))
            {
                client.DefaultRequestHeaders.Add("X-N8N-API-KEY", n8nConfig.ApiKey);
            }
        });

        services.AddSingleton<IWorkflowBuilder, WorkflowBuilder>();

        services.AddSingleton<IN8nService, N8nService>();

        return services;
    }

    public static IServiceCollection AddMcpServices(this IServiceCollection services)
    {
        services.AddMcpServer()
            .WithStdioServerTransport()
            .WithToolsFromAssembly(typeof(N8nService).Assembly);

        return services;
    }
}