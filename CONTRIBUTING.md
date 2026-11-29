# Development notes

Public mirror of the CaseFlow source. Player-facing documentation lives in
[README.md](README.md); this file covers the parts only a contributor needs.

## Layout

```
src/Shared/            schema, storage, matching, batch gating — no Unity types
src/CaseFlow.Client/   BepInEx plugin: native UI, patches, quick-stack pipeline
src/CaseFlow.Server/   optional SPT server mod; stores configuration only
tests/CaseFlow.Tests/  .NET unit tests (net10.0)
tests/*.py             source contracts — static checks over the C# tree
scripts/package.py     deterministic release archives
build.sh               build + tests + package (never deploys)
build-client.cmd       Windows client-only build
```

The frozen files under `src/Shared/` and `src/CaseFlow.Server/` are the parts
that must not drift: they carry persistence authority, the transaction
pipeline and the batch safety gate.

## Build

```
DOTNET=/path/to/dotnet bash build.sh
```

Client targets `netstandard2.1`; tests and the optional server target
`net10.0` and therefore need .NET SDK 10. On Windows, `build-client.cmd`
builds only the client, which is enough for UI work.

Reference assemblies are **not** in this repository. Put legally obtained
SPT 4.1.6 assemblies in `refs/client/` before building (see README).
`NuGet.Config` clears remote sources, so the pinned server dependencies must
already be in the local NuGet cache.

## Source contracts

`tests/*.py` are static assertions over the source tree: which APIs are
called, which files may not change, which strings are player-visible. They
are not Unity tests and they do not prove runtime behaviour.

```
python3 tests/ui_contracts.py     # the UI contract suite
python3 tests/combined_stack_contracts.py
```

Several contracts compare the tree against a frozen baseline commit. Those
baselines are internal development checkpoints and are **not** published
here, so on a fresh clone those specific checks print `SKIP` instead of a
verdict. A `SKIP` means "not verified", never "passed" — do not read it as
green. Everything else runs normally.

## Freeze guards

`tests/_freeze.py` compares a file against a baseline commit after collapsing
localization wrappers (`Loc.T` / `Loc.Bi`) and version metadata, so translating
a string does not trip a guard while a real logic edit still does. Keep it that
way: a guard that fails on translations gets deleted, and a guard that passes
everything protects nothing.

## No in-raid code

The plugin is lobby/stash only. It runs through the game's own inventory
operations and verifies the resulting quantity change; it never writes item
parent data directly and never re-implements a transaction.
