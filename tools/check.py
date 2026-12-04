# /// script
# requires-python = ">=3.11"
# dependencies = []
# ///
"""The project's check (ADR-003): what every commit passes, and what CI runs.

    uv run tools/check.py                    # the check
    uv run tools/check.py --fix-whitespace   # repair what the white space step reports
    uv run tools/check.py --update-baseline  # after a listed file shrank: lower its entry

All steps run even when one fails, so one run shows everything to fix. Exit code 1 when a step failed.
"""
from __future__ import annotations

import argparse
import subprocess
import sys
from pathlib import Path

REPO = Path(__file__).resolve().parents[1]

# The ratchet comes from the shared CI workflows repository through uv, pinned to a commit, so
# a run needs the network only until uv has cached it.
RATCHET_COMMIT = "d882ea5f6681fc2729d9cd257b9eb30283b76ab2"  # its tag v1.0.21
RATCHET = ["uvx", "--from", f"git+https://github.com/JordanOlivet/ci-workflows@{RATCHET_COMMIT}", "ratchet"]
BASELINE = "ratchet-baseline.txt"
# The source files held to the 600-line threshold. The check and the update share this list:
# an update with a pathspec missing would drop the entries it no longer matches.
SOURCE_PATHSPECS = ["*.cs", "*.py", "*.ps1"]
# White space hygiene (no layout formatter) also covers the build and CI files.
WHITESPACE_PATHSPECS = [*SOURCE_PATHSPECS, "*.csproj", "*.props", "*.slnx", "*.json", "*.config", "*.yml", "*.toml"]
# Pinned: a newer ruff can add rules that fail the check.
RUFF = ["uvx", "ruff@0.17.6"]
# The tools' unit tests, with the dependency of the tool they test.
PYTEST = ["uvx", "--with", "dnfile==0.15.1", "pytest@8.3.4", "-q", "-p", "no:cacheprovider", "tools"]

STEPS: list[tuple[str, list[str]]] = [
    ("file sizes", [*RATCHET, "sizes", "--baseline", BASELINE, *SOURCE_PATHSPECS]),
    ("ADR numbers", [*RATCHET, "adr", "docs/adr"]),
    ("white space", [*RATCHET, "whitespace", *WHITESPACE_PATHSPECS]),
    ("roadmap", [*RATCHET, "roadmap", "docs/ROADMAP.md"]),
    ("Python analysis", [*RUFF, "check", "."]),
    ("Python tests", PYTEST),
    # The .NET analyzers run in the compilation, their warnings as errors (Directory.Build.props).
    ("C# build and analysis", ["dotnet", "build", "MelonBridge.slnx", "-c", "Release", "--nologo"]),
    # The unit and integration tests; the benchmark is run on demand (CLAUDE.md, "Hot paths").
    ("C# tests", ["dotnet", "test", "MelonBridge.slnx", "-c", "Release", "--no-build", "--nologo", "--filter", "Category!=Benchmark"]),
]


def passed(command: list[str]) -> bool:
    try:
        return subprocess.run(command, check=False, cwd=REPO).returncode == 0
    except OSError as error:
        # A tool that is not installed (uv, dotnet) fails its step; the other steps still run.
        print(f"check: cannot start {command[0]}: {error}", flush=True)
        return False


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--fix-whitespace", action="store_true", help="repair trailing white space, indentation tabs and missing final newlines")
    mode.add_argument("--update-baseline", action="store_true", help="lower and remove baseline entries; never adds or raises one")
    arguments = parser.parse_args()

    if arguments.fix_whitespace:
        return 0 if passed([*RATCHET, "whitespace", "--fix", *WHITESPACE_PATHSPECS]) else 1
    if arguments.update_baseline:
        return 0 if passed([*RATCHET, "sizes", "--baseline", BASELINE, "--update", *SOURCE_PATHSPECS]) else 1

    failed = []
    for name, command in STEPS:
        print(f"check: {name}...", flush=True)
        if not passed(command):
            failed.append(name)
            print(f"check: {name} FAILED", flush=True)
    if failed:
        print(f"check: {len(failed)} of {len(STEPS)} steps failed: {', '.join(failed)}")
        return 1
    print(f"check: {len(STEPS)} steps passed")
    return 0


if __name__ == "__main__":
    sys.exit(main())
