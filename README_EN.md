# MrPrepperPlus 0.6.6 — prebuilt plugin + PL/EN sources

## New in 0.6.6 — calendar jump and save without sleepingOpen **F7 → Jump to day**. Enter a month and day or select a day in the 1–30 grid, set the hour and minute, then use **Prepare jump → JUMP TO THIS DAY**. The preview includes the full target date and game-day number. **−1 day / +1 day / +7 days** adjust the selected target. Both forward and backward jumps are supported.

Months have 30 days. Numbering follows the in-game calendar: month 1, day 1 is the first day; **00:00–02:59 still belongs to the preceding calendar day**. Bounds: months 1–1000, days 1–30, hours 0–23, minutes 0–59. Tabs use two rows to fit smaller windows.

This directly changes the date and clock without simulating every skipped minute. **Overdue visits and events may run when time resumes. Moving backward does not undo completed quests, inventory changes or events.** It does not load an earlier save. Turbo and manual pause are retained; the clock displays, lighting and current calendar page are refreshed immediately. You can save before jumping.

**SAVE NOW — current slot, without sleeping** is available under **Jump to day** and **Time / profiles**. It gathers live state and uses the native mid-day save path for the active slot, without sleeping or advancing the day. Before overwriting the slot, it copies the existing file to `BepInEx/MrPrepperPlusManualSaveBackups/<date-id>/`; a failed copy prevents saving. Native game backups are retained. Save failures are reported instead of claiming success.

Both actions require normal gameplay with no active job/crafting, dialogue, sleep, inspection, loading, native save or inventory operation. They are unavailable during sequences with a separate story clock. Close native game panels and make sure player controls are available. Prepared jumps expire after 20 seconds; a changed target, loaded game or location invalidates confirmation. **F12 cancels a prepared jump** but does not reverse an applied date or completed save. Neither action is replayed on startup.

## Retained from 0.6.5

- **UNSTUCK after dialogue** at the top of Trainer: clean transient dialogue state, player/camera/story controls and stale delayed UI callbacks. Does not invoke paragraph rewards or mark skipped dialogue as read. Existing work countdowns and selected trainer time mode are retained.
- **Prepare reentry into the current location → CONFIRM reentry**: collect current state in memory and reload the exact additive location scene, keeping the main scene with current inventory/progress. The player returns to the entrance. Location objects/enemies may reset as with ordinary entry.
- This is not an older-save reload: no LoadGame, QuickLoad, ReloadScene or SaveFile call is used. It does not reconstruct the exact transient state of every location object.
- At home use Unstuck; reentry refuses to fall back to loading an old save. Reentry also refuses concurrent loading, active work/inventory operations or changed context. F12 cancels an action waiting to start. A newly resumed native dialogue cancels reentry.
- Both are one-shot actions and are never replayed on startup. Use them for an actually stuck dialogue; they do not repair arbitrary quest scripts.

Retained from 0.6.4:

- **Light Prepper room** in Trainer, next to generatorless power. Brightens the current native room without lamps or electricity. Room brightness ranges from 0.1 to 1.0, default 0.4.
- Lighting follows room membership. Leaving, disabling or pressing F12 restores the previous room/item colors. Native lighting changes become the new restoration baseline; external shader changes are respected.
- Uses native room material lighting; no additional lamp or power-source objects are created. Toggle and brightness participate in remembered settings. Room material updates happen on room/brightness/content changes.
- 152 behavior tests passed. Visual confirmation in the live Windows game remains outstanding.

Retained from 0.6.3:

- **Power without generators** supplies native receivers without physical generator objects and respects individual off toggles. Existing generator fuel is protected during ordinary consumption while enabled. Turning the option off recalculates the physical grid. F12 and remembered selections include this option.
- In **Items → Remove from backpack**, select a stack and press **Delete** to remove the whole selected stack. The pointer must be over the trainer window. Text fields, other views and hotkey capture do not trigger deletion. Optional backups still apply.
- Generator fuel protection now preserves native consumption-rate fields and only prevents decreases inside native consumption/skip-time calls; refuelling and other callbacks remain native.
- Sanitize NaN/Infinity before generator load reaches its UI. Diagnostics counts these cases.

The reported placement crash was not reproduced here, and these changes do not establish its cause or guarantee a fix. Keep BepInEx and Unity logs if it recurs. Generatorless power can be used without placing a generator.

Retained from 0.6.2:

