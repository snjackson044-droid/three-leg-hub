#!/usr/bin/env python3
"""Three-leg hub runner (leg 2: Python).

Reads projects.json, builds each registered project, runs it,
checks its output, and prints one dashboard table for all of them.

Usage:
    python3 hub.py                # build + run everything in the registry
    python3 hub.py --list         # show registered projects
    python3 hub.py --project NAME # only run one project
    python3 hub.py --no-build     # run without rebuilding

A project is PASS when it exits with code 0 AND its expected output
line appears. The registry is the contract every leg shares: a C# leg
plugs in the same way, as another entry with its own build/run commands.

Registry fields per project:
    name, repo, source_dir          — identity and where the code lives
    build: {linux, windows}         — commands, or null to skip building
                                      (a string, or a list run in order)
    run: {linux, windows}           — command that runs the program
    args: [..]                      — extra flags for the run command
    stdin: "..."                    — text typed for the program; "" means
                                      input closes at once (EOF)
    expected_output: "..."          — a line that must appear ("" = any)
    timeout_seconds: N              — how long the run may take
    setup_files: ["file", ...]      — empty files created in the run folder
                                      first (for programs that need one)
    run_in: "work" | "source"       — run folder (default) or the project
                                      folder itself (for Node tests)
Placeholders in build/run commands: {out} = built program,
{src} = project folder.
"""

import json
import os
import shlex
import shutil
import signal
import subprocess
import sys
import threading
import time
from datetime import datetime
from pathlib import Path

# The C# toolchain lives in ~/.dotnet (installed by the dotnet-install
# script). If dotnet is not on PATH yet, point at it so C# projects build.
if shutil.which("dotnet") is None:
    dotnet_home = Path.home() / ".dotnet"
    if (dotnet_home / "dotnet").exists():
        os.environ["PATH"] = str(dotnet_home) + os.pathsep + os.environ["PATH"]

HUB_DIR = Path(__file__).resolve().parent
REGISTRY = HUB_DIR / "projects.json"
BUILD_DIR = HUB_DIR / "build"
RUNS_DIR = HUB_DIR / "runs"
BUILD_TIMEOUT = 300  # seconds; building is the slow part
OUTPUT_CAP = 256 * 1024  # keep only the last 256 KB of a program's output


def platform_key() -> str:
    if sys.platform.startswith("win"):
        return "windows"
    return "linux"


def slug(name: str) -> str:
    keep = []
    for ch in name.lower():
        if ch.isalnum():
            keep.append(ch)
        elif keep and keep[-1] != "-":
            keep.append("-")
    return "".join(keep).strip("-")


def load_registry() -> list:
    with open(REGISTRY, "r", encoding="utf-8") as f:
        data = json.load(f)
    return data["projects"]


def run_capped(cmd, cwd, timeout, input_text=""):
    """Run one command, feeding it text, keeping only the tail of output.

    Some programs, when they run out of input, loop forever printing the
    same lines — one wrote 500 MB in 5 seconds once. The cap means a
    runaway program can never fill the machine's memory, and the timeout
    stops it. Returns (returncode, output, timed_out).
    """
    proc = subprocess.Popen(
        cmd, stdin=subprocess.PIPE, stdout=subprocess.PIPE,
        stderr=subprocess.STDOUT, cwd=str(cwd),
        start_new_session=not sys.platform.startswith("win"))
    bucket = bytearray()
    lock = threading.Lock()

    def drain(stream):
        while True:
            chunk = stream.read(65536)
            if not chunk:
                break
            with lock:
                bucket.extend(chunk)
                if len(bucket) > OUTPUT_CAP:
                    del bucket[:len(bucket) - OUTPUT_CAP]

    reader = threading.Thread(target=drain, args=(proc.stdout,), daemon=True)
    reader.start()
    try:
        proc.stdin.write(input_text.encode("utf-8"))
        proc.stdin.close()
    except (BrokenPipeError, OSError):
        pass
    try:
        returncode = proc.wait(timeout=timeout)
        timed_out = False
    except subprocess.TimeoutExpired:
        try:
            os.killpg(proc.pid, signal.SIGKILL)
        except (AttributeError, OSError):
            proc.kill()
        proc.wait()
        timed_out = True
        returncode = -1
    reader.join(timeout=2)
    with lock:
        output = bytes(bucket).decode("utf-8", "replace")
    return returncode, output, timed_out


def split(cmd: str):
    # On Windows, backslashes in paths must survive splitting.
    return shlex.split(cmd, posix=not sys.platform.startswith("win"))


