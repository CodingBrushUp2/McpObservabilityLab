"""Check synthetic cumulative metrics from a fresh running lab."""
import json
import time
from urllib.parse import urlencode
from urllib.request import urlopen

BASE = "http://127.0.0.1:9090/api/v1/query"
EXPECTED = {"demo_ok": "success", "demo_slow": "success", "demo_error": "tool_error"}

def query(expression):
    with urlopen(BASE + "?" + urlencode({"query": expression}), timeout=5) as response:
        payload = json.load(response)
    if payload["status"] != "success":
        raise RuntimeError("Prometheus query failed")
    return payload["data"]["result"]

def main():
    deadline = time.monotonic() + 60
    while time.monotonic() < deadline:
        try:
            rows = query("sum by (tool, outcome) (lab_mcp_tool_calls_total)")
            observed = {(row["metric"]["tool"], row["metric"]["outcome"]):
                        float(row["value"][1]) for row in rows}
            if all(observed.get((tool, outcome), 0) >= 1
                   for tool, outcome in EXPECTED.items()):
                print("Expected synthetic MCP outcome counters are present.")
                return
        except (OSError, RuntimeError) as error:
            print("Waiting for Prometheus:", error)
        time.sleep(2)
    raise SystemExit("Expected counters not found; run the MCP client and inspect the collector.")

if __name__ == "__main__":
    main()
