using System.ComponentModel;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Lab.Server;

[McpServerToolType]
public sealed class DemoTools(ILogger<DemoTools> logger)
{
    [McpServerTool(Name = "demo_ok"), Description("Return a synthetic successful result.")]
    public Task<CallToolResult> Ok(CancellationToken ct) =>
        RunAsync("demo_ok", 30, false, ct);

    [McpServerTool(Name = "demo_slow"), Description("Return a synthetic result after a fixed delay.")]
    public Task<CallToolResult> Slow(CancellationToken ct) =>
        RunAsync("demo_slow", 750, false, ct);

    [McpServerTool(Name = "demo_error"), Description("Return a synthetic MCP tool error.")]
    public Task<CallToolResult> Error(CancellationToken ct) =>
        RunAsync("demo_error", 50, true, ct);

    private Task<CallToolResult> RunAsync(string tool, int delay, bool error, CancellationToken ct) =>
        ToolTelemetry.ExecuteAsync(tool, async token =>
        {
            await Task.Delay(delay, token);
            return new CallToolResult
            {
                IsError = error,
                Content = [new TextContentBlock
                {
                    Text = error ? "Synthetic tool failure" : "Synthetic result"
                }]
            };
        }, logger, ct);
}
