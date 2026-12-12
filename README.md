# MCP Observability Lab

A small, local-only .NET 10 example of monitoring MCP tool executions with OpenTelemetry, Prometheus, Grafana and Tempo.

The lab demonstrates one problem: a successful HTTP response can contain an MCP tool error, and slow tool calls are not necessarily model latency.

All data and delays are synthetic. No LLM, API key, external business service, or production data is required. This is an educational example, not a production reference architecture.

## Quick start

Requirements: Docker with Compose v2 and the .NET 10 SDK.

```sh
docker compose up -d --build
dotnet run --project src/Lab.Client
```

The client performs actual MCP calls against the local server. It exits nonzero if the expected tool outcomes do not match. If the stack is still starting, rerun the client once the server is ready at http://127.0.0.1:5080/health.

Open Grafana at http://127.0.0.1:3000 (local lab login: admin / admin). Select **MCP Tool Executions**. Allow at least 30 seconds for metric export and scraping; run the client again if needed. Prometheus is available at http://127.0.0.1:9090. In Grafana Explore, select Tempo and search for service `mcp-lab` or paste a trace ID printed in the server logs.

```sh
docker compose logs server
docker compose down
```

## What to look for

| Tool | Expected outcome | Synthetic behavior |
|---|---|---|
| demo_ok | success | Short delay |
| demo_slow | success | Longer delay |
| demo_error | tool_error | Returns an MCP result with IsError=true |

A tool error is not automatically an HTTP error. The client prints the observed timing difference without making wall-clock latency a test gate. The duration is not a benchmark.

## Architecture

```text
Local MCP client -> .NET MCP server
                        | OTLP metrics + traces
                  OpenTelemetry Collector
                     |              |
                 Prometheus       Tempo
                     +------ Grafana
```

Prometheus scrapes the Collector's exporter. The lab records server-side tool executions, not protocol failures or client-side transport failures. Logs stay local (Docker stdout); no separate log backend is included.

## Metrics

- lab_mcp_tool_calls_total: completed executions by registered tool and outcome.
- lab_mcp_tool_duration_seconds_bucket: classic histogram by tool and outcome.
- lab_mcp_tool_active: approximate current active executions (exported periodically).

See [queries](docs/queries.md) for dashboard formulas and interpretation. Metric names assume the Collector's default Prometheus translation. Run [the telemetry check](scripts/check_metrics.py) after the client to verify exported counters (Python 3 standard library only):

```sh
python3 scripts/check_metrics.py
```

This checks cumulative samples in a fresh local stack; it is not a load test or a CI gate.

## Scope and safety

Only fixed synthetic tool names and predefined outcomes are recorded. No tool arguments, response content, tokens, customer data or internal endpoints are collected. Host ports bind to loopback; the demonstration has no production authentication or TLS. Do not expose it publicly. Stop it after use.

The example deliberately omits model orchestration, real dependencies, enterprise scheduling, security integrations and production alerting. Review package and container updates before reuse.

## Status

Initial educational implementation. Build, smoke tests and Docker integration must be verified locally before treating the sample as tested.

Further reading: [MCP tool latency engineering note](https://www.alihaghighi.pro/blog/mcp-tool-latency-debugging).
