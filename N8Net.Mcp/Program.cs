using Microsoft.Extensions.Options;
using N8Net.Mcp.Extensions;

try
{
    var builder = Host.CreateApplicationBuilder(args);

    builder.ConfigureHostOptions();

    builder.ConfigureMcpLogging();

    builder.Services.AddN8nServices(builder.Configuration);

    builder.Services.AddMcpServices();

    var app = builder.Build();

    await app.RunAsync();

    return 0;
}
catch (OptionsValidationException ex)
{
    Console.Error.WriteLine($"Configuration validation failed: {ex.Message}");
    return 1;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Application failed to start: {ex.Message}");
    return 1;
}


