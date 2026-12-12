using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using System.Reflection;
using System.Text.Json;
#if WINDOWS_APIS && !AOT_SAFE
using System.Text.Json.Serialization.Metadata;
#endif
using WinSysMcp.Serialization;
using WinSysMcp.Tools;

// Only start the server when running as the entry assembly. This prevents the
// Program's top-level startup from executing during unit tests or when the
// assembly is referenced by other projects.
if (Assembly.GetEntryAssembly() == Assembly.GetExecutingAssembly())
{
    var builder = Host.CreateApplicationBuilder(args);

    // Configure logging to stderr to avoid interfering with MCP stdio transport
    builder.Logging.AddConsole(options =>
    {
        options.LogToStandardErrorThreshold = LogLevel.Trace;
    });

    var toolJsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
    toolJsonOptions.TypeInfoResolverChain.Insert(0, WinSysMcpToolJsonContext.Default);
#if WINDOWS_APIS && !AOT_SAFE
    // WMI tools return anonymous types the source-generated context cannot describe,
    // so JIT builds fall back to reflection-based metadata for them.
#pragma warning disable IL2026, IL3050
    toolJsonOptions.TypeInfoResolverChain.Add(new DefaultJsonTypeInfoResolver());
#pragma warning restore IL2026, IL3050
#endif

    var mcp = builder.Services
        .AddMcpServer()
        .WithStdioServerTransport()
        .WithTools<DiskTools>(toolJsonOptions)
        .WithTools<EventLogTools>(toolJsonOptions)
        .WithTools<FileTools>(toolJsonOptions)
        .WithTools<NetworkAdvancedTools>(toolJsonOptions)
        .WithTools<NetworkTools>(toolJsonOptions)
        .WithTools<PerformanceTools>(toolJsonOptions)
        .WithTools<ProcessTools>(toolJsonOptions)
        .WithTools<ServiceTools>(toolJsonOptions)
        .WithTools<SoftwareTools>(toolJsonOptions)
        .WithTools<SystemTools>(toolJsonOptions)
        .WithTools<TaskSchedulerTools>(toolJsonOptions);

#if WINDOWS_APIS
    mcp = mcp.WithTools<RegistryTools>(toolJsonOptions);
#if !AOT_SAFE
    mcp = mcp
        .WithTools<PowerTools>(toolJsonOptions)
        .WithTools<SecurityTools>(toolJsonOptions)
        .WithTools<ReliabilityTools>(toolJsonOptions)
        .WithTools<WmiTools>(toolJsonOptions);
#endif
#endif

    _ = mcp;

    var app = builder.Build();
    await app.RunAsync();
}
