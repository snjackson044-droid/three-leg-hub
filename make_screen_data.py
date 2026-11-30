#!/usr/bin/env python3
"""Build screen-data.json for the one-screen hub page.

Reads results.json (written by hub.py on every full run) and adds the
five things that cannot run here, shown honestly instead of hidden.
The page embeds this file as-is; it never runs a project itself.

Usage:
    python3 make_screen_data.py
"""

import json
from pathlib import Path

HUB_DIR = Path(__file__).resolve().parent

# The five that cannot run here. They get tiles too, marked honestly.
NOT_RUNNABLE = [
    {
        "name": "FoxMail (web)",
        "repo": "snjackson044-droid/FoxMail",
        "leg": "Web",
        "ok": None,
        "last_line": "",
        "detail": "Web app, needs a server",
        "seconds": 0,
    },
    {
        "name": "OmniFlow AI",
        "repo": "Snjackson025/AI",
        "leg": "Web",
        "ok": None,
        "last_line": "",
        "detail": "Web app, needs a server",
        "seconds": 0,
    },
    {
        "name": "CALL-VARS Audiovisual",
        "repo": "snjackson044-droid/CALL_Vars14Ai",
        "leg": "Desktop",
        "ok": None,
        "last_line": "",
        "detail": "Desktop app, needs Windows",
        "seconds": 0,
    },
    {
        "name": "IceCannon",
        "repo": "Snjackson025/IceCannon",
        "leg": "Set aside",
        "ok": None,
        "last_line": "",
        "detail": "Set aside",
        "seconds": 0,
    },
    {
        "name": "SOL notes",
        "repo": "Snjackson025/SOL-TriggerCognitionApp",
        "leg": "Notes",
        "ok": None,
        "last_line": "",
        "detail": "Notes folder, no code",
        "seconds": 0,
    },
]


def main() -> int:
    results = json.loads((HUB_DIR / "results.json").read_text(encoding="utf-8"))
    data = {
        "generated_at": results["generated_at"],
        "platform": results["platform"],
        "elapsed_seconds": results["elapsed_seconds"],
        "total": results["total"],
        "passing": results["passing"],
        "projects": results["projects"],
        "not_runnable": NOT_RUNNABLE,
    }
    out = HUB_DIR / "screen-data.json"
    out.write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")
    print(f"wrote {out}: {data['passing']} of {data['total']} passing, "
          f"{len(NOT_RUNNABLE)} not runnable")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
