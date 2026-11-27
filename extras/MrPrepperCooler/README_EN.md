# Mr Prepper Cooler 0.1.0

Standalone BepInEx 5 plugin, compatible with MrPrepperPlus. Default: **30 FPS**, background pause, unchanged image quality.

Close the game, place `MrPrepperCooler_0.1.0` beside the game EXE and run `INSTALUJ.cmd`, or copy `build\MrPrepperCooler.dll` into `BepInEx\plugins`. Keep only one active copy of this plugin. F6 toggles it; Ctrl+F6 cycles graphics profiles. A brief noninteractive status label reports frame pacing.

Profile 0 only limits frames. Profile 1 caps shadows at 40/Medium and pixel lights at 2, and disables realtime reflection probes, SSAO/AO, screen-space reflections and motion blur. Profile 2 uses 20/Low/1 and also disables DOF, extra AA, postprocess AA, grain and bloom. Existing lower settings are preserved. Turning off or returning to profile 0 restores tracked changes. Game preferences/resolution and simulation timing are not edited.

VSync divisors 1–4 are used if they produce the target within 2.5% (60 Hz / 2 or 120 Hz / 4 gives 30 FPS). Otherwise, for example at 144 Hz, VSync is disabled and the software cap is used. Native FPS overwrites are corrected in LateUpdate; supported game limiter/quality methods also receive guarded Harmony hooks.

Default background behavior allows Unity to pause after Alt+Tab, with a fallback 5 FPS cap if frames still run. Disable PauseInBackground to keep the application running at the background cap. On focus, 30 FPS is restored.

Config: `BepInEx\config\local.mrprepper.cooler.cfg`. Keys: Enabled=true, TargetFPS=30 (15–120), PreferVSync=true, PauseInBackground=true, BackgroundFPS=5 (1–15), GraphicsProfile=0 (0–2), ToggleKey=F6. Edit with the game closed.

Supported game SHA-256: `6518fce1cdc9d9c97d8ddfce4341da20e8c94ca6b2e11f0b99c0cbbb10b6bf15`. Installer checks it. No game DLLs are included.

Validation: native-reference C# 5 compilation, 17 behavioral fixture tests and 25 real metadata contracts passed. No live Windows Unity/Harmony test or laptop performance/temperature measurement was performed. Thermal improvement depends on hardware, cooling and game workload.

To uninstall, close the game and remove only MrPrepperCooler.dll. Tests require .NET SDK 8: `dotnet run --project tests/Tests.csproj`. Build.ps1 can compile against a local Windows game installation; add -BuildOnly to skip installation.
