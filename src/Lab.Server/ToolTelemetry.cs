using System.Diagnostics;
using System.Diagnostics.Metrics;
using ModelContextProtocol.Protocol;

namespace Lab.Server;

internal static class ToolTelemetry
{
    internal const string Name = "Lab.Mcp";
    private static readonly ActivitySource Source = new(Name);
    private static readonly Meter Meter = new(Name);
    private static readonly Counter<long> Calls =
        Meter.CreateCounter<long>("lab.mcp.tool.calls");
    private static readonly Histogram<double> Duration =
        Meter.CreateHistogram<double>("lab.mcp.tool.duration", "s");
    private static readonly UpDownCounter<long> Active =
        Meter.CreateUpDownCounter<long>("lab.mcp.tool.active");

    internal static async Task<CallToolResult> ExecuteAsync(
        string tool, Func<CancellationToken, Task<CallToolResult>> operation,
        ILogger logger, CancellationToken ct)
    {
        using var span = Source.StartActivity("mcp.tool.execute");
        span?.SetTag("tool.name", tool);
        var started = Stopwatch.GetTimestamp();
        var outcome = "error";
        var toolTag = new KeyValuePair<string, object?>("tool", tool);
        Active.Add(1, toolTag);
        try
        {
            var result = await operation(ct);
            outcome = result.IsError is true ? "tool_error" : "success";
            return result;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            outcome = "cancelled";
            throw;
        }
        finally
        {
            var elapsed = Stopwatch.GetElapsedTime(started).TotalSeconds;
            var tags = new TagList { { "tool", tool }, { "outcome", outcome } };
            Calls.Add(1, tags);
            Duration.Record(elapsed, tags);
            Active.Add(-1, toolTag);
            span?.SetTag("tool.outcome", outcome);
            if (outcome is "error" or "tool_error")
                span?.SetStatus(ActivityStatusCode.Error);
            logger.LogInformation("Tool {Tool} outcome {Outcome} trace {TraceId}",
                tool, outcome, span?.TraceId.ToString());
        }
    }
}
