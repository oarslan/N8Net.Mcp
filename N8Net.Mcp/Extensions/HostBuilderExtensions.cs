using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;

namespace N8Net.Mcp.Extensions;

public static class HostBuilderExtensions
{
    public static IHostApplicationBuilder ConfigureMcpLogging(this IHostApplicationBuilder builder)
    {
        
        builder.Logging.ClearProviders();

        var logPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".n8net",
            "logs",
            "n8net-.log"
        );

        var logDir = Path.GetDirectoryName(logPath);
        if (!string.IsNullOrEmpty(logDir) && !Directory.Exists(logDir))
        {
            Directory.CreateDirectory(logDir);
        }

        var minLogLevel = builder.Environment.IsDevelopment()
            ? LogEventLevel.Debug
            : LogEventLevel.Information;

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Is(minLogLevel)
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.File(
                logPath,
                rollingInterval: RollingInterval.Day,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}",
                retainedFileCountLimit: 7)  // Keep last 7 days
            .CreateLogger();

        builder.Logging.AddSerilog(Log.Logger);

        return builder;
    }

    public static IHostApplicationBuilder ConfigureHostOptions(this IHostApplicationBuilder builder)
    {
        builder.Services.Configure<HostOptions>(options =>
        {
            options.ShutdownTimeout = TimeSpan.FromSeconds(30);
        });

        return builder;
    }
}