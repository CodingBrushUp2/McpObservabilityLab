using System.Diagnostics;
using ModelContextProtocol.Client;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(45));
var transport = new HttpClientTransport(new HttpClientTransportOptions
{
    Endpoint = new Uri("http://127.0.0.1:5080/mcp")
});
await using var client = await McpClient.CreateAsync(transport, cancellationToken: deadline.Token);

var tools = await client.ListToolsAsync(cancellationToken: deadline.Token);
var names = tools.Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
var scenarios = new[] { ("demo_ok", false), ("demo_slow", false), ("demo_error", true) };
var durations = new Dictionary<string, TimeSpan>();
// Warm up connection before measuring illustrative timings.
await client.CallToolAsync("demo_ok", cancellationToken: deadline.Token);
foreach (var (name, expectedError) in scenarios)
{
    if (!names.Contains(name))
        throw new InvalidOperationException($"Missing tool: {name}");
    var started = Stopwatch.GetTimestamp();
    var result = await client.CallToolAsync(name, cancellationToken: deadline.Token);
    var duration = Stopwatch.GetElapsedTime(started);
    durations.Add(name, duration);
    var actualError = result.IsError is true;
    Console.WriteLine($"{name}: error={actualError}, elapsed={duration.TotalMilliseconds:F0} ms");
    if (actualError != expectedError)
        throw new InvalidOperationException($"Unexpected outcome for {name}");
}
// Do not gate on wall-clock latency: scheduling noise can distort it.
Console.WriteLine($"Observed slow minus fast: {(durations["demo_slow"] - durations["demo_ok"]).TotalMilliseconds:F0} ms (illustrative)");
Console.WriteLine("MCP outcome smoke checks passed.");
