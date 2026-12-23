# CaseFlow — Quick Stack to Cases

Learn what belongs in each stash case, then gather every matching loose item into it with one click.

**Version 2.0.0** · SPT 5.0.x (BepInEx 6 / IL2CPP) · Client-side BepInEx plugin · MIT

CaseFlow watches what you drag into a container and remembers it as a whitelist entry for **that specific container instance**. Press the button (or `Left Ctrl+K`) and it moves matching loose items from your stash into the containers you enabled. Ammunition merges, and every quantity is verified against the game's own inventory transactions before it is counted.

The interface is a clone of Tarkov's own container window and buttons — same frame, same fonts, same hover behaviour — so it does not look bolted on. Player-facing text follows the game language: Chinese by default, English selectable in the F12 configuration window.

## Features

- **Quick Stack** — a native-styled button directly above the original sort button, plus `Left Ctrl+K`. It only gathers; it never triggers or chains the game's own sorting, and the sort button keeps working exactly as before.
- **Learn by doing** — drag an item into an enabled container once and its template is remembered. Optionally import everything already inside the case.
- **Generalization** — ammo matches by caliber (ammo only), everything else by handbook category. Exact-match-only is one toggle away.
- **One-click unload** — a labelled `→ 卸货 / → Unload` button beside the pockets row moves items that are *directly* inside your backpack, rig and pockets into your stash cases. Equipment bodies, weapons, quest items, secure containers and nested container contents are never touched. Hold **Alt** and drag the button to reposition it; the offset is stored relative to the pockets row, so it stays where you put it across resolution and UI-scale changes.
- **Purpose thumbnails** — each case shows its usual contents as a large icon in the lower-left corner.
- **Per-case settings** — right-click a container → `快速堆叠设置`. Only that case is configured; there is no global list.
- **Verified transactions** — every move uses the game's own inventory operations, is awaited, and the resulting quantity change is checked before it is reported.

## Installation

Close EFT first.

1. Extract `CaseFlow-2.0.0.zip` into your SPT 5.0 game root. The only payload is:
   `BepInEx/plugins/CaseFlow/CaseFlow.Client.dll`
2. Configuration lives in `BepInEx/config/com.rz99.caseflow.cfg` and `BepInEx/config/com.caseflow.quickstack/`. Keep those files to preserve your rules across upgrades.

That is the whole mod — nothing else to install.

## First use

1. Open your character stash, right-click a container, choose **快速堆叠设置**.
2. Enable the case. A never-configured case starts switched off, so nothing is gathered until you say so; enabling never imports old contents by itself.
3. Drag one sample item in — that template is learned. Or press **导入箱内现有物品** to learn everything already inside it (it never scans nested containers).
4. Drop matching loose items into your stash, then click the **快速堆叠** button above the sort button, or press `Left Ctrl+K`.
5. Read the notification: verified stacks, unmatched, blocked/partial, failed and unverified outcomes are reported separately.

Rules belong to the container **instance**, not its label or model. Emptying, moving or renaming a case keeps its whitelist; a new case of the same model does not inherit another one's rules.

## Generalization rules

The whitelist always stores exact template IDs; expanded matches are never written back.

- Loose **ammo**: same non-empty caliber, ammo items only. A same-caliber weapon, magazine or ammo box is not included.
- Everything else (including ammo boxes): the same **direct handbook category**. No parent-category expansion, no name guessing.
- Missing handbook data or missing caliber: exact match only.

Handbook categories are broad by design. An F-1 sample can pull in flash and smoke grenades; a Salewa can pull in trauma-category ointments. That is a product choice, not a functional classification — turn off generalization if you want exact matches only. The game's own container filters, free space, stack compatibility and inventory validation always have the final say.

When several cases qualify, exact whitelist matches win over generalized ones; within a rank, a case already holding that template is preferred, then stable instance order. Full cases are skipped and existing contents are never rearranged to make room.

## Storage and recovery

Working GUID: `com.rz99.caseflow`.

- Storage: `BepInEx/config/com.caseflow.quickstack/<key>/<profileId>.json` (folder name unchanged since 1.0.0).
- Hotkey and debug switches: `BepInEx/config/com.rz99.caseflow.cfg`.

Saves are written as an atomic flushed temp file plus rename, and a save counts only when its revision is acknowledged.

Every edit is also written to a `.pending-local.json` recovery journal. The journal is **not** a fallback authority; if it differs from the saved rules you are asked which one to keep. Transient failures retry in the background with a capped delay. On a revision conflict, automatic retries stop and you get explicit choices — no silent merge or overwrite.

## Behaviour when things go wrong

Quick Stack submits native transactions one at a time. Manually moving an item, or pressing the button again, stops the batch after the current operation finishes without cancelling your action.

If a submitted operation gets no terminal result within 30 seconds, the batch ends but the operation is **not cancelled or assumed failed**. New automatic batches stay blocked until the result arrives, and a late result never resumes the old batch. If a result never arrives, check your stash and restart the client before trying again.

## Uninstall

Close EFT, then delete `BepInEx/plugins/CaseFlow/`. CaseFlow adds no fields to your profile or items, so removing it never requires deleting game items.

## Build from source

Requires **.NET 10 SDK** and a local **SPT 5.0 installation** (default `E:\Games\SPT_EFT_5.0`; override with `-p:SptDir=<path>`).

1. Compile references are read from that SPT 5.0 install: `BepInEx\core`, `BepInEx\interop` and `BepInEx\plugins\sptushonka`. No reference binaries are stored in this repository.
2. Run `DOTNET=/path/to/dotnet bash build.sh` (Linux / Git Bash) or `build-client.cmd` (Windows). Builds, pure/contract tests and packaging must all pass; the scripts never deploy or restart anything.
3. `dist/CaseFlow-2.0.0.zip` and its checksum land in `dist/`.

The client targets `net10.0` (BepInEx 6 / IL2CPP). The client is the complete mod; the unpackaged `src/CaseFlow.Server` project is an optional storage backend and is not part of the release.

## Version history

- **2.0.0** — SPT 5.0 port (BepInEx 6 + IL2CPP + SPTushonka): `BasePlugin` entry, `ModulePatch` hooks, IL2CPP-safe identity checks, `net10.0` client and server.
- **1.0.0** — last SPT 4.1.6 release (frozen).

## Verification boundary

Compilation, the C# test suite and source contracts are not in-game acceptance. The SPT 5.0 port passes the build and the C# tests; in-game acceptance of 2.0.0 is still pending. If something looks wrong, enable **诊断日志 / Debug Logging** in the F12 window and check `BepInEx/LogOutput.log`.

## License

MIT — see `LICENSE`.