def check_project(project: dict, build: bool) -> dict:
    """Build (unless skipped) and run one project, return its result."""
    name = project["name"]
    plat = platform_key()
    source_dir = Path(project["source_dir"])
    out = BUILD_DIR / slug(name)
    result = {"name": name, "build": "-", "run": "-", "ok": False, "detail": ""}

    if not source_dir.is_dir():
        result["detail"] = f"source folder not found: {source_dir}"
        return result

    build_cmd = project.get("build") or {}
    if isinstance(build_cmd, dict):
        build_cmd = build_cmd.get(plat)
    run_cmd = project["run"].get(plat)
    if not run_cmd:
        result["detail"] = f"no {plat} run command in registry"
        return result

    BUILD_DIR.mkdir(parents=True, exist_ok=True)

    def fill(text: str) -> str:
        return text.replace("{out}", str(out)).replace("{src}", str(source_dir))

    if build and build_cmd:
        steps = build_cmd if isinstance(build_cmd, list) else [build_cmd]
        for step in steps:
            code, output, _ = run_capped(split(fill(step)), source_dir,
                                         BUILD_TIMEOUT)
            if code != 0:
                result["build"] = "FAIL"
                tail = "\n".join(output.strip().splitlines()[-5:])
                result["detail"] = f"build failed (exit {code}):\n{tail}"
                return result
        result["build"] = "OK"

    run_dir = (RUNS_DIR / slug(name) if project.get("run_in", "work") == "work"
               else source_dir)
    run_dir.mkdir(parents=True, exist_ok=True)
    for filename in project.get("setup_files", []):
        path = run_dir / filename
        if not path.exists():
            path.touch()
    argv = split(fill(run_cmd)) + [str(a) for a in project.get("args", [])]
    timeout = int(project.get("timeout_seconds", 30))
    code, output, timed_out = run_capped(
        argv, run_dir, timeout, project.get("stdin", ""))
    expected = project.get("expected_output", "")
    if timed_out:
        result["run"] = "TIMEOUT"
        result["detail"] = f"still running after {timeout}s"
        return result
    if code != 0:
        result["run"] = f"FAIL (exit {code})"
        tail = "\n".join(output.strip().splitlines()[-5:])
        result["detail"] = tail
        return result
    result["run"] = "OK"
    if expected and expected not in output:
        result["detail"] = f"ran, but expected line missing: {expected!r}"
        return result
    result["ok"] = True
    result["detail"] = output.strip().splitlines()[-1] if output.strip() else ""
    return result


def leg_of(name: str) -> str:
    # The C# mimics carry "(C#)" in their name; the Leg3 starter is
    # the C# leg's first program. Everything else is a C++ original.
    if name == "Leg3" or "(C#)" in name:
        return "C#"
    return "C++"


def write_results(results: list, projects: list, elapsed: float) -> None:
    """Write results.json for the one-screen hub page.

    The page never runs the projects itself — it shows what this run
    proved. Only a full run writes the file, so a single-project run
    never clobbers the whole picture.
    """
    entries = []
    for result, project in zip(results, projects):
        entries.append({
            "name": result["name"],
            "repo": project.get("repo", ""),
            "leg": leg_of(result["name"]),
            "build": result["build"],
            "run": result["run"],
            "ok": result["ok"],
            "last_line": result["detail"] if result["ok"] else "",
            "detail": result["detail"] if not result["ok"] else "",
            "seconds": round(result.get("seconds", 0.0), 1),
        })
    data = {
        "generated_at": datetime.now().astimezone().isoformat(timespec="seconds"),
        "platform": platform_key(),
        "elapsed_seconds": round(elapsed, 1),
        "total": len(results),
        "passing": sum(1 for r in results if r["ok"]),
        "projects": entries,
    }
    with open(HUB_DIR / "results.json", "w", encoding="utf-8") as f:
        json.dump(data, f, indent=2)
        f.write("\n")


def dashboard(results: list) -> None:
    print()
    print("THREE-LEG HUB — one screen")
    print(f"{'Project':<32}{'Build':<10}{'Run':<16}{'Result':<8}")
    print("-" * 66)
    for r in results:
        print(f"{r['name']:<32}{r['build']:<10}{r['run']:<16}{'PASS' if r['ok'] else 'FAIL':<8}")
    print("-" * 66)
    passed = sum(1 for r in results if r["ok"])
    print(f"{passed} of {len(results)} passing")
    for r in results:
        if not r["ok"]:
            print(f"\n[{r['name']}] {r['detail']}")
        elif r["detail"]:
            print(f"[{r['name']}] last line: {r['detail']}")
    print()


def main(argv: list) -> int:
    projects = load_registry()
    if "--list" in argv:
        print("Registered projects:")
        for p in projects:
            print(f"  - {p['name']}  ({p['repo']})")
        return 0

    if "--project" in argv:
        only = argv[argv.index("--project") + 1]
        projects = [p for p in projects if p["name"] == only]
        if not projects:
            print(f"No project named {only!r} in the registry.")
            return 1

    build = "--no-build" not in argv
    started = time.monotonic()
    results = []
    for p in projects:
        t0 = time.monotonic()
        result = check_project(p, build)
        result["seconds"] = time.monotonic() - t0
        results.append(result)
    elapsed = time.monotonic() - started
    dashboard(results)
    if "--project" not in argv:
        write_results(results, projects, elapsed)
    return 0 if all(r["ok"] for r in results) else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
