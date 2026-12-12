using Lab.Server;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<DemoTools>();
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("mcp-lab"))
    .WithMetrics(metrics => metrics
        .AddMeter(ToolTelemetry.Name)
        .AddView("lab.mcp.tool.duration",
            new ExplicitBucketHistogramConfiguration
            {
                Boundaries = [0.01, 0.05, 0.1, 0.25, 0.5, 1, 2, 5]
            })
        .AddOtlpExporter())
    .WithTracing(tracing => tracing
        .AddSource(ToolTelemetry.Name)
        .AddOtlpExporter());

var app = builder.Build();
app.MapGet("/health", () => Results.Ok("ready"));
app.MapMcp("/mcp");
app.Run();
