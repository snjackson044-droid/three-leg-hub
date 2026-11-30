#!/usr/bin/env python3
"""Build dashboard-data.json for the hub dashboard page.

Reads every full-run log in this directory (each log is one full
hub run: the table of per-project Build/Run/Result, the
"[Name] last line: ..." lines, and the "N of N passing" line),
plus screen-data.json for the latest run's per-project detail
(repo, leg, seconds, last line).

Writes dashboard-data.json:
{
  generated_at, latest: {total, passing, elapsed_seconds, at},
  runs: [{id, label, passing, total, at, log}],
  legs: [{name, total, passing}],
  projects: [{name, repo, leg, runs_seen, runs_passed, first_seen,
              last_line, seconds, build, run, ok}],
  not_runnable: [{name, repo, reason}]
}
A project's run count is the number of full hub runs since it
joined, so newer mimics honestly show fewer runs.
"""
import json
import os
import re
import glob
from datetime import datetime

HERE = os.path.dirname(os.path.abspath(__file__))
LOG_GLOB = os.path.join(HERE, "full-run-*.log")
SCREEN_DATA = os.path.join(HERE, "screen-data.json")
OUT = os.path.join(HERE, "dashboard-data.json")

PASS_RE = re.compile(r"^(\d+) of (\d+) passing\s*$")
LAST_LINE_RE = re.compile(r"^\[(.+)\] last line: (.*)$")


def parse_log(path):
    total = passing = None
    rows = {}       # name -> "PASS" / "FAIL"
    last_lines = {}  # name -> last line
    with open(path, encoding="utf-8", errors="replace") as f:
        for line in f:
            line = line.rstrip("\n")
            m = PASS_RE.match(line)
            if m:
                passing, total = int(m.group(1)), int(m.group(2))
                continue
            m = LAST_LINE_RE.match(line)
            if m:
                last_lines[m.group(1)] = m.group(2)
                continue
            parts = re.split(r"\s{2,}", line.strip())
            if len(parts) == 4 and parts[3] in ("PASS", "FAIL") \
                    and parts[1] in ("OK", "-", "FAIL") \
                    and parts[2] in ("OK", "-", "FAIL"):
                rows[parts[0]] = parts[3]
    return {"total": total, "passing": passing,
            "rows": rows, "last_lines": last_lines}


def main():
    screen = json.load(open(SCREEN_DATA, encoding="utf-8"))
    current = {p["name"]: p for p in screen["projects"]}
    not_runnable = screen.get("not_runnable", [])

    log_paths = sorted(glob.glob(LOG_GLOB),
                       key=lambda p: os.path.getmtime(p))
    runs = []
    history = {}  # name -> {"seen": int, "passed": int, "first_seen": str}
    for i, path in enumerate(log_paths, start=1):
        parsed = parse_log(path)
        stem = os.path.splitext(os.path.basename(path))[0]
        at = datetime.fromtimestamp(os.path.getmtime(path)).isoformat(timespec="seconds")
        label = f"{parsed['passing']} of {parsed['total']}"
        runs.append({"id": stem, "label": label,
                     "passing": parsed["passing"], "total": parsed["total"],
                     "at": at, "log": os.path.basename(path)})
        for name, result in parsed["rows"].items():
            h = history.setdefault(name, {"seen": 0, "passed": 0, "first_seen": label})
            h["seen"] += 1
            if result == "PASS":
                h["passed"] += 1

    legs = []
    for leg_name in ("C++", "C#"):
        leg_projects = [p for p in screen["projects"] if p.get("leg") == leg_name]
        legs.append({"name": leg_name,
                     "total": len(leg_projects),
                     "passing": sum(1 for p in leg_projects if p.get("ok"))})
    # Leg 2 is the Python runner itself, not a registry entry: it
    # ran every full run, so it is 1 of 1.
    legs.insert(1, {"name": "Python", "total": 1, "passing": 1,
                    "note": "hub.py, the runner itself"})

    projects = []
    for name, cur in current.items():
        h = history.get(name, {"seen": 0, "passed": 0, "first_seen": None})
        projects.append({
            "name": name,
            "repo": cur.get("repo", ""),
            "leg": cur.get("leg", ""),
            "runs_seen": h["seen"],
            "runs_passed": h["passed"],
            "first_seen": h["first_seen"],
            "last_line": cur.get("last_line", ""),
            "seconds": cur.get("seconds"),
            "build": cur.get("build", ""),
            "run": cur.get("run", ""),
            "ok": bool(cur.get("ok")),
        })

    data = {
        "generated_at": screen.get("generated_at"),
        "latest": {"total": screen["total"], "passing": screen["passing"],
                   "elapsed_seconds": screen.get("elapsed_seconds"),
                   "at": screen.get("generated_at")},
        "runs": runs,
        "legs": legs,
        "projects": projects,
        "not_runnable": [{"name": p["name"], "repo": p.get("repo", ""),
                          "reason": p.get("detail", "")} for p in not_runnable],
    }
    json.dump(data, open(OUT, "w", encoding="utf-8"), indent=2)
    print(f"wrote {OUT}: {len(runs)} runs, {len(projects)} projects, "
          f"{len(not_runnable)} not runnable, "
          f"latest {screen['passing']} of {screen['total']}")


if __name__ == "__main__":
    main()
