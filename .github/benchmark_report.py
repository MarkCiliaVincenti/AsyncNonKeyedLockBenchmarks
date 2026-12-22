import json
import os
from html import escape
from pathlib import Path
from urllib.parse import parse_qs

reports = Path("reports")
groups = {}
methods = {"AsyncNonKeyedLock", "AsyncEx", "AsyncUtilities", "NeoSmart", "ProtoPromise"}

for path in reports.glob("*/*-report-full-compressed.json"):
    rows = json.loads(path.read_bytes())["Benchmarks"]
    if len(rows) != len(methods) or {row["Method"] for row in rows} != methods:
        raise SystemExit(f"Missing or duplicate benchmarks in {path}")
    if len({row["Parameters"] for row in rows}) != 1:
        raise SystemExit(f"Mixed workloads in {path}")
    params = parse_qs(rows[0]["Parameters"])
    operations, workers = map(int, params["Setting"][0].strip("()").split(","))
    workload = (operations, workers, int(params["GuidReversals"][0]))
    if workload in groups:
        raise SystemExit(f"Duplicate workload in {path}")
    for row in rows:
        if not row.get("Statistics") or row["Statistics"]["Mean"] <= 0:
            raise SystemExit(f"Missing timing for {row['FullName']}")
    groups[workload] = rows

expected = {(ops, workers, n) for ops, workers in [(200, 100), (200, 10000), (10000, 100)]
            for n in [0, 1, 5]}
if groups.keys() != expected:
    raise SystemExit(f"Unexpected or missing workloads: {groups.keys() ^ expected}")

benchmarks = [row for key in sorted(groups) for row in groups[key]]
Path("combined.json").write_text(json.dumps({"Benchmarks": benchmarks}), encoding="utf-8")

repo = f"https://github.com/{os.environ['GITHUB_REPOSITORY']}"
sha = os.environ["GITHUB_SHA"]
run = os.environ["GITHUB_RUN_ID"]
page = [f"""<!doctype html>
<html lang="en">
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>AsyncNonKeyedLocker benchmarks</title>
<style>
body {{ font: 1rem/1.5 system-ui, sans-serif; color: #17283e; background: #f3f6fa;
       max-width: 62rem; margin: auto; padding: 1rem; }}
a {{ color: #075dab; }}
h1 {{ font-size: clamp(1.35rem, 4vw, 2rem); margin-bottom: .3rem; }}
h2 {{ font-size: 1.1rem; margin: 0; }}
section {{ margin: 1.5rem 0; padding: 1rem; background: white; border-radius: .6rem; }}
div {{ overflow-x: auto; }}
table {{ width: 100%; border-collapse: collapse; font-variant-numeric: tabular-nums; }}
th, td {{ text-align: right; padding: .55rem; white-space: nowrap; border-bottom: 1px solid #dae2eb; }}
th:first-child {{ text-align: left; }}
tbody tr:first-child {{ background: #dcf6ec; }}
</style>
<h1>AsyncNonKeyedLocker benchmarks</h1>
Latest complete run &middot; <a href="{repo}/commit/{sha}">{sha[:8]}</a> &middot;
<a href="{repo}/actions/runs/{run}">Run and reports</a> &middot;
<a href="./dev/bench/">History</a> &middot; <a href="{repo}">Source</a>
<p>All workers share one lock. Mean time and managed allocations cover the entire workload.
Each table highlights the fastest mean. Compare implementations within the same table.</p>
"""]

for (operations, workers, reversals), rows in sorted(groups.items()):
    page.append(f"""<section>
<h2>{workers:,} workers &times; {operations:,} acquisitions each</h2>
<p>{workers * operations:,} total acquisitions &middot; {reversals} GUID reversal{'s' if reversals != 1 else ''} per acquisition</p>
<div><table>
<thead><tr><th>Implementation</th><th>Mean (ms)</th><th>Std. dev. (ms)</th><th>Allocated (MiB)</th></tr></thead>
<tbody>""")
    for row in sorted(rows, key=lambda r: r["Statistics"]["Mean"]):
        stats = row["Statistics"]
        allocated = row["Memory"]["BytesAllocatedPerOperation"]
        page.append(f"""<tr><th scope="row">{escape(row["MethodTitle"])}</th>
<td>{stats["Mean"] / 1e6:,.2f}</td><td>{stats["StandardDeviation"] / 1e6:,.2f}</td>
<td>{allocated / 2**20:,.2f}</td></tr>""")
    page.append("</tbody></table></div></section>")

page.append("</html>")
(reports / "index.html").write_text("\n".join(page), encoding="utf-8")
