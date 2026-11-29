# CaseFlow — Quick Stack to Cases

Learn what belongs in each stash case, then gather every matching loose item into it with one click.

**Version 1.0.0** · SPT 4.1.6 / EFT 0.16.9.40743 · Client-side BepInEx plugin · MIT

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

1. Extract the client archive into your SPT game root. The only payload is:
   `BepInEx/plugins/CaseFlow/CaseFlow.Client.dll`
2. Optional server component (stores configuration only, moves no items):
   `SPT_Runtime/user/mods/CaseFlow/CaseFlow.Server.dll` — extract on the machine hosting the server, then restart it in a maintenance window.
3. Configuration lives in `BepInEx/config/com.caseflow.quickstack*`. Keep those files to preserve rules across upgrades.

Client-only use is fully supported; the server part is optional and independent.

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

Working GUID: `com.caseflow.quickstack`.

- With the server component: `SPT_Runtime/user/profileData/<profileId>/com.caseflow.quickstack.json` via the native `ProfileDataService`.
- Without it: `BepInEx/config/com.caseflow.quickstack/<key>/<profileId>.json`.
- Hotkey and debug switches: `BepInEx/config/com.caseflow.quickstack.cfg`.

One authority per session. Only a confirmed unknown ping route selects local storage — timeouts, disconnects, malformed responses and failed reads or writes never silently switch authority. A save counts only when its revision is acknowledged.

Every edit is also written to a `.pending-local.json` / `.pending-server.json` recovery journal. The journal is **not** a fallback authority and is never uploaded automatically; if it differs from the saved rules you are asked which one to keep. Transient failures retry in the background with a capped delay. On a revision conflict, automatic retries stop and you get explicit choices — no silent merge or overwrite.

Installing the server component does not migrate existing local rules; the two stores stay independent. SPT's normal `user/profiles` backup does not include `user/profileData`, so back that directory up separately.

## Behaviour when things go wrong

Quick Stack submits native transactions one at a time. Manually moving an item, or pressing the button again, stops the batch after the current operation finishes without cancelling your action.

If a submitted operation gets no terminal result within 30 seconds, the batch ends but the operation is **not cancelled or assumed failed**. New automatic batches stay blocked until the result arrives, and a late result never resumes the old batch. If a result never arrives, check your stash and restart the client before trying again.

## Uninstall

Close EFT, then delete `BepInEx/plugins/CaseFlow/`. CaseFlow adds no fields to your profile or items, so removing it never requires deleting game items. The optional server DLL can be removed with the server stopped.

## Build from source

Requires .NET SDK 10 (client targets `netstandard2.1`, optional server targets `net10.0`).

1. Put legally obtained SPT 4.1.6 reference assemblies in `refs/client/` — the matching `hollowed.dll` (assembly identity `Assembly-CSharp`), BepInEx/Harmony/SPT libraries and the Unity dependencies the project references. Reference binaries are deliberately not distributed here.
2. Populate the NuGet cache for the pinned server dependencies `SPTarkov.Common`, `SPTarkov.DI`, `SPTarkov.Server.Core` `4.1.2`. `NuGet.Config` clears remote sources for repeatable offline builds.
3. Run `DOTNET=/path/to/dotnet bash build.sh`. Builds, tests and packaging must all pass; the script never deploys or restarts anything.
4. Archives and checksums land in `dist/`.

On Windows, `build-client.cmd` builds only the client, which is all a UI change needs.

## Verification boundary

Compilation, pure-state tests and source contracts are not in-game acceptance. Harmony activation, real drag provenance, UI geometry and persistence across a game restart were exercised on the author's own installation before this release, but your mod list may differ. If something looks wrong, enable **诊断日志 / Debug Logging** in the F12 window and check `BepInEx/LogOutput.log`.

## License

MIT — see `LICENSE`.
