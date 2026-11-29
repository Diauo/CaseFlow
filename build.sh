#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
DOTNET="${DOTNET:-dotnet}"
export TMPDIR="${TMPDIR:-$HOME/.cache/CaseFlow}"
mkdir -p "$TMPDIR"
"$DOTNET" restore src/CaseFlow.Client --configfile NuGet.Config
"$DOTNET" restore tests/CaseFlow.Tests --configfile NuGet.Config
"$DOTNET" build src/CaseFlow.Client -c Release --no-restore --no-incremental
"$DOTNET" run --project tests/CaseFlow.Tests -c Release --no-restore
python3 tests/ui_contracts.py
python3 scripts/package.py
