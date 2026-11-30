# Changelog

## 0.6.6

- New PL/EN **Jump to day / Skok do dnia** tab: calendar month/day grid, precise time, date preview and forward/backward jumps with the native 30-day month and 03:00 calendar boundary.
- Refresh the native clock displays, lighting and calendar page; preserve turbo/pause and current game progress. No skipped-hour simulation or quest rewind.
- Add **Save now / Zapisz teraz** to calendar and time tabs. Gather live state and use the native mid-day save semantics and backup generation without sleeping or advancing the day; preserve the previous slot file separately before overwriting it.
- Reject actions during story-clock sequences, dialogue, inspection, sleep, active jobs/crafting, scene loading, native asynchronous saves and inventory operations. Revalidate jump confirmation against the loaded game/location and target; F12 cancels a prepared jump.
- Two rows of menu tabs keep labels usable at smaller window sizes. Calendar jumps and saves are one-shot actions and are not restored on startup.
- 152/152 behavioral fixture tests, including 23 new scenarios; 33/33 new native metadata checks; C# 5 compilation against supplied Mono/Unity and BepInEx/Harmony. Live Windows gameplay remains untested.

## 0.6.5

- Added one-shot dialogue recovery for transient UI/player/camera/story locks. Preserve reward/display history and current work; guard stale UI callbacks by generation, including reuse of the same dialogue. Restore logical clock targets as well as actual time scale.
- Added prepared/confirmed reentry into the exact current additive scene using an in-memory snapshot and native LoadLocation. Keep the main scene; do not call full-save reload APIs or SaveFile.
- Refuse home fallback, changed context, concurrent loading and active work/inventory operations; cancel queued reentry on F12 or resumed dialogue.
- Added recovery status/counters to diagnostics.
- Native-reference compilation, 129 behavior tests and 37 new API contracts passed; live NPC softlock/reentry validation remains outstanding.

## 0.6.4

- Added current-room lighting with a brightness slider, independent of physical lamps and power.
- Follow native player-room membership; restore previous room/item material colors and logical lamp state on transition, disable and F12. Preserve native baseline updates and external shader changes.
- Use the existing room material path, update only on room/brightness/content changes and retain remembered toggle/brightness settings.
- Native-reference compilation, 111 behavior tests and 10 new room-light API contracts passed; live visual verification remains outstanding.

## 0.6.3

- Added generatorless supply using native receiver callbacks, manual device toggles, snapshot iteration and reentry protection; restore physical-grid calculation when disabled.
- Replaced persistent zeroing of generator rates with instance-scoped fuel-decrease protection during native consumption and skip-time calls. Preserve refuelling, callbacks and exception propagation.
- Sanitize nonfinite generator load before the native UI consumes it. This is a defensive fix, not confirmation of the reported crash cause.
- Added Delete for the selected backpack stack with pointer/focus/view guards and existing optional backups.
- Native-reference compilation, 100 behavioral tests and 15 new power metadata checks passed; live game validation remains outstanding.

## 0.6.2

- Added default-on persistence for selected continuous options, turbo and status protection. Restore only after native late load and player/status/clock readiness.
- Persist selection before shutdown cleanup; F12 clears both active and pending state. Profiles replace the saved selection.
- Exclude one-shot inventory operations and temporary pause from restoration. Respect availability and the enlarged-stack opt-in.
- Added 11 restart/state regression scenarios: 87/87 behavioral tests passed. Confirmed native SaveingManager.WasLoaded getter.

## 0.6.1

- Added a default-on click-through guard for the IMGUI trainer, native game input calls and uGUI buttons. Captured gestures include their release after dragging out or closing the menu.
- Added selected-stack backpack removal through the native InterfaceItem overload, with custom quantity and whole-stack buttons.
- Extended optional inventory backups to deletion; reject stale scene/stack operations after asynchronous backups.
- Added mouse-guard status to diagnostics.
- Retained the nonempty-path PowerShell File.Replace fix.
- 76 behavior tests, 23 new native API contracts and native-reference compilation passed; live Windows game testing remains to be done.

## 0.6.0 installer revision 2

- Fixed Windows PowerShell argument conversion in File.Replace by passing an explicit, nonempty backup path.
- Preserved atomic replacement and the prior-plugin backup outside plugins.
- Added four .NET filesystem regression checks (not Windows PowerShell execution).
- The 0.6.0 plugin DLL and seven source files are unchanged.

## 0.6.0

- Analyzed the actual supplied game DLL (SHA-256 `6518fce1cdc9d9c97d8ddfce4341da20e8c94ca6b2e11f0b99c0cbbb10b6bf15`).
- Added four controls: no fainting, no forced night sleep, instant active construction/repairs and instant workbench orders.
- Preserved explicit ForceDie/arrest, manual bed sleep, native per-item callbacks/costs, construction finalization and native timer onDone/UI cleanup.
- Added timer-generation ownership checks and bounded crafting bursts; turning instant off rearms the remaining native countdown.
- Fixed fast crafting's native minimum of five minutes; fast mode now uses one minute per item.
- Kept persistent BuilderCommand.timeNeeded unchanged; shortened runtime builder countdowns instead.
- Fixed inventory identification for copied ItemInfo structures via confirmed Name, refreshed inventory/UI, supported maxStack=0 and paused item submissions.
- Routed the workbench-box ingredient fallback through scoped free crafting without changing unrelated item queries/removal.
- Added real save-folder discovery and revision gating for game-dependent hooks.
- Included a prebuilt Mono-compatible DLL and an installer using it by default, with source compilation retained.
- 62 behavior tests, 135 native metadata contracts and native-reference compilation passed. In-game Windows verification remains outstanding.

## 0.5.0 retained

Numeric restoration, hotkey capture updates, protection rebinding/retry, time restoration, normal stack limits, native item batching, exception cleanup, NaN validation, PL/EN UI, window controls, favorites/categories, profiles, F12, disk backups and diagnostics.

The original 0.4.2 and previously delivered 0.5.0 packages were not modified.
