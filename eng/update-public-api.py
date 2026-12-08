#!/usr/bin/env python3
"""Sync src/*/PublicAPI.Unshipped.txt with the code.

Builds each project, adds the symbols reported as undeclared (RS0016) and removes the
declared symbols that no longer exist (RS0017). Review the resulting diff: it is the
public API change.

Usage: python3 -I eng/update-public-api.py
"""
import pathlib, re, subprocess, sys

root = pathlib.Path(__file__).resolve().parent.parent
for unshipped in sorted(root.glob("src/*/PublicAPI.Unshipped.txt")):
    project = next(unshipped.parent.glob("*.csproj"))
    log = subprocess.run(
        ["dotnet", "build", str(project), "-c", "Release", "--no-incremental", "-p:TreatWarningsAsErrors=false"],
        capture_output=True, text=True).stdout
    added = set(re.findall(r"RS0016: Symbol '(.+?)' is not part of the declared public API", log))
    removed = set(re.findall(r"RS0017: Symbol '(.+?)' is part of the declared API, but is either not public or could not be found", log))
    lines = [l for l in unshipped.read_text().splitlines() if l.strip()]
    header = [l for l in lines if l.startswith("#")]
    body = sorted((set(l for l in lines if not l.startswith("#")) - removed) | added)
    unshipped.write_text("\n".join(header + body) + "\n")
    print(f"{unshipped.relative_to(root)}: +{len(added)} -{len(removed)}")
sys.exit(0)
