# Reading the dashboard

The example uses server-side counters and classic histograms. Do not interpret low-volume lab observations as production SLOs.

Completed calls by outcome:
```promql
sum by (tool, outcome) (lab_mcp_tool_calls_total)
```

P95 latency (seconds):
```promql
histogram_quantile(0.95, sum by (tool, le) (rate(lab_mcp_tool_duration_seconds_bucket[5m])))
```

Use multiple calls over time for meaningful rates. A first scrape can miss the initial counter increase. The cumulative count panel is better for the one-shot smoke test.

Failure percentage, excluding caller cancellation:
```promql
100 * (
  sum by (tool) (lab_mcp_tool_calls_total{outcome=~"error|tool_error"})
  or on (tool) (0 * sum by (tool) (lab_mcp_tool_calls_total{outcome!="cancelled"}))
) / sum by (tool) (lab_mcp_tool_calls_total{outcome!="cancelled"})
```

This is a cumulative lab ratio, not a rolling alert. Zero traffic can produce no data or NaN. For production, apply rate windows, minimum sample counts and tool-specific objectives.

Active executions:
```promql
sum by (tool) (lab_mcp_tool_active)
```

Short operations may finish before a scrape; the active gauge is not a count of all transient concurrency.

Use Tempo search to inspect a tool execution span. An error result should have tool.outcome=tool_error and error span status. This sample does not demonstrate distributed client-to-server trace propagation.