- Default-on **Remember enabled options and restore after loading a save** setting. Saves toggles and restores them once the native late-load process has completed. Existing numeric/UI settings are retained. Turbo and status protection are included.
- F12 cancels pending restoration and saves all options off. Normal shutdown preserves the selection before runtime cleanup.
- Giving/removing items, one-shot stack fills and temporary pause are never replayed. Unavailable features and unapproved experimental stacks are skipped. First installation starts with no selected cheats.
- Disable remembering to stop automatic restoration while keeping the currently active cheats. Configuration stays in `BepInEx\config\local.mrprepper.plus.cfg`.

Retained from 0.6.1:

- **Settings → Block clicks through the trainer window**, enabled by default. Guards game mouse reads and native UI buttons underneath the trainer. Captured mouse releases remain blocked after dragging out or closing the window. Mouse input outside the window and keyboard controls remain available.
- **Items → Remove from backpack**: select an individual stack and remove 1, 10, a custom amount or the selected stack. Uses the native instance-based removal method and refreshes inventory/cash. It does not delete other stacks with the same item name.
- Optional pre-inventory backups also cover removal. Deferred removal is cancelled if the save/scene or stack changes. Backups copy the disk save, not unsaved live inventory.
- Retains the Windows PowerShell installer fix using an explicit replacement-backup filename.

Removal is immediate; reload an earlier save to undo it.

Close the game, place the `MrPrepperPlus_0.6.6` folder beside `MrPrepper.exe` and run `INSTALUJ.cmd`. It installs the included `build\MrPrepperPlus.dll`; no compiler is required. BepInEx 5 must already be installed. F7 opens the menu and F12 disables options. First installation starts with cheats off; later launches can restore the remembered selection. The earlier instant and anti-faint controls remain at the top of the Trainer tab and have no hotkeys by default.

Controls retained from 0.6.0:

- **No fainting:** blocks ordinary player collapse/death and night collapse before the dead flag is set. Explicit ForceDie events and agent arrest remain native. Enable before collapse; it does not reverse an existing death sequence.
- **No forced night sleep:** disables the night controller, including an already-running coroutine, and clears its effects. Manual bed sleep remains available. Disabling restores the native controller.
- **Instant construction/repairs:** completes the actively built room and a running BuilderManager job, including repair/rocket stages, through native completion logic. Unstarted/paused jobs must be started/resumed normally.
- **Instant workbench jobs:** advances the original crafting/cooking/dismantling coroutine, including existing active orders, up to 25 completion steps per frame. Costs and outputs remain native. Turning it off resumes the remaining normal countdown. Pause is respected.

Native timer completion, timer UI closure and onDone callbacks are retained. Newer/unrelated countdowns are protected by an ownership generation check. Fast crafting is now one minute per remaining item, overriding the native five-minute minimum. Persistent BuilderCommand durations are retained to avoid changing the denominator used by saved rocket progress.

The update also uses ItemInfo.Name to identify copied item metadata, refreshes the real inventory and changed item UI, accepts the native maxStack=0 convention (999), pauses item requests while paused and handles the workbench-box fallback within scoped free crafting.

Existing features remain: PL/EN menu, size/RGB/background opacity/minimization, favorites and manual categories, +1/+10/+50, profiles, diagnostics, hotkeys and backups. Profiles leave new instant/anti-faint modes, free crafting and enlarged stacks off. Disabling options retains added items and completed progress.

The save path is read from SaveingManager.GetSavePath when unset. Automatic pre-inventory backups remain off by default. Backups copy existing disk files, verify SHA-256 and cancel a pending inventory operation on failure. They do not trigger a save or certify a save transaction in progress. Restore manually with the game closed. Copies are not automatically deleted; limits are 2048 files / 128 MiB, links rejected. Old damaged saves are not automatically repaired.

Advanced hooks and prebuilt installation require the inspected Assembly-CSharp.dll:

```
6518fce1cdc9d9c97d8ddfce4341da20e8c94ca6b2e11f0b99c0cbbb10b6bf15
```

Validation: 152 behavioral tests using game/Unity/Harmony stubs; 143 update metadata checks plus retained results from 135 earlier metadata checks against the same game DLL; compilation against supplied Mono/Unity and available BepInEx 5/Harmony libraries with no errors/warnings. No Windows gameplay, real Harmony detour or Windows installer test was performed. See TESTY.md and the JSON reports.

For local source compilation run `Build.ps1 -GamePath "..."`; add `-BuildOnly` to skip installation. `-UsePrebuilt` installs the included DLL. Previous matching plugins are backed up outside plugins. The game assemblies are not included.
