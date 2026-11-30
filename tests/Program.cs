using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using Object = System.Object;

class Program
{
    static readonly BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static readonly Type T = typeof(MrPrepperPlus);
    static readonly List<object> results = new List<object>();
    static readonly string root = Path.Combine(Path.GetTempPath(), "mrprepper-050-tests-" + Guid.NewGuid().ToString("N"));
    static int failed;
    static object Invoke(object obj, string method, params object[] args)
    { try { return T.GetMethod(method, F).Invoke(obj, args); } catch (TargetInvocationException e) { throw e.InnerException; } }
    static object Read(object obj, string name) { return T.GetField(name, F).GetValue(obj); }
    static void Set(object obj, string name, object value) { T.GetField(name, F).SetValue(obj, value); }
    static ConfigEntry<V> Config<V>(MrPrepperPlus p, string name) { return (ConfigEntry<V>)Read(p, name); }
    static bool[] Flags(MrPrepperPlus p) { return (bool[])Read(p, "cheatEnabled"); }
    static StatusValue Status(string name) { return (StatusValue)PrepperStatus.main.statusesDictionary[name]; }
    static void Assert(bool value, string message) { if (!value) throw new Exception(message); }
    static void Test(string name, Action action)
    {
        try { action(); results.Add(new {name, passed = true}); Console.WriteLine("PASS " + name); }
        catch (Exception e) { failed++; results.Add(new {name, passed = false, error = e.ToString()}); Console.WriteLine("FAIL " + name + ": " + e.Message); }
    }
    static MrPrepperPlus Plugin()
    {
        var p = new MrPrepperPlus();
        Set(null, "self", p); Set(null, "craftDepth", 0);
        Set(p, "game", Assembly.GetExecutingAssembly()); Set(p, "harmony", new Harmony("fixture"));
        Time.time = 100; Time.realtimeSinceStartup = 1; Time.timeScale = 1; Time.fixedDeltaTime = .02f;
        Input.down.Clear(); Input.held.Clear(); GUIUtility.keyboardControl = 0;
        Input.mouseDown.Clear(); Input.mouseHeld.Clear(); Input.mouseUp.Clear(); Input.mousePosition = new Vector3(); Input.anyKeyDown = false; Time.frameCount = 0;
        Event.current = new Event(); Screen.width = 1280; Screen.height = 720;
        Invoke(p, "InitSettings");
        var available = (bool[])Read(p, "available"); for (int i = 0; i < available.Length; i++) available[i] = true;
        PrepperStatus.main = new PrepperStatus(); MainPlayer.main = new MainPlayer(); TimeControler.main = new TimeControler();
        TimeControler.inProgress = false; TimeControler.realTime = new TimeControler.DayTime {hours = 23}; TimeControler.OnFFStop = null;
        CraftingManager.main = new CraftingManager(); CraftingManager.craftingInProgress = false; CraftingManager.currentOrder = new CraftingManager.Order();
        SleepManager.main = new SleepManager(); BuffsManager.main = new BuffsManager(); SaveingManager.main = new SaveingManager {path = Path.Combine(root, "game-saves")};
        ItemsInfo.main = new ItemsInfo(); ItemsInfo.main.itemsDictionary["wood"] = new ItemInfo();
        ItemsManager.main = new ItemsManager(); PowerManager.main = new PowerManager(); GUI.focusedControlName = ""; Set(null, "fuelUseScopes", null);
        CalendarManager.main = new CalendarManager(); AgentInvestigating.Instance = new AgentInvestigating(); InventoryManager.main = new InventoryManager();
        RecoveryTrace.steps.Clear(); MainCamera.main = new MainCamera(); LocationManager.main = new LocationManager(); LoadingScreen.main = new LoadingScreen(); Characters.DialogueUI.Instance = new Characters.DialogueUI();
        UnityEngine.SceneManagement.SceneManager.scenes = new List<UnityEngine.SceneManagement.Scene> {new UnityEngine.SceneManagement.Scene {name = "Home", isLoaded = true}, new UnityEngine.SceneManagement.Scene {name = "ForestCabin", isLoaded = true}};
        BepInEx.Paths.BepInExRootPath = Path.Combine(root, "BepInEx");
        return p;
    }
    static void SelectWood(MrPrepperPlus p) { Invoke(p, "Refresh"); Set(p, "chosen", "wood"); }
    static MrPrepperPlus Restart(MrPrepperPlus old)
    {
        var p = Plugin();
        foreach (var entry in old.Config.entries)
        {
            Type type = entry.Value.GetType();
            p.Config.entries[entry.Key] = Activator.CreateInstance(type, new[] {type.GetField("Value").GetValue(entry.Value)});
        }
        Invoke(p, "InitSettings"); Set(p, "knownGame", true); SaveingManager.main.WasLoaded = false;
        return p;
    }
    static ConfigEntry<bool>[] Startup(MrPrepperPlus p) { return (ConfigEntry<bool>[])Read(p, "startupOptions"); }
    static void Step(MrPrepperPlus p, float delta, bool deliver)
    { Time.realtimeSinceStartup += delta; if (deliver) ItemsManager.main.ProcessGives(); Invoke(p, "Update"); }
    static string SaveFolder()
    {
        string folder = Path.Combine(root, Guid.NewGuid().ToString("N"), "saves");
        Directory.CreateDirectory(Path.Combine(folder, "slot1"));
        File.WriteAllText(Path.Combine(folder, "slot1", "save.dat"), "state-before-trainer");
        return folder;
    }
    static void FinishBackup(MrPrepperPlus p)
    {
        object job = Read(p, "backupJob");
        Assert(job != null, "job missing");
        FieldInfo done = job.GetType().GetField("done");
        Assert(SpinWait.SpinUntil(() => (bool)done.GetValue(job), 5000), "backup timeout");
        Invoke(p, "PollBackup");
    }
    static IEnumerator Craft(MrPrepperPlus p, int quantity, int unit)
    {
        Set(p, "knownGame", true);
        CraftingManager.main.Setup(quantity, unit);
        Invoke(null, "CountdownStartedPost", TimeControler.main);
        IEnumerator original = (IEnumerator)typeof(CraftingManager).GetMethod("UpdateProgress", F).Invoke(CraftingManager.main, null);
        object[] args = {CraftingManager.main, original}; Invoke(null, "CraftRoutinePost", args); return (IEnumerator)args[1];
    }
    static RoomManager LightRoom(float shade)
    {
        var room = new RoomManager();
        room.transform.children.Add(new MeshRenderer {materials = new[] {new Material {color = new Color(shade,shade,shade,1)}}});
        return room;
    }
    static Material RoomMaterial(RoomManager room) { return room.transform.children[0].materials[0]; }
    static void EnableRecovery(MrPrepperPlus p)
    {
        Set(p, "knownGame", true); Invoke(p, "InstallRecoverySupport");
        Assert((bool)Read(p, "recoveryReady") && (bool)Read(p, "reentryReady"), "recovery API fixture mismatch: " + Read(p, "recoverySupportError") + " / " + Read(p, "reentrySupportError"));
    }
    static void ScheduleReentry(MrPrepperPlus p) { Invoke(p, "ArmLocationReentry"); Invoke(p, "ConfirmLocationReentry"); }
    static void EnableCalendar(MrPrepperPlus p)
    {
        Set(p, "knownGame", true); MainPlayer.main.inputBlocked = false; PrepperStatus.main.noInteruptionsMode = false;
        Invoke(p, "InstallCalendarSupport"); Invoke(p, "InstallManualSaveSupport");
        Assert((bool)Read(p, "calendarReady") && (bool)Read(p, "manualSaveReady"), "calendar/save fixture mismatch: " + Read(p,"calendarSupportError") + " / " + Read(p,"manualSaveSupportError"));
    }
    static void JumpTarget(MrPrepperPlus p, int month, int day, int hour = 6, int minute = 0)
    { Set(p,"jumpMonth",month.ToString()); Set(p,"jumpDay",day.ToString()); Set(p,"jumpHour",hour.ToString()); Set(p,"jumpMinute",minute.ToString()); }
    static void Jump(MrPrepperPlus p, int month, int day, int hour = 6, int minute = 0)
    { JumpTarget(p,month,day,hour,minute); Invoke(p,"ArmDayJump"); Invoke(p,"ConfirmDayJump"); }
    static void Rejected(Action action)
    { bool rejected = false; try { action(); } catch (InvalidOperationException) { rejected = true; } catch (ArgumentException) { rejected = true; } Assert(rejected,"operation was accepted"); }
    static void Main()
    {
        Directory.CreateDirectory(root);
        Test("all_cheats_default_off_and_shortcuts_preserved", () =>
        {
            var p = Plugin(); Assert(Flags(p).All(x => !x), "enabled by default");
            Assert(((ConfigEntry<KeyCode>[])Read(p, "keys"))[26].Value == KeyCode.F12, "panic default");
            Assert(!Config<bool>(p, "experimentalStacks").Value, "experimental stacks default on");
        });
        Test("float_capacity_restores_after_integer_setting", () =>
        {
            var p = Plugin(); Invoke(p, "TickCheat", 11); Assert(Status("CAPACITY").maxPoints == 1000, "not applied");
            Invoke(p, "RestoreFields", 11); Assert(Status("CAPACITY").maxPoints == 100, "not restored");
        });
        Test("external_changes_are_not_overwritten_on_disable", () =>
        {
            var p = Plugin(); Invoke(p, "TickCheat", 11); Status("CAPACITY").maxPoints = 450;
            Invoke(p, "RestoreFields", 11); Assert(Status("CAPACITY").maxPoints == 450, "external value overwritten");
        });
        Test("repeated_changes_preserve_original_value", () =>
        {
            var p = Plugin(); Invoke(p, "TickCheat", 11); Config<int>(p, "capacity").Value = 2000;
            Invoke(p, "TickCheat", 11); Invoke(p, "RestoreFields", 11); Assert(Status("CAPACITY").maxPoints == 100, "wrong original");
        });
        Test("status_updates_continue_during_hotkey_capture", () =>
        {
            var p = Plugin(); Flags(p)[9] = true; Set(p, "capture", 9); Invoke(p, "Update");
            Assert(Status("STAMINA").points == 100, "refill skipped");
        });
        Test("protection_rebinds_after_player_replacement", () =>
        {
            var p = Plugin(); Invoke(p, "Protect"); var old = PrepperStatus.main; PrepperStatus.main = new PrepperStatus(); Invoke(p, "Update");
            Assert(PrepperStatus.main.blocked && !old.blocked, "protection not transferred");
        });
        Test("failed_protection_restore_is_reported_and_retried", () =>
        {
            var p = Plugin(); Invoke(p, "Protect"); PrepperStatus.main.throwUnblock = true; Invoke(p, "DisableAll");
            Assert(PrepperStatus.main.blocked && ((string[])Read(p, "failures"))[5] != null, "failed restoration hidden");
            PrepperStatus.main.throwUnblock = false; Step(p, .3f, false); Assert(!PrepperStatus.main.blocked, "restoration not retried");
        });
        Test("nan_movement_never_reaches_player", () =>
        {
            var p = Plugin(); Config<float>(p, "moveMultiplier").Value = float.NaN; Invoke(p, "TickCheat", 15);
            Assert(MainPlayer.main.fWalkingSpeed == 8 && MainPlayer.main.fRunningSpeed == 16, "NaN escaped");
            Invoke(p, "RestoreFields", 15); Assert(MainPlayer.main.fWalkingSpeed == 4, "movement not restored");
        });
        Test("turbo_restores_previous_time_scale", () =>
        {
            var p = Plugin(); Time.timeScale = .5f; Time.fixedDeltaTime = .013f; Invoke(p, "Turbo"); Invoke(p, "Turbo");
            Assert(Time.timeScale == .5f && Time.fixedDeltaTime == .013f, "previous time lost");
        });
        Test("pause_after_turbo_restores_original_speed", () =>
        {
            var p = Plugin(); Time.timeScale = .5f; Invoke(p, "Turbo"); Invoke(p, "Pause"); Assert(Time.timeScale == 0, "not paused");
            Invoke(p, "Pause"); Assert(Time.timeScale == .5f, "wrong resume speed");
        });
        Test("preexisting_pause_is_preserved_and_normal_button_is_explicit", () =>
        {
            var p = Plugin(); Time.timeScale = 0; Invoke(p, "Turbo"); Invoke(p, "Turbo"); Assert(Time.timeScale == 0, "prior pause lost");
            Invoke(p, "Normal"); Assert(Time.timeScale == 1, "normal not 1x");
        });
        Test("panic_works_while_typing_and_capturing", () =>
        {
            var p = Plugin(); Invoke(p, "Turbo"); Invoke(p, "Protect"); Flags(p)[11] = true; Invoke(p, "TickCheat", 11);
            Set(p, "open", true); Set(p, "capture", 9); GUIUtility.keyboardControl = 42; Input.down.Add(KeyCode.F12); Invoke(p, "Update");
            Assert(Flags(p).All(x => !x) && !PrepperStatus.main.blocked && Time.timeScale == 1 && Status("CAPACITY").maxPoints == 100, "panic incomplete");
        });
        Test("fill_respects_normal_limit_even_with_stack_cheat", () =>
        {
            var p = Plugin(); Flags(p)[25] = true; Config<bool>(p, "experimentalStacks").Value = true;
            var item = new InterfaceItem(); ItemsManager.main.inventoryItems = new[] {item}; Invoke(p, "FillStacksOnce");
            Assert(item.Quantity == 20 && item.Info.maxStack == 20, "overstack created");
        });
        Test("fill_skips_bad_metadata_and_refreshes_valid_changes", () =>
        {
            var p = Plugin(); var good = new InterfaceItem(); ItemsManager.main.inventoryItems = new[] {good, new InterfaceItem {Info = null}};
            Invoke(p, "FillStacksOnce"); Assert(good.Quantity == 20 && ItemsManager.main.dirty == 1 && ItemsManager.main.cash == 1, "partial fill not refreshed");
        });
        Test("fill_keeps_existing_oversized_stacks_and_reports_them", () =>
        {
            var p = Plugin(); var item = new InterfaceItem {Quantity = 30}; ItemsManager.main.inventoryItems = new[] {item}; Invoke(p, "FillStacksOnce");
            Assert(item.Quantity == 30 && ((string)Read(p, "message")).Contains("ponad limit: 1"), "oversized handling");
        });
        Test("cash_refresh_still_runs_if_inventory_refresh_throws", () =>
        {
            var p = Plugin(); ItemsManager.main.throwDirty = true; ItemsManager.main.inventoryItems = new[] {new InterfaceItem()};
            Invoke(p, "FillStacksOnce"); Assert(ItemsManager.main.cash == 1 && ((string[])Read(p, "failures"))[16] != null, "refresh failure hidden");
        });
        Test("giver_splits_fifty_into_twenty_twenty_ten", () =>
        {
            var p = Plugin(); SelectWood(p); Invoke(p, "QueueGive", 50);
            for (int i = 0; i < 8; i++) Step(p, .2f, true);
            Assert(ItemsManager.main.submitted.SequenceEqual(new[] {20, 20, 10}), "batch sizes");
            Assert(ItemsManager.main.inventoryItems.Sum(x => x.Quantity) == 50 && ItemsManager.main.inventoryItems.All(x => x.Quantity <= 20), "illegal quantity");
            Assert(Read(p, "giveRequest") == null, "request not completed");
        });
        Test("giver_waits_for_delivery_and_stops_after_timeout", () =>
        {
            var p = Plugin(); SelectWood(p); Invoke(p, "QueueGive", 50); Step(p, .2f, false); Step(p, 6, false);
            Assert(ItemsManager.main.submitted.Count == 1 && Read(p, "giveRequest") == null, "unconfirmed batches continued");
        });
        Test("giver_stops_if_inventory_is_full", () =>
        {
            var p = Plugin(); SelectWood(p); ItemsManager.main.maxSlots = 1; Invoke(p, "QueueGive", 50);
            Step(p, .2f, true); Step(p, .2f, true); Step(p, .2f, true); Step(p, 6, true);
            Assert(ItemsManager.main.submitted.SequenceEqual(new[] {20, 20}) && ItemsManager.main.inventoryItems.Sum(x => x.Quantity) == 20 && Read(p, "giveRequest") == null, "full inventory continued");
        });
        Test("giver_checks_nonstackable_items_in_single_units", () =>
        {
            var p = Plugin(); ItemsInfo.main.GetItemInfo("wood").stackable = false; SelectWood(p); Invoke(p, "QueueGive", 3);
            for (int i = 0; i < 8; i++) Step(p, .2f, true);
            Assert(ItemsManager.main.submitted.SequenceEqual(new[] {1, 1, 1}) && ItemsManager.main.inventoryItems.All(x => x.Quantity == 1), "nonstackable batches");
        });
        Test("giver_stops_after_inventory_instance_changes", () =>
        {
            var p = Plugin(); SelectWood(p); Invoke(p, "QueueGive", 50); var old = ItemsManager.main; ItemsManager.main = new ItemsManager(); Step(p, .2f, false);
            Assert(old.submitted.Count == 0 && ItemsManager.main.submitted.Count == 0 && Read(p, "giveRequest") == null, "scene change ignored");
        });
        Test("experimental_stack_hook_is_suppressed_during_give", () =>
        {
            var p = Plugin(); SelectWood(p); Flags(p)[25] = true; Config<bool>(p, "experimentalStacks").Value = true; Invoke(p, "QueueGive", 10);
            var item = new InterfaceItem(); object[] args = {new object[] {item, new InterfaceItem(), 1}, null}; Invoke(null, "StackPre", args);
            Assert(item.Info.maxStack == 20 && args[1] == null, "stack experiment affected giver");
        });
        Test("stack_finalizer_restores_after_exception", () =>
        {
            var p = Plugin(); Flags(p)[25] = true; Config<bool>(p, "experimentalStacks").Value = true;
            var item = new InterfaceItem(); object[] args = {new object[] {item, new InterfaceItem(), 1}, null}; Invoke(null, "StackPre", args);
            Assert(item.Info.maxStack == 999, "prefix not applied"); var e = new IOException("fixture");
            object returned = Invoke(null, "StackFinal", e, args[1]); Assert(item.Info.maxStack == 20 && Object.ReferenceEquals(returned, e), "finalizer lost state/error");
        });
        Test("build_finalizer_restores_and_keeps_original_exception", () =>
        {
            var p = Plugin(); Flags(p)[12] = true; var grid = new RocketBuilderGrid(); object[] args = {grid, null}; Invoke(null, "BuildPre", args);
            Assert(grid.timeNeeded == 1, "build not shortened"); var e = new IOException("fixture");
            object returned = Invoke(null, "BuildFinal", e, args[1]); Assert(grid.timeNeeded == 60 && Object.ReferenceEquals(returned, e), "build cleanup lost state/error");
        });
        Test("stack_finalizer_preserves_replaced_item_metadata", () =>
        {
            var p = Plugin(); Flags(p)[25] = true; Config<bool>(p, "experimentalStacks").Value = true;
            var item = new InterfaceItem(); var original = item.Info; object[] args = {new object[] {item, new InterfaceItem(), 1}, null}; Invoke(null, "StackPre", args);
            var replacement = new ItemInfo {maxStack = 40}; item.Info = replacement; Invoke(null, "StackFinal", null, args[1]);
            Assert(original.maxStack == 20 && Object.ReferenceEquals(item.Info, replacement) && replacement.maxStack == 40, "game metadata replaced by cleanup");
        });
        Test("free_craft_scope_cleans_on_exception_and_leaves_other_removals", () =>
        {
            var p = Plugin(); Flags(p)[14] = true; object[] state = {false}; Invoke(null, "CraftScopePre", state);
            object[] removal = {3, 0, false}; Assert(!(bool)Invoke(null, "FreeRemovePre", removal) && (int)removal[1] == 3, "craft ingredients not retained");
            var e = new IOException("fixture"); Assert(Object.ReferenceEquals(Invoke(null, "CraftScopeFinal", e, state[0]), e), "exception changed");
            removal = new object[] {3, 0, false}; Assert((bool)Invoke(null, "FreeRemovePre", removal) && (int)Read(null, "craftDepth") == 0, "ordinary removal blocked");
        });
        Test("partial_build_support_is_reported_and_finalizer_registered", () =>
        {
            var p = Plugin(); Array.Clear((bool[])Read(p, "available")); Invoke(p, "InstallPatches");
            string status = (string)Invoke(p, "FeatureStatus", 12); Assert(status.Contains("2/3"), "partial support hidden: " + status);
            var registrations = ((Harmony)Read(p, "harmony")).registrations;
            Assert(registrations.Any(x => x.original.Name == "BuildNextPhase" && x.finalizer != null && x.finalizer.method.Name == "BuildFinal"), "finalizer not registered");
        });
        Test("missing_game_assembly_does_not_crash_installation", () =>
        {
            var p = Plugin(); Set(p, "game", null); Array.Clear((bool[])Read(p, "available")); Invoke(p, "InstallPatches");
            Assert(!((bool[])Read(p, "available"))[12] && ((bool[])Read(p, "available"))[26], "missing game handling");
        });
        Test("profiles_disable_experiments_and_restore_old_overrides", () =>
        {
            var p = Plugin(); Flags(p)[25] = Flags(p)[14] = true; Invoke(p, "Turbo"); Invoke(p, "ApplyProfile", 1);
            Assert(!Flags(p)[25] && !Flags(p)[14] && Flags(p)[11] && Flags(p)[12] && Time.timeScale == 1, "profile settings wrong");
            Invoke(p, "ApplyProfile", 0); Assert(Flags(p).All(x => !x) && Status("CAPACITY").maxPoints == 100, "normal profile not restored");
        });
        Test("window_is_clamped_to_small_screen", () =>
        {
            var p = Plugin(); Rect rect = (Rect)Invoke(null, "FitWindow", new Rect(900, -30, 2000, 1200), 640, 480, false);
            Assert(rect.x >= 0 && rect.y >= 0 && rect.x + rect.width <= 640 && rect.y + rect.height <= 480, "window off screen");
        });
        Test("window_sanitizes_nonfinite_configuration", () =>
        {
            var p = Plugin(); Rect rect = (Rect)Invoke(null, "FitWindow", new Rect(float.NaN, float.PositiveInfinity, float.NaN, float.PositiveInfinity), 640, 480, false);
            Assert(float.IsFinite(rect.x) && float.IsFinite(rect.y) && float.IsFinite(rect.width) && float.IsFinite(rect.height), "invalid geometry");
        });
        Test("language_changes_feature_names", () =>
        {
            var p = Plugin(); Config<string>(p, "language").Value = "EN"; Assert((string)Invoke(p, "Name", 8) == "Satiety / health", "language unchanged");
        });
        Test("favorites_and_custom_categories_round_trip_special_ids", () =>
        {
            var p = Plugin(); string id = "drzewo|metal=żółte";
            ((List<string>)Read(p, "items")).Add(id); Set(p, "chosen", id); Invoke(p, "ToggleFavorite"); Invoke(p, "SetCategory", 2);
            string favorites = Config<string>(p, "favoriteConfig").Value, categories = Config<string>(p, "categoryConfig").Value;
            var next = Plugin(); Config<string>(next, "favoriteConfig").Value = favorites; Config<string>(next, "categoryConfig").Value = categories; Invoke(next, "InitInventorySettings");
            Assert(((HashSet<string>)Read(next, "favorites")).Contains(id) && (int)Invoke(next, "Category", id) == 2, "preferences not preserved");
        });
        Test("all_menu_tabs_run_with_balanced_layout_scopes_in_fixture", () =>
        {
            var p = Plugin(); Set(p, "open", true); SelectWood(p);
            foreach (string language in new[] {"PL", "EN"}) for (int i = 0; i < 6; i++)
            { Config<string>(p, "language").Value = language; Set(p, "tab", i); Invoke(p, "OnGUI"); }
            Assert(GUILayout.horizontal == 0 && GUILayout.scroll == 0, "unbalanced layout scopes");
        });
        Test("backup_copies_nested_files_and_writes_hash_manifest", () =>
        {
            Plugin(); string source = SaveFolder(), destination = Path.Combine(Path.GetDirectoryName(source), "backups");
            string backup = (string)Invoke(null, "CreateBackup", source, destination);
            Assert(File.ReadAllText(Path.Combine(backup, "files", "slot1", "save.dat")) == "state-before-trainer", "backup bytes differ");
            Assert(File.ReadAllText(Path.Combine(backup, "BACKUP.txt")).Contains("slot1" + Path.DirectorySeparatorChar + "save.dat"), "manifest missing file");
            Assert(!Directory.GetDirectories(destination).Any(x => x.EndsWith(".partial")), "partial leaked");
        });
        Test("backup_rejects_destination_inside_source", () =>
        {
            Plugin(); string source = SaveFolder(); bool rejected = false;
            try { Invoke(null, "CreateBackup", source, Path.Combine(source, "backups")); } catch (IOException) { rejected = true; }
            Assert(rejected && File.Exists(Path.Combine(source, "slot1", "save.dat")), "nested backup accepted/source altered");
        });
        Test("backup_rejects_symbolic_links", () =>
        {
            Plugin(); string source = SaveFolder(); string outside = Path.Combine(root, "outside.txt"); File.WriteAllText(outside, "outside");
            File.CreateSymbolicLink(Path.Combine(source, "link.txt"), outside); bool rejected = false;
            try { Invoke(null, "CreateBackup", source, Path.Combine(Path.GetDirectoryName(source), "backups")); } catch (IOException) { rejected = true; }
            Assert(rejected, "link followed");
        });
        Test("failed_auto_backup_prevents_inventory_mutation", () =>
        {
            var p = Plugin(); Config<string>(p, "saveDirectory").Value = Path.Combine(root, "does-not-exist"); Config<bool>(p, "autoBackup").Value = true;
            bool mutated = false; Invoke(p, "QueueInventoryAction", (Action)(() => mutated = true)); FinishBackup(p);
            Assert(!mutated && Read(p, "pendingInventoryAction") == null && ((string)Read(p, "message")).Contains("anulowana"), "mutation after failed backup");
        });
        Test("successful_auto_backup_precedes_inventory_operation", () =>
        {
            var p = Plugin(); Config<string>(p, "saveDirectory").Value = SaveFolder(); Config<bool>(p, "autoBackup").Value = true;
            bool mutated = false; Invoke(p, "QueueInventoryAction", (Action)(() => { Assert(Directory.Exists((string)Read(p, "lastBackupPath")), "operation preceded backup"); mutated = true; })); FinishBackup(p);
            Assert(mutated, "operation not resumed");
        });
        Test("panic_cancels_action_waiting_for_backup", () =>
        {
            var p = Plugin(); Config<string>(p, "saveDirectory").Value = SaveFolder(); Config<bool>(p, "autoBackup").Value = true;
            bool mutated = false; Invoke(p, "QueueInventoryAction", (Action)(() => mutated = true)); Invoke(p, "DisableAll"); FinishBackup(p);
            Assert(!mutated, "cancelled action executed");
        });
        Test("panic_key_preempts_an_already_completed_backup_callback", () =>
        {
            var p = Plugin(); Config<string>(p, "saveDirectory").Value = SaveFolder(); Config<bool>(p, "autoBackup").Value = true;
            bool mutated = false; Invoke(p, "QueueInventoryAction", (Action)(() => mutated = true));
            object job = Read(p, "backupJob"); FieldInfo done = job.GetType().GetField("done");
            Assert(SpinWait.SpinUntil(() => (bool)done.GetValue(job), 5000), "backup timeout");
            Input.down.Add(KeyCode.F12); Invoke(p, "Update"); Input.down.Clear(); Invoke(p, "Update");
            Assert(!mutated, "panic did not preempt backup callback");
        });
        Test("diagnostic_report_describes_partial_support_and_pending_features", () =>
        {
            var p = Plugin(); Array.Clear((bool[])Read(p, "available")); Invoke(p, "InstallPatches");
            string report = (string)Invoke(p, "DiagnosticText");
            Assert(report.Contains("2/3") && report.Contains("Anti-faint") && report.Contains("synchronous"), "diagnostics overclaims support");
        });
        Test("advanced_hooks_are_rejected_for_an_unknown_binary", () =>
        {
            var p = Plugin(); Array.Clear((bool[])Read(p, "available")); Invoke(p, "InstallAdvancedPatches");
            Assert(!((bool[])Read(p, "available"))[27] && !((bool[])Read(p, "available"))[28] && !((bool[])Read(p, "available"))[29] && !((bool[])Read(p, "available"))[30], "unknown revision accepted");
        });
        Test("advanced_hook_contracts_accept_the_native_shaped_fixture", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); Array.Clear((bool[])Read(p, "available")); Invoke(p, "InstallAdvancedPatches");
            Assert(((bool[])Read(p, "available"))[27] && ((bool[])Read(p, "available"))[28] && ((bool[])Read(p, "available"))[29] && ((bool[])Read(p, "available"))[30], "advanced hook contract failed");
        });
        Test("no_faint_blocks_normal_collapse_but_preserves_force_die_and_arrest", () =>
        {
            var p = Plugin(); Flags(p)[27] = true; var health = new V1PlayerHealth();
            Assert(!(bool)Invoke(null, "NoFaintPre", health) && !health.dead, "collapse allowed");
            MainPlayer.main.ForceDie = true; Assert((bool)Invoke(null, "NoFaintPre", health), "ForceDie blocked");
            MainPlayer.main.ForceDie = false; health.agentTriggeredDeath = true; Assert((bool)Invoke(null, "NoFaintPre", health), "arrest blocked");
        });
        Test("no_faint_blocks_night_collapse_and_cleans_night_effects", () =>
        {
            var p = Plugin(); Flags(p)[27] = true;
            Assert(!(bool)Invoke(null, "SoftDeathPre", new V1PlayerHealth()), "night collapse allowed");
            Assert(!SleepManager.main.sleepTime && !SleepManager.main.clock.active && SleepManager.main.timeLoseSightValue == 0 && !SleepManager.main.blurred, "night effects retained");
        });
        Test("night_bypass_keeps_manual_sleep_and_restarts_native_night_on_disable", () =>
        {
            var p = Plugin(); Flags(p)[28] = true; Invoke(p, "MaintainNightBypass");
            Assert(!(bool)Invoke(null, "NightStartPre", SleepManager.main), "automatic night not suppressed");
            SleepManager.main.Sleep(0); Invoke(p, "MaintainNightBypass"); Assert(SleepManager.main.manualSleeps == 1 && SleepManager.main.state == SleepManager.State.sleeping, "manual sleep disturbed");
            SleepManager.main.state = SleepManager.State.sleepPossible; Flags(p)[28] = false; Invoke(p, "RestoreNightController");
            Assert(SleepManager.main.starts == 1, "native controller not restarted");
        });
        Test("instant_room_finishes_only_the_room_the_player_is_building", () =>
        {
            var p = Plugin(); Flags(p)[29] = true; var active = new RoomManager(); var preview = new RoomManager(); MainPlayer.main.hBuildingRoom = active;
            object[] wrong = {preview, false}; Invoke(null, "InstantRoomPre", wrong); Assert(preview.fConstructionProgress == .25f && !(bool)wrong[1], "preview was completed");
            TimeControler.main.StartCountdown(60); Invoke(null, "CountdownStartedPost", TimeControler.main);
            object[] right = {active, false}; Invoke(null, "InstantRoomPre", right); float result = active.AddProgress(); Invoke(null, "InstantRoomPost", active, result, right[1]);
            Assert(active.rewards == 1 && !active.bConstructed && result == 1, "native reward branch skipped");
            MainPlayer.main.hBuildingRoom = null; Invoke(p, "UpdateAdvanced"); Assert(!TimeControler.inProgress && TimeControler.main.doneCalls == 1, "native room timer completion was not called");
        });
        Test("instant_builder_uses_native_completion_once", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); Flags(p)[29] = true;
            var builder = new BuilderManager {building = true, finishTime = TimeControler.realTime.ToMinutes() + 100};
            TimeControler.main.StartCountdown(100); Invoke(null, "CountdownStartedPost", TimeControler.main); Invoke(null, "BuilderClockPost", builder);
            TimeControler.OnFFStop = delegate { if (builder.building) { builder.StopBuilding(false); if (builder.IsWorkDone()) builder.OnFinishBuilding(); } };
            Invoke(p, "UpdateAdvanced"); Invoke(p, "UpdateAdvanced");
            Assert(builder.finishCalls == 1 && !builder.building && builder._remainingMinutes == 0 && !TimeControler.inProgress && TimeControler.main.doneCalls == 1, "builder completion duplicated/missed");
        });
        Test("instant_builder_does_not_stop_a_newer_unrelated_countdown", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); Flags(p)[29] = true;
            var builder = new BuilderManager {building = true}; TimeControler.main.StartCountdown(60); Invoke(null, "CountdownStartedPost", TimeControler.main); Invoke(null, "BuilderClockPost", builder);
            TimeControler.main.StartCountdown(90); Invoke(null, "CountdownStartedPost", TimeControler.main); Invoke(p, "UpdateAdvanced");
            Assert(TimeControler.inProgress && TimeControler.main.currentCountdownMinutes == 90 && builder.finishCalls == 0, "unrelated timer touched");
        });
        Test("builder_completion_does_not_reenter_a_new_job_started_by_its_callback", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); Flags(p)[29] = true; var builder = new BuilderManager {building = true};
            TimeControler.main.StartCountdown(60); Invoke(null, "CountdownStartedPost", TimeControler.main); Invoke(null, "BuilderClockPost", builder);
            TimeControler.OnFFStop = delegate
            {
                if (builder.finishCalls != 0) return;
                builder.StopBuilding(false); builder.OnFinishBuilding(); builder.building = true;
                builder.finishTime = TimeControler.realTime.ToMinutes() + 90; TimeControler.main.StartCountdown(90);
                Invoke(null, "CountdownStartedPost", TimeControler.main); Invoke(null, "BuilderClockPost", builder);
            };
            Invoke(p, "UpdateAdvanced");
            Assert(builder.finishCalls == 1 && builder.building && TimeControler.main.currentCountdownMinutes == 90 && TimeControler.inProgress, "new job completed/replaced in old callback");
        });
        Test("instant_craft_completes_the_whole_order_and_keeps_native_cost_callbacks", () =>
        {
            var p = Plugin(); Flags(p)[30] = true; IEnumerator routine = Craft(p, 3, 10);
            Assert(!routine.MoveNext(), "small order not completed in first step"); Invoke(p, "UpdateAdvanced");
            Assert(CraftingManager.main.outputs == 3 && CraftingManager.main.ingredients == 6 && CraftingManager.currentOrder.item.quantity == 0 && !TimeControler.inProgress && TimeControler.main.doneCalls == 1, "wrong outputs/costs/native completion");
        });
        Test("instant_craft_limits_work_per_frame_and_respects_pause", () =>
        {
            var p = Plugin(); Flags(p)[30] = true; IEnumerator routine = Craft(p, 60, 5);
            Assert(routine.MoveNext() && CraftingManager.main.outputs == 25, "unbounded frame work");
            Time.timeScale = 0; routine.MoveNext(); Assert(CraftingManager.main.outputs == 25, "progressed while paused");
            Time.timeScale = 1; Assert(routine.MoveNext(), "second burst missing"); Assert(!routine.MoveNext(), "last burst incomplete"); Invoke(p, "UpdateAdvanced");
            Assert(CraftingManager.main.outputs == 60 && !TimeControler.inProgress, "large order incomplete");
        });
        Test("disabling_instant_restores_the_remaining_native_countdown", () =>
        {
            var p = Plugin(); Flags(p)[30] = true; IEnumerator routine = Craft(p, 60, 5); routine.MoveNext();
            Assert(!TimeControler.main.armed, "countdown not suspended"); Invoke(p, "DisableAll");
            Assert(TimeControler.main.armed && TimeControler.main.currentCountdownMinutes == 175 && CraftingManager.main.outputs == 25, "remaining work not resumed");
            routine.MoveNext(); Assert(CraftingManager.main.outputs == 25, "instant remained active"); ((IDisposable)routine).Dispose();
        });
        Test("fast_craft_overrides_native_five_minute_minimum_per_item", () =>
        {
            var p = Plugin(); Flags(p)[13] = true; IEnumerator routine = Craft(p, 3, 5); Assert(routine.MoveNext(), "order ended early");
            Assert(CraftingManager.main.singleTiemMinutes == 1 && CraftingManager.main.allMinutesForCraftAnim == 3 && TimeControler.main.currentCountdownMinutes == 3 && TimeControler.main.armed, "five minute floor retained");
            Assert(CraftingManager.currentOrder.item.nextMinutesDone == 2 && CraftingManager.main.outputs == 0, "premature output"); ((IDisposable)routine).Dispose();
        });
        Test("native_zero_stack_limit_means_nine_hundred_ninety_nine", () =>
        {
            var p = Plugin(); Assert((int)Invoke(p, "NativeLimit", new ItemInfo {maxStack = 0}) == 999, "native zero convention lost");
        });
        Test("giver_identifies_copied_metadata_by_confirmed_item_name", () =>
        {
            var p = Plugin(); SelectWood(p); ItemsManager.main.inventoryItems = new[] {new InterfaceItem {Info = new ItemInfo {DisplayName = "different translation"}, Quantity = 5}};
            Invoke(p, "QueueGive", 10); for (int i = 0; i < 4; i++) Step(p, .3f, true);
            Assert(Read(p, "giveRequest") == null && ItemsManager.main.inventoryItems.Sum(x => x.Quantity) == 15, "copied metadata was not recognized");
        });
        Test("giver_does_not_submit_or_timeout_while_paused", () =>
        {
            var p = Plugin(); SelectWood(p); Invoke(p, "QueueGive", 50); Time.timeScale = 0; Step(p, 20, false);
            Assert(ItemsManager.main.submitted.Count == 0 && Read(p, "giveRequest") != null, "submitted during pause");
            Time.timeScale = 1; Step(p, .2f, false); Assert(ItemsManager.main.submitted.Count == 1, "did not resume");
        });
        Test("save_folder_comes_from_the_game_method", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); Invoke(p, "DiscoverSaveDirectory");
            Assert(Config<string>(p, "saveDirectory").Value == Path.GetFullPath(SaveingManager.main.path), "save path guessed");
        });
        Test("free_craft_avoids_the_workbench_box_fallback_only_inside_craft", () =>
        {
            var p = Plugin(); Flags(p)[14] = true; object[] outside = {0}; Invoke(null, "FreeCraftCountPost", outside); Assert((int)outside[0] == 0, "normal inventory query changed");
            object[] state = {false}; Invoke(null, "CraftScopePre", state); object[] inside = {0}; Invoke(null, "FreeCraftCountPost", inside); Assert((int)inside[0] == 1, "workbench fallback still active");
            Invoke(null, "CraftScopeFinal", null, state[0]); outside = new object[] {0}; Invoke(null, "FreeCraftCountPost", outside); Assert((int)outside[0] == 0, "scope leaked");
        });
        Test("native_fill_refreshes_the_changed_item_ui", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); var item = new InterfaceItem(); ItemsManager.main.inventoryItems = new[] {item}; Invoke(p, "FillStacksOnce");
            Assert(item.Quantity == 20 && item.drag.refreshes == 1 && ItemsManager.main.dirty == 1, "item UI not refreshed");
        });
        Test("fast_build_keeps_persistent_command_duration_unchanged", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); Flags(p)[12] = true; var command = new BuilderCommand {timeNeeded = 600};
            Invoke(null, "GeneralBuildPre", command); Assert(command.timeNeeded == 600, "saved progress denominator changed");
            object[] minutes = {600}; Invoke(null, "BuilderClockPre", minutes); Assert((int)minutes[0] == 1, "runtime duration was not shortened");
        });
        Test("trainer_mouse_blocks_down_held_up_inside_window", () =>
        {
            var p = Plugin(); Set(p, "open", true); Input.mousePosition = new Vector3 {x = 100, y = Screen.height - 100};
            Input.mouseDown.Add(0); Input.mouseHeld.Add(0); Assert(!(bool)Invoke(null, "GameMouseDown", 0) && !(bool)Invoke(null, "GameMouseHeld", 0), "click leaked");
            Time.frameCount++; Input.mouseDown.Clear(); Input.mouseHeld.Clear(); Input.mouseUp.Add(0); Assert(!(bool)Invoke(null, "GameMouseUp", 0), "release leaked");
        });
        Test("trainer_mouse_preserves_clicks_outside_or_when_disabled", () =>
        {
            var p = Plugin(); Set(p, "open", true); Input.mousePosition = new Vector3 {x = 2, y = 2}; Input.mouseDown.Add(0); Input.mouseHeld.Add(0);
            Assert((bool)Invoke(null, "GameMouseDown", 0), "outside click blocked");
            Time.frameCount++; Config<bool>(p, "blockClicksThroughWindow").Value = false; Input.mousePosition = new Vector3 {x = 100, y = Screen.height - 100};
            Assert((bool)Invoke(null, "GameMouseDown", 0), "disabled option blocked click");
        });
        Test("trainer_drag_release_stays_blocked_after_window_closes", () =>
        {
            var p = Plugin(); Set(p, "open", true); Input.mousePosition = new Vector3 {x = 100, y = Screen.height - 100}; Input.mouseDown.Add(0); Input.mouseHeld.Add(0);
            Invoke(null, "GameMouseDown", 0); Set(p, "open", false); Input.mousePosition = new Vector3 {x = 2, y = 2};
            Time.frameCount++; Input.mouseDown.Clear(); Input.mouseHeld.Clear(); Input.mouseUp.Add(0); Assert(!(bool)Invoke(null, "GameMouseUp", 0), "closing release leaked");
            Time.frameCount++; Input.mouseUp.Clear(); Invoke(p, "PollPointerCapture"); Time.frameCount++; Input.mouseDown.Add(0); Input.mouseHeld.Add(0);
            Assert((bool)Invoke(null, "GameMouseDown", 0), "capture never released");
        });
        Test("trainer_mouse_scroll_block_does_not_block_keyboard_axes", () =>
        {
            var p = Plugin(); Set(p, "open", true); Input.mousePosition = new Vector3 {x = 100, y = Screen.height - 100}; Input.held.Add(KeyCode.F9);
            Assert((float)Invoke(null, "GameAxis", "Mouse ScrollWheel") == 0 && (float)Invoke(null, "GameAxis", "Horizontal") == 1 && (bool)Invoke(null, "GameKey", KeyCode.F9), "axis/key scope wrong");
        });
        Test("trainer_native_ui_blocks_game_button_but_marks_pointer_over_ui", () =>
        {
            var p = Plugin(); Set(p, "open", true); Input.mousePosition = new Vector3 {x = 100, y = Screen.height - 100};
            object[] over = {-1, false}; Assert(!(bool)Invoke(null, "PointerOverUIPre", over) && (bool)over[1], "world UI check not blocked");
            object[] button = {0, true}; Assert(!(bool)Invoke(null, "UIMousePre", button) && !(bool)button[1], "underlying native UI click leaked");
        });
        Test("trainer_minimized_window_does_not_block_the_old_full_rectangle", () =>
        {
            var p = Plugin(); Set(p, "open", true); Set(p, "minimized", true); Input.mousePosition = new Vector3 {x = 100, y = Screen.height - 300}; Input.mouseDown.Add(0);
            Assert((bool)Invoke(null, "GameMouseDown", 0), "invisible old area blocked");
        });
        Test("input_transpiler_changes_mouse_calls_and_preserves_instruction_identity", () =>
        {
            var p = Plugin(); var instruction = new HarmonyLib.CodeInstruction {opcode = System.Reflection.Emit.OpCodes.Call, operand = typeof(Input).GetMethod("GetMouseButtonDown")};
            var code = (IEnumerable<HarmonyLib.CodeInstruction>)Invoke(null, "GuardInputTranspiler", (object)new[] {instruction}); var changed = code.Single();
            Assert(Object.ReferenceEquals(changed, instruction) && ((MethodInfo)changed.operand).Name == "GameMouseDown", "transpiler mapping/labels lost");
        });
        Test("native_ui_release_for_drag_started_outside_trainer_is_preserved", () =>
        {
            var p = Plugin(); Set(p, "open", true); Input.mousePosition = new Vector3 {x = 100, y = Screen.height - 100}; Input.mouseUp.Add(0);
            object[] up = {0, false}; Assert((bool)Invoke(null, "UIMouseUpPre", up), "external drag release swallowed");
        });
        Test("backpack_removes_only_selected_stack_with_native_partial_removal", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); var first = new InterfaceItem {Quantity = 20}; var selected = new InterfaceItem {Quantity = 12};
            ItemsManager.main.inventoryItems = new[] {first, selected}; Set(p, "selectedBackpackItem", selected);
            Invoke(p, "QueueDeleteBackpack", 3, false);
            Assert(first.Quantity == 20 && selected.Quantity == 9 && Object.ReferenceEquals(ItemsManager.main.lastRemoved, selected), "wrong stack or amount");
            Assert(selected.drag.refreshes == 1 && ItemsManager.main.dirty == 1 && ItemsManager.main.cash == 1, "native/UI refresh missing");
        });
        Test("backpack_full_stack_accepts_native_false_result_and_clears_selection", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); var selected = new InterfaceItem {Quantity = 8}; ItemsManager.main.inventoryItems = new[] {selected}; Set(p, "selectedBackpackItem", selected);
            Invoke(p, "QueueDeleteBackpack", 0, true);
            Assert(selected.Quantity == 0 && ItemsManager.main.inventoryItems.Length == 0 && Read(p, "selectedBackpackItem") == null, "full stack not removed");
            Assert(((string)Read(p, "message")).Contains("8"), "native false treated as failure");
        });
        Test("backpack_rejects_invalid_counts_and_items_outside_backpack", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); var selected = new InterfaceItem {Quantity = 2}; ItemsManager.main.inventoryItems = new[] {selected}; Set(p, "selectedBackpackItem", selected);
            foreach (int count in new[] {0, -1, 3}) { bool rejected = false; try { Invoke(p, "QueueDeleteBackpack", count, false); } catch (ArgumentOutOfRangeException) { rejected = true; } Assert(rejected, "bad amount accepted"); }
            selected.playerItem = false; bool outside = false; try { Invoke(p, "QueueDeleteBackpack", 1, false); } catch (InvalidOperationException) { outside = true; }
            Assert(outside && selected.Quantity == 2 && ItemsManager.main.removedCalls == 0, "foreign item removed");
        });
        Test("backpack_pending_backup_rejects_replaced_manager_and_changed_whole_stack", () =>
        {
            foreach (bool changeManager in new[] {false, true})
            {
                var p = Plugin(); Set(p, "knownGame", true); Config<bool>(p, "autoBackup").Value = true; Config<string>(p, "saveDirectory").Value = SaveFolder();
                var selected = new InterfaceItem {Quantity = 8}; var original = ItemsManager.main; original.inventoryItems = new[] {selected}; Set(p, "selectedBackpackItem", selected);
                Invoke(p, "QueueDeleteBackpack", 0, true);
                if (changeManager) ItemsManager.main = new ItemsManager(); else selected.Quantity = 7;
                FinishBackup(p); Assert(original.removedCalls == 0, "stale queued operation executed");
            }
        });
        Test("backpack_failed_backup_prevents_removal", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); Config<bool>(p, "autoBackup").Value = true; Config<string>(p, "saveDirectory").Value = Path.Combine(root, "missing");
            var item = new InterfaceItem {Quantity = 10}; ItemsManager.main.inventoryItems = new[] {item}; Set(p, "selectedBackpackItem", item);
            Invoke(p, "QueueDeleteBackpack", 1, false); FinishBackup(p); Assert(item.Quantity == 10 && ItemsManager.main.removedCalls == 0, "removed without backup");
        });
        Test("backpack_view_balances_layout_and_lists_live_player_stacks", () =>
        {
            var p = Plugin(); ItemsManager.main.inventoryItems = new[] {new InterfaceItem {Quantity = 4}, new InterfaceItem {Quantity = 0}, new InterfaceItem {playerItem = false}};
            Invoke(p, "RefreshBackpack", false); Assert(((ICollection)Read(p, "backpackRows")).Count == 1, "invalid rows shown");
            Set(p, "itemsView", 1); Invoke(p, "DrawItems", 300f); Assert(GUILayout.horizontal == 0 && GUILayout.scroll == 0, "layout scope leaked");
        });
        Test("enabled_options_restore_after_native_late_load_and_keep_numeric_values", () =>
        {
            var old = Plugin(); Flags(old)[9] = Flags(old)[11] = Flags(old)[15] = Flags(old)[29] = true;
            Config<int>(old, "capacity").Value = 2400; Config<float>(old, "moveMultiplier").Value = 2.5f; Invoke(old, "SaveSettings");
            var p = Restart(old); Step(p, 2, false); Assert(!Flags(p)[9] && !Flags(p)[29], "restored before load finished");
            Invoke(p, "SaveSettings"); Assert(Startup(p)[9].Value && Startup(p)[29].Value, "waiting preferences erased");
            SaveingManager.main.WasLoaded = true; Step(p, 1, false);
            Assert(Flags(p)[9] && Flags(p)[11] && Flags(p)[15] && Flags(p)[29], "selected options not restored");
            Assert(Status("CAPACITY").maxPoints == 2400 && MainPlayer.main.fWalkingSpeed == 10 && Status("STAMINA").points == 100, "saved numeric values not used");
        });
        Test("shutdown_cleanup_does_not_erase_enabled_selection", () =>
        {
            var old = Plugin(); Invoke(old, "Act", 9); Invoke(old, "Act", 5); Invoke(old, "Act", 1); Invoke(old, "OnDestroy");
            Assert(!Flags(old)[9] && !PrepperStatus.main.blocked && Time.timeScale == 1, "runtime not cleaned up");
            Assert(Startup(old)[9].Value && Startup(old)[5].Value && Startup(old)[1].Value, "shutdown overwrote preferences");
            var p = Restart(old); SaveingManager.main.WasLoaded = true; Step(p, 1, false);
            Assert(Flags(p)[9] && PrepperStatus.main.blocked && Time.timeScale == Config<float>(p, "speed").Value, "shutdown selection not restored");
        });
        Test("panic_cancels_pending_restore_and_persists_all_off", () =>
        {
            var old = Plugin(); Invoke(old, "Act", 9); Invoke(old, "Act", 1); var p = Restart(old);
            Input.down.Add(KeyCode.F12); Invoke(p, "Update"); Input.down.Clear(); SaveingManager.main.WasLoaded = true; Step(p, 1, false);
            Assert(!Flags(p)[9] && Time.timeScale == 1 && !Startup(p)[9].Value && !Startup(p)[1].Value, "panic restored pending options");
            var again = Restart(p); SaveingManager.main.WasLoaded = true; Step(again, 1, false); Assert(!Flags(again)[9], "panic not saved");
        });
        Test("remember_can_be_disabled_without_turning_off_live_cheats", () =>
        {
            var old = Plugin(); Invoke(old, "Act", 9); Invoke(old, "SetRememberEnabledOptions", false);
            Assert(Flags(old)[9] && !Startup(old)[9].Value, "disabled remembering altered live choice");
            var p = Restart(old); SaveingManager.main.WasLoaded = true; Step(p, 1, false); Assert(!Flags(p)[9], "disabled remembering restored a cheat");
        });
        Test("re_enabling_remember_saves_current_selection", () =>
        {
            var old = Plugin(); Invoke(old, "SetRememberEnabledOptions", false); Invoke(old, "Act", 9); Invoke(old, "SetRememberEnabledOptions", true);
            var p = Restart(old); SaveingManager.main.WasLoaded = true; Step(p, 1, false); Assert(Flags(p)[9], "current selection not remembered");
        });
        Test("one_shot_actions_and_temporary_pause_are_never_replayed", () =>
        {
            var old = Plugin(); foreach (string id in new[] {"Give", "Stacks", "Pauza", "Menu", "DisableAll"}) old.Config.Bind("StartupV1", id, true);
            Invoke(old, "Pause"); Invoke(old, "SaveSettings"); var p = Restart(old); SaveingManager.main.WasLoaded = true;
            var item = new InterfaceItem {Quantity = 1}; ItemsManager.main.inventoryItems = new[] {item}; Step(p, 1, false);
            Assert(Time.timeScale == 1 && item.Quantity == 1 && ItemsManager.main.submitted.Count == 0 && ItemsManager.main.removedCalls == 0, "one-shot or pause replayed");
        });
        Test("restore_waits_for_native_objects_and_unpaused_clock", () =>
        {
            var old = Plugin(); Invoke(old, "Act", 9); var p = Restart(old); SaveingManager.main.WasLoaded = true; MainPlayer.main = null;
            Step(p, 1, false); Assert(!Flags(p)[9] && Startup(p)[9].Value, "missing player accepted"); MainPlayer.main = new MainPlayer(); Time.timeScale = 0;
            Step(p, 1, false); Assert(!Flags(p)[9], "restored while paused/loading"); Time.timeScale = 1; Step(p, 1, false); Assert(Flags(p)[9], "restore never retried");
        });
        Test("manual_toggle_cancels_that_pending_startup_option", () =>
        {
            var old = Plugin(); Invoke(old, "Act", 9); var p = Restart(old); Invoke(p, "Act", 9); Invoke(p, "Act", 9);
            SaveingManager.main.WasLoaded = true; Step(p, 1, false); Assert(!Flags(p)[9] && !Startup(p)[9].Value, "manual off was undone by pending restore");
        });
        Test("unavailable_and_unapproved_experimental_modes_are_skipped", () =>
        {
            var old = Plugin(); Flags(old)[9] = Flags(old)[25] = true; Invoke(old, "SaveSettings"); var p = Restart(old); ((bool[])Read(p, "available"))[9] = false;
            SaveingManager.main.WasLoaded = true; Step(p, 1, false); Assert(!Flags(p)[9] && !Flags(p)[25], "unavailable or disallowed mode activated");
        });
        Test("profile_replaces_remembered_selection", () =>
        {
            var old = Plugin(); Invoke(old, "Act", 27); Invoke(old, "ApplyProfile", 1); var p = Restart(old); SaveingManager.main.WasLoaded = true; Step(p, 1, false);
            Assert(Flags(p)[9] && Flags(p)[11] && Flags(p)[12] && Flags(p)[13] && !Flags(p)[27], "profile selection not persisted");
        });
        Test("restoring_is_one_time_and_later_off_stays_off", () =>
        {
            var old = Plugin(); Invoke(old, "Act", 9); var p = Restart(old); SaveingManager.main.WasLoaded = true; Step(p, 1, false);
            Invoke(p, "Act", 9); Step(p, 2, false); Assert(!Flags(p)[9] && !Startup(p)[9].Value, "restore repeated after manual off");
        });
        Test("generatorless_power_supplies_receivers_without_source_objects", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); var a = new PowerReceiver(); var b = new PowerReceiver(); PowerManager.main.powerReceivers.AddRange(new[] {a,b});
            Invoke(p, "Act", 31); Assert(PowerManager.main.powerSources.Count == 0 && PowerManager.main.powerOn && a.hasPower && b.hasPower, "virtual supply missing");
            Assert(!(bool)Invoke(null, "GeneratorlessPowerPre", PowerManager.main), "native no-source calculation was not bypassed");
        });
        Test("generatorless_power_preserves_individual_off_toggles", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); var receiver = new PowerReceiver {powerToggleOn = false, on = false}; PowerManager.main.powerReceivers.Add(receiver); Invoke(p, "Act", 31);
            Assert(receiver.hasPower && !receiver.powerToggleOn && !receiver.on, "device manually switched off was forced on");
            Step(p, 1, false); Assert(receiver.turns == 1, "unchanged device callbacks repeated");
        });
        Test("generatorless_power_handles_reentry_and_new_receivers_via_snapshot", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); var a = new PowerReceiver(); var b = new PowerReceiver(); PowerManager.main.powerReceivers.Add(a);
            a.callback = () => { PowerManager.main.powerReceivers.Add(b); Assert(!(bool)Invoke(null, "GeneratorlessPowerPre", PowerManager.main), "reentry not guarded"); };
            Invoke(p, "Act", 31); Step(p, 1, false); Assert(a.hasPower && b.hasPower && a.turns == 1, "new receiver skipped or callback loop");
        });
        Test("disabling_virtual_power_recalculates_the_physical_grid", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); var r = new PowerReceiver(); PowerManager.main.powerReceivers.Add(r); Invoke(p, "Act", 31); Invoke(p, "Act", 31);
            Assert(!PowerManager.main.powerOn && !r.hasPower && PowerManager.main.nativeUpdates == 1, "native outage not restored");
            Assert((bool)Invoke(null, "GeneratorlessPowerPre", PowerManager.main), "native calculation still blocked");
        });
        Test("panic_turns_off_virtual_power_and_it_is_remembered_normally", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); PowerManager.main.powerReceivers.Add(new PowerReceiver()); Invoke(p, "Act", 31);
            Assert(Startup(p)[31].Value, "new option not persisted"); Invoke(p, "DisableAll"); Assert(!PowerManager.main.powerOn && !Startup(p)[31].Value, "panic did not disable virtual power");
        });
        Test("fuel_freeze_preserves_rates_and_only_scoped_decrements", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); Flags(p)[18] = true; var source = new PowerSource(); object[] scope = {source, null}; Invoke(null, "FuelUsePre", scope);
            object[] reduction = {source, 49f}; Invoke(null, "PreserveGeneratorFuelPre", reduction); Assert((float)reduction[1] == 50, "fuel decrease allowed");
            object[] recharge = {source, 70f}; Invoke(null, "PreserveGeneratorFuelPre", recharge); Assert((float)recharge[1] == 70, "recharge blocked");
            Invoke(null, "FuelUseFinal", null, scope[1]); object[] explicitChange = {source, 10f}; Invoke(null, "PreserveGeneratorFuelPre", explicitChange);
            Assert((float)explicitChange[1] == 10 && source.fuelUsePerDay == 24 && source.fuelUsePerSec == .5f, "native rates or manual change altered");
        });
        Test("fuel_scope_is_instance_specific_and_cleans_up_on_exception", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); Flags(p)[18] = true; var a = new PowerSource(); var b = new PowerSource(); object[] scope = {a,null}; Invoke(null, "FuelUsePre", scope);
            object[] different = {b,10f}; Invoke(null, "PreserveGeneratorFuelPre", different); Assert((float)different[1] == 10, "unrelated source changed");
            var error = new Exception("native failure"); Assert(Object.ReferenceEquals(Invoke(null, "FuelUseFinal", error, scope[1]), error), "native exception hidden");
            object[] after = {a,10f}; Invoke(null, "PreserveGeneratorFuelPre", after); Assert((float)after[1] == 10, "scope leaked");
        });
        Test("virtual_supply_also_prevents_existing_generator_consumption", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); Flags(p)[31] = true; var source = new PowerSource(); object[] scope = {source,null}; Invoke(null, "FuelUsePre", scope);
            object[] decrease = {source,float.NaN}; Invoke(null, "PreserveGeneratorFuelPre", decrease); Assert((float)decrease[1] == 50, "nonfinite fuel value entered generator"); Invoke(null, "FuelUseFinal", null, scope[1]);
        });
        Test("invalid_generator_loads_are_sanitized_without_changing_valid_loads", () =>
        {
            var p = Plugin(); foreach (float n in new[] {float.NaN,float.PositiveInfinity,float.NegativeInfinity}) { object[] a = {n}; Invoke(null, "FinitePowerLoadPre", a); Assert((float)a[0] == 0, "nonfinite load survived"); }
            object[] valid = {53f}; Invoke(null, "FinitePowerLoadPre", valid); Assert((float)valid[0] == 53, "valid load changed");
        });
        Test("new_power_hooks_require_inspected_binary_and_match_fixture", () =>
        {
            var p = Plugin(); ((bool[])Read(p, "available"))[18] = ((bool[])Read(p, "available"))[31] = false; Invoke(p, "InstallPowerPatches"); Assert(!((bool[])Read(p, "available"))[18] && !((bool[])Read(p, "available"))[31], "unknown game patched");
            Set(p, "knownGame", true); Invoke(p, "InstallPowerPatches"); Assert(((bool[])Read(p, "available"))[18] && ((bool[])Read(p, "available"))[31], "power hook contracts failed");
        });
        Test("delete_key_removes_selected_stack_only_in_backpack_view", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); Set(p, "open", true); Set(p, "itemsView", 1); var first = new InterfaceItem {Quantity = 20}; var selected = new InterfaceItem {Quantity = 5};
            ItemsManager.main.inventoryItems = new[] {first,selected}; Set(p, "selectedBackpackItem", selected); Input.mousePosition = new Vector3 {x = 100,y = Screen.height - 100}; Input.down.Add(KeyCode.Delete);
            Assert((bool)Invoke(p, "HandleBackpackDeleteKey") && selected.Quantity == 0 && first.Quantity == 20, "Delete did not remove the selected stack");
        });
        Test("delete_key_ignores_text_entry_other_views_and_pointer_outside", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); Set(p, "open", true); Set(p, "itemsView", 1); var item = new InterfaceItem {Quantity = 5}; ItemsManager.main.inventoryItems = new[] {item}; Set(p, "selectedBackpackItem", item);
            Input.down.Add(KeyCode.Delete); Input.mousePosition = new Vector3 {x = 100,y = Screen.height - 100};
            foreach (string focus in new[] {"MrPrepperPlus.BackpackSearch","MrPrepperPlus.BackpackAmount"}) { GUI.focusedControlName = focus; Assert(!(bool)Invoke(p, "HandleBackpackDeleteKey"), "Delete removed while typing"); }
            GUI.focusedControlName = ""; Set(p, "itemsView", 0); Assert(!(bool)Invoke(p, "HandleBackpackDeleteKey"), "wrong view accepted"); Set(p, "itemsView", 1); Input.mousePosition = new Vector3(); Assert(!(bool)Invoke(p, "HandleBackpackDeleteKey") && item.Quantity == 5, "outside pointer accepted");
        });
        Test("backpack_delete_is_independent_of_click_guard_setting", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); Set(p, "open", true); Set(p, "itemsView", 1); Config<bool>(p, "blockClicksThroughWindow").Value = false;
            var item = new InterfaceItem {Quantity = 5}; ItemsManager.main.inventoryItems = new[] {item}; Set(p, "selectedBackpackItem", item); Input.mousePosition = new Vector3 {x = 100,y = Screen.height - 100}; Input.down.Add(KeyCode.Delete);
            Assert((bool)Invoke(p, "HandleBackpackDeleteKey") && item.Quantity == 0, "click guard setting disabled Delete");
        });
        Test("current_room_light_works_without_lamps_or_power", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); var room = LightRoom(.05f); MainPlayer.main.hRooms.Add(room); Invoke(p, "Act", 32);
            Assert(room.bFakeTurnedOnLamps && RoomMaterial(room).color.r == .4f && PowerManager.main.powerSources.Count == 0, "room not lit independently");
        });
        Test("room_light_follows_latest_room_and_restores_previous_colors", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); var first = LightRoom(.05f); var second = LightRoom(.15f); MainPlayer.main.hRooms.Add(first); Invoke(p, "Act", 32);
            MainPlayer.main.hRooms.Add(second); Invoke(null, "PlayerRoomChangedPost");
            Assert(RoomMaterial(first).color.r == .05f && !first.bFakeTurnedOnLamps && RoomMaterial(second).color.r == .4f, "previous room remained overridden");
        });
        Test("leaving_all_rooms_restores_light_and_original_fake_lamp_flag", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); var room = LightRoom(.11f); room.bFakeTurnedOnLamps = true; MainPlayer.main.hRooms.Add(room); Invoke(p, "Act", 32);
            MainPlayer.main.hRooms.Clear(); Invoke(null, "PlayerRoomChangedPost");
            Assert(RoomMaterial(room).color.r == .11f && room.bFakeTurnedOnLamps && Read(p, "illuminatedRoom") == null, "outside transition lost original state");
        });
        Test("room_light_panic_restores_materials_and_clears_remembered_flag", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); var room = LightRoom(.08f); MainPlayer.main.hRooms.Add(room); Invoke(p, "Act", 32); Invoke(p, "DisableAll");
            Assert(RoomMaterial(room).color.r == .08f && !room.bFakeTurnedOnLamps && !Startup(p)[32].Value, "panic did not clean lighting");
        });
        Test("brightness_changes_are_clamped_and_unchanged_ticks_do_not_rebuild_materials", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); var room = LightRoom(.05f); MainPlayer.main.hRooms.Add(room); Invoke(p, "Act", 32); int calls = room.ambientCalls;
            Invoke(p, "UpdateRoomLighting"); Assert(room.ambientCalls == calls, "unchanged tick rewrote whole room");
            Config<float>(p, "roomLightBrightness").Value = .8f; Invoke(p, "UpdateRoomLighting"); Assert(RoomMaterial(room).color.r == .8f, "brightness not applied");
            Config<float>(p, "roomLightBrightness").Value = float.NaN; Invoke(p, "UpdateRoomLighting"); Assert(RoomMaterial(room).color.r == .4f, "NaN reached shader");
        });
        Test("native_ambient_change_is_the_new_restore_baseline", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); var room = LightRoom(.05f); MainPlayer.main.hRooms.Add(room); Invoke(p, "Act", 32);
            object[] args = {room,new Color(.2f,.2f,.2f,1)}; Invoke(null, "RoomAmbientLightPre", args);
            typeof(RoomManager).GetMethod("SetRoomAmbientLight", F).Invoke(room,new[] {args[1]});
            Assert(RoomMaterial(room).color.r == .4f, "native update removed active lighting"); Invoke(p, "Act", 32); Assert(RoomMaterial(room).color.r == .2f, "new native baseline lost");
        });
        Test("new_room_materials_are_captured_when_native_content_changes", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); var room = LightRoom(.05f); MainPlayer.main.hRooms.Add(room); Invoke(p, "Act", 32);
            var added = new Material {color = new Color(.2f,.2f,.2f,1)}; room.transform.children.Add(new MeshRenderer {materials = new[] {added}});
            Invoke(null, "RoomLightChangedPost", room); Invoke(p, "UpdateRoomLighting"); Assert(added.color.r == .4f, "new mesh not lit"); Invoke(p, "Act", 32);
            Assert(RoomMaterial(room).color.r == .05f && added.color.r == .2f, "material baselines mixed");
        });
        Test("external_shader_change_is_preserved_on_disable", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); var room = LightRoom(.05f); MainPlayer.main.hRooms.Add(room); Invoke(p, "Act", 32);
            RoomMaterial(room).color = new Color(.9f,.8f,.7f,1); Invoke(p, "Act", 32); Assert(RoomMaterial(room).color.r == .9f, "external shader color overwritten");
        });
        Test("room_light_selection_and_brightness_survive_restart", () =>
        {
            var old = Plugin(); Set(old, "knownGame", true); Config<float>(old, "roomLightBrightness").Value = .7f; Invoke(old, "Act", 32);
            var p = Restart(old); var room = LightRoom(.05f); MainPlayer.main.hRooms.Add(room); SaveingManager.main.WasLoaded = true; Step(p, 1, false);
            Assert(Flags(p)[32] && RoomMaterial(room).color.r == .7f, "room lighting settings not restored");
        });
        Test("room_light_hooks_reject_unknown_game_and_accept_native_shaped_fixture", () =>
        {
            var p = Plugin(); ((bool[])Read(p, "available"))[32] = false; Invoke(p, "InstallRoomLightPatches"); Assert(!((bool[])Read(p, "available"))[32], "unknown game accepted");
            Set(p, "knownGame", true); Invoke(p, "InstallRoomLightPatches"); Assert(((bool[])Read(p, "available"))[32], "room hook contract missing");
        });
        Test("separate_item_renderers_are_lit_and_restored_with_the_room", () =>
        {
            var p = Plugin(); Set(p, "knownGame", true); var room = LightRoom(.05f); room.transform.position = new Vector3 {y = -2};
            var material = new Material {color = new Color(.2f,.3f,.4f,1)}; var renderer = new Renderer {materials = new[] {material},bounds = new Bounds {center = new Vector3 {y = -.4f}}}; renderer.transform.position = new Vector3 {y = -.5f};
            room.dItems[new GameObject {component = new Item {hMeshRenderers = new[] {renderer}}}] = 1; MainPlayer.main.hRooms.Add(room); Invoke(p, "Act", 32);
            Assert(material.color.r == .4f, "separate item not illuminated"); Invoke(p, "Act", 32); Assert(material.color.r == .2f && material.color.g == .3f, "separate item color not restored");
        });
        Test("unstuck_finishes_only_transient_dialogue_state_and_restores_controls", () =>
        {
            var p = Plugin(); EnableRecovery(p); var dialogue = new Characters.Dialogue(); Characters.DialogueUI.Instance.currentDialogue = dialogue;
            MainCamera.main.cMoveCameraSmoothly = new List<int> {1}.GetEnumerator(); Invoke(p, "UnstuckDialogue");
            Assert(dialogue.Finished && dialogue.finishes == 1 && !dialogue.WasDisplayed && dialogue.rewards == 0, "quest/display history changed");
            Assert(!MainPlayer.main.inputBlocked && !MainCamera.main.bBlockCamera && !MainCamera.main.bBlockInput && MainCamera.main.cMoveCameraSmoothly == null, "controls still blocked");
            Assert(!PrepperStatus.main.noInteruptionsMode && !TimeControler.main.blockInput && BuffsManager.main.removed.Contains(BuffType.KeepCalm), "story state retained");
        });
        Test("unstuck_recovers_last_tracked_dialogue_when_ui_target_is_already_null", () =>
        {
            var p = Plugin(); EnableRecovery(p); var dialogue = new Characters.Dialogue(); Invoke(null, "RecoveryDialogueTargetPost", dialogue); Invoke(p, "UnstuckDialogue");
            Assert(dialogue.Finished && dialogue.finishes == 1 && Characters.DialogueUI.Instance.currentDialogue == null, "orphaned dialogue not cleaned");
        });
        Test("recovered_dialogue_late_callbacks_are_blocked_but_fresh_dialogue_can_start", () =>
        {
            var p = Plugin(); EnableRecovery(p); var dialogue = new Characters.Dialogue(); Characters.DialogueUI.Instance.currentDialogue = dialogue; Invoke(p, "UnstuckDialogue");
            Assert(!(bool)Invoke(null, "RecoveredUICallbackPre", (Action)dialogue.LateCallback) && !(bool)Invoke(null, "RecoveredDialogueCallPre", dialogue), "late callback allowed to relock controls");
            var other = new Characters.Dialogue(); Assert((bool)Invoke(null, "RecoveredUICallbackPre", (Action)other.LateCallback), "different dialogue blocked");
            Invoke(null, "RecoveryDialogueShowPre", dialogue); Assert((bool)Invoke(null, "RecoveredUICallbackPre", (Action)dialogue.LateCallback), "fresh reuse of dialogue blocked");
        });
        Test("repeating_unstuck_does_not_repeat_dialogue_rewards_or_finish", () =>
        {
            var p = Plugin(); EnableRecovery(p); var dialogue = new Characters.Dialogue(); Characters.DialogueUI.Instance.currentDialogue = dialogue; Invoke(null, "RecoveryDialogueTargetPost", dialogue);
            Invoke(p, "UnstuckDialogue"); Invoke(p, "UnstuckDialogue"); Assert(dialogue.finishes == 1 && dialogue.rewards == 0, "completion repeated");
        });
        Test("unstuck_preserves_active_work_and_its_countdown", () =>
        {
            var p = Plugin(); EnableRecovery(p); TimeControler.main.StartCountdown(30); Time.timeScale = 3; Invoke(p, "UnstuckDialogue");
            Assert(TimeControler.inProgress && TimeControler.main.currentCountdownMinutes == 30 && TimeControler.main.stops == 0 && Time.timeScale == 3, "active work interrupted");
        });
        Test("unstuck_preserves_trainer_turbo_and_manual_pause", () =>
        {
            var p = Plugin(); EnableRecovery(p); Invoke(p, "Act", 1); Invoke(p, "UnstuckDialogue"); Assert(Time.timeScale == 3 && (bool)Read(p, "turbo"), "turbo lost");
            Invoke(p, "Act", 7); Invoke(p, "UnstuckDialogue"); Assert(Time.timeScale == 0 && (bool)Read(p, "paused"), "manual pause lost");
        });
        Test("reentry_snapshots_live_state_then_reloads_exact_additive_scene_without_disk_load", () =>
        {
            var p = Plugin(); EnableRecovery(p); var item = new InterfaceItem {Quantity = 23}; ItemsManager.main.inventoryItems = new[] {item}; object data = SaveingManager.main.data;
            ScheduleReentry(p); Assert(LoadingScreen.main.reentries == 0, "reentry did not wait for cleanup"); Step(p, .3f, false);
            Assert(RecoveryTrace.steps.SequenceEqual(new[] {"snapshot","load"}) && LoadingScreen.main.lastScene == "ForestCabin", "wrong snapshot order or scene");
            Assert(SaveingManager.main.loads == 0 && SaveingManager.main.fileWrites == 0 && LoadingScreen.main.fullLoads == 0 && Object.ReferenceEquals(data, SaveingManager.main.data) && item.Quantity == 23, "old save loaded or current inventory replaced");
        });
        Test("reentry_is_unavailable_at_home", () =>
        {
            var p = Plugin(); EnableRecovery(p); LocationManager.main.id = 0; bool rejected = false; try { Invoke(p, "ArmLocationReentry"); } catch (InvalidOperationException) { rejected = true; }
            Assert(rejected && LoadingScreen.main.fullLoads == 0 && SaveingManager.main.gathers == 0, "home reentry fell back to old save");
        });
        Test("reentry_confirmation_rejects_changed_location", () =>
        {
            var p = Plugin(); EnableRecovery(p); Invoke(p, "ArmLocationReentry"); UnityEngine.SceneManagement.SceneManager.scenes[1] = new UnityEngine.SceneManagement.Scene {name = "AnotherLocation",isLoaded = true};
            bool rejected = false; try { Invoke(p, "ConfirmLocationReentry"); } catch (InvalidOperationException) { rejected = true; } Assert(rejected && LoadingScreen.main.reentries == 0, "stale confirmation accepted");
        });
        Test("reentry_rejects_loading_and_active_inventory_operations", () =>
        {
            var p = Plugin(); EnableRecovery(p); LoadingScreen.main.bIsCurrentlyLoading = true; bool rejected = false; try { Invoke(p, "ArmLocationReentry"); } catch (InvalidOperationException) { rejected = true; }
            Assert(rejected, "concurrent loading accepted"); LoadingScreen.main.bIsCurrentlyLoading = false; SelectWood(p); Invoke(p, "QueueGive", 10); rejected = false;
            try { Invoke(p, "ArmLocationReentry"); } catch (InvalidOperationException) { rejected = true; } Assert(rejected, "inventory operation not protected");
        });
        Test("f12_cancels_queued_reentry_before_snapshot", () =>
        {
            var p = Plugin(); EnableRecovery(p); ScheduleReentry(p); Invoke(p, "DisableAll"); Step(p, .3f, false);
            Assert(LoadingScreen.main.reentries == 0 && SaveingManager.main.gathers == 0 && Read(p, "pendingReentry") == null, "panic did not cancel queued action");
        });
        Test("resumed_native_dialogue_cancels_reentry_without_skipping_it", () =>
        {
            var p = Plugin(); EnableRecovery(p); ScheduleReentry(p); var next = new Characters.Dialogue(); Characters.DialogueUI.Instance.currentDialogue = next; Step(p, .3f, false);
            Assert(LoadingScreen.main.reentries == 0 && SaveingManager.main.gathers == 0 && !next.Finished && Object.ReferenceEquals(Characters.DialogueUI.Instance.currentDialogue,next), "resumed scene was skipped");
        });
        Test("reentry_completion_restores_current_selected_time_mode", () =>
        {
            var p = Plugin(); EnableRecovery(p); Invoke(p, "Act", 1); ScheduleReentry(p); Step(p, .3f, false); LoadingScreen.main.Complete(); Step(p, .6f, false);
            Assert(Time.timeScale == 3 && Read(p, "pendingReentry") == null, "selected time mode not restored");
        });
        Test("failed_live_snapshot_prevents_location_reload", () =>
        {
            var p = Plugin(); EnableRecovery(p); SaveingManager.main.failGather = true; ScheduleReentry(p); Step(p, .3f, false);
            Assert(LoadingScreen.main.reentries == 0 && Read(p, "pendingReentry") == null && SaveingManager.main.fileWrites == 0, "reload ran after failed snapshot");
        });
        Test("changed_game_context_stops_post_reload_adjustments", () =>
        {
            var p = Plugin(); EnableRecovery(p); ScheduleReentry(p); Step(p, .3f, false); SaveingManager.main = new SaveingManager(); Time.timeScale = 2; Step(p, .6f, false);
            Assert(Read(p, "pendingReentry") == null && Time.timeScale == 2, "foreign context time overwritten");
        });
        Test("recovery_support_rejects_uninspected_binary", () =>
        {
            var p = Plugin(); Invoke(p, "InstallRecoverySupport"); Assert(!(bool)Read(p, "recoveryReady") && !(bool)Read(p, "reentryReady"), "unknown game recovery enabled");
        });
        Test("stale_ui_callback_stays_cancelled_after_the_same_dialogue_is_reused", () =>
        {
            var p = Plugin(); EnableRecovery(p); var dialogue = new Characters.Dialogue(); Characters.DialogueUI.Instance.currentDialogue = dialogue;
            object[] before = {(Action)dialogue.LateCallback}; Invoke(null, "WrapRecoveryUICallbackPre", before); Invoke(p, "UnstuckDialogue"); Invoke(null, "RecoveryDialogueShowPre", dialogue);
            Assert(!(bool)Invoke(null, "RecoveredUICallbackPre", before[0]), "old callback rearmed with same dialogue"); ((Action)before[0])(); Assert(dialogue.rewards == 0, "stale callback ran");
            object[] after = {(Action)dialogue.LateCallback}; Invoke(null, "WrapRecoveryUICallbackPre", after); Assert((bool)Invoke(null, "RecoveredUICallbackPre", after[0]), "fresh callback blocked");
        });
        Test("unstuck_restores_clock_target_needed_for_new_dialogue_clicks", () =>
        {
            var p = Plugin(); EnableRecovery(p); Time.timeScale = 0; TimeControler.main.targetTimeScale = 0; Invoke(p, "UnstuckDialogue");
            Assert(Time.timeScale == 1 && TimeControler.main.targetTimeScale == 1 && !TimeControler.main.blockTimeScaleChange, "dialogue click clock gate stayed closed");
        });

        Test("calendar_exact_month_day_and_time_without_inventory_or_work_simulation", () =>
        {
            var p=Plugin(); EnableCalendar(p); ItemsManager.main.inventoryItems=new[]{new InterfaceItem{Quantity=23}};
            Jump(p,2,7,15,34);
            Assert(TimeControler.realTime.days==36 && TimeControler.realTime.hours==15 && TimeControler.realTime.minutes==34,"wrong target date");
            Assert(TimeControler.main.toGoToTime.ToMinutes()==TimeControler.realTime.ToMinutes() && TimeControler.main.realTimeText.text=="1534" && TimeControler.main.toGoToTimeText.text=="1534","stale clock");
            Assert(TimeControler.main.lastTickRealTime==Time.time && CalendarManager.main.monthMod==0 && CalendarManager.main.checks==1 && CalendarManager.main.newDay,"calendar/light not refreshed");
            Assert(ItemsManager.main.inventoryItems[0].Quantity==23 && SaveingManager.main.fileWrites==0 && TimeControler.main.doneCalls==0 && SleepManager.main.manualSleeps==0,"jump simulated work or saved");
        });
        Test("calendar_thirty_day_month_boundary", () =>
        {
            var p=Plugin(); EnableCalendar(p); Jump(p,1,30); Assert(TimeControler.realTime.days==29,"day 30 off by one");
            Jump(p,2,1); Assert(TimeControler.realTime.days==30,"next month off by one");
        });
        Test("calendar_midnight_belongs_to_preceding_day_until_0300", () =>
        {
            var p=Plugin(); EnableCalendar(p); Jump(p,1,30,2,59); Assert(TimeControler.realTime.days==30,"02:59 wrong calendar date");
            string caption=(string)Invoke(p,"CalendarCaption",Invoke(p,"ReadCalendarStamp")); Assert(caption.Contains("dzień 30"),"calendar caption disagrees");
            Jump(p,1,30,3); Assert(TimeControler.realTime.days==29,"03:00 wrong calendar date");
            Jump(p,1,1,0); Assert(TimeControler.realTime.days==1,"first calendar day at midnight wrong");
        });
        Test("calendar_backward_jump_keeps_inventory_and_does_not_load_old_save", () =>
        {
            var p=Plugin(); EnableCalendar(p); TimeControler.realTime=new TimeControler.DayTime{days=80,hours=17}; object data=SaveingManager.main.data;
            Jump(p,1,3,9); Assert(TimeControler.realTime.days==2 && Object.ReferenceEquals(data,SaveingManager.main.data) && SaveingManager.main.loads==0,"rewound game instead of date");
        });
        Test("calendar_invalid_inputs_reject_without_mutation", () =>
        {
            foreach(var values in new[]{new[]{0,1,6,0},new[]{1001,1,6,0},new[]{1,0,6,0},new[]{1,31,6,0},new[]{1,1,-1,0},new[]{1,1,24,0},new[]{1,1,6,60}})
            { var p=Plugin(); EnableCalendar(p); JumpTarget(p,values[0],values[1],values[2],values[3]); Rejected(()=>Invoke(p,"ArmDayJump")); Assert(TimeControler.realTime.days==0,"invalid date mutated clock"); }
            var q=Plugin(); EnableCalendar(q); Set(q,"jumpMonth","99999999999999999999"); Rejected(()=>Invoke(q,"ArmDayJump"));
        });
        Test("calendar_day_buttons_clamp_and_cross_months", () =>
        {
            var p=Plugin(); EnableCalendar(p); JumpTarget(p,1,30); Invoke(p,"ShiftCalendarDay",1); Assert((string)Read(p,"jumpMonth")=="2" && (string)Read(p,"jumpDay")=="1","next month not selected");
            JumpTarget(p,1,1); Invoke(p,"ShiftCalendarDay",-1); Assert((string)Read(p,"jumpDay")=="1","negative date selected");
            JumpTarget(p,1000,30); Invoke(p,"ShiftCalendarDay",7); Assert((string)Read(p,"jumpMonth")=="1000" && (string)Read(p,"jumpDay")=="30","upper bound exceeded");
        });
        Test("calendar_confirmation_rejects_edited_target_and_expiry", () =>
        {
            var p=Plugin(); EnableCalendar(p); JumpTarget(p,2,3); Invoke(p,"ArmDayJump"); JumpTarget(p,2,4); Rejected(()=>Invoke(p,"ConfirmDayJump")); Assert(TimeControler.realTime.days==0,"edited target applied");
            Invoke(p,"ArmDayJump"); Time.realtimeSinceStartup+=21; Rejected(()=>Invoke(p,"ConfirmDayJump")); Assert(TimeControler.realTime.days==0,"expired action applied");
        });
        Test("calendar_confirmation_rejects_new_save_and_new_location", () =>
        {
            var p=Plugin(); EnableCalendar(p); JumpTarget(p,2,3); Invoke(p,"ArmDayJump"); SaveingManager.main.data=new PlayerData(); Rejected(()=>Invoke(p,"ConfirmDayJump"));
            Invoke(p,"ArmDayJump"); LocationManager.main.id++; Rejected(()=>Invoke(p,"ConfirmDayJump")); Assert(TimeControler.realTime.days==0,"stale session target applied");
        });
        Test("calendar_and_manual_save_refuse_story_loading_sleep_and_work", () =>
        {
            foreach(string guard in new[]{"loading","story","sleep","work","craft","input","dialogue","inspection","panel","notloaded","forcedeath","cutscene"})
            {
                var p=Plugin(); EnableCalendar(p);
                switch(guard){case "loading":LoadingScreen.main.bIsCurrentlyLoading=true;break;case "story":SaveingManager.main.fakeTimeMode=true;break;case "sleep":SleepManager.main.state=SleepManager.State.sleeping;break;case "work":TimeControler.inProgress=true;break;case "craft":CraftingManager.craftingInProgress=true;break;case "input":MainPlayer.main.inputBlocked=true;break;case "dialogue":Characters.DialogueUI.Instance.currentDialogue=new Characters.Dialogue();break;case "inspection":AgentInvestigating.Instance.Investigating=true;break;case "panel":InventoryManager.main.centered=true;break;case "notloaded":SaveingManager.main.WasLoaded=false;break;case "forcedeath":MainPlayer.main.ForceDie=true;break;case "cutscene":PrepperStatus.main.noInteruptionsMode=true;break;}
                Rejected(()=>Invoke(p,"ArmDayJump")); Rejected(()=>Invoke(p,"SaveNow")); Assert(SaveingManager.main.fileWrites==0 && TimeControler.realTime.days==0,"guard failed: "+guard);
            }
        });
        Test("calendar_f12_cancels_prepared_jump_and_does_not_undo_applied_date", () =>
        {
            var p=Plugin(); EnableCalendar(p); JumpTarget(p,2,3); Invoke(p,"ArmDayJump"); Invoke(p,"DisableAll"); Rejected(()=>Invoke(p,"ConfirmDayJump"));
            Jump(p,2,3); Invoke(p,"DisableAll"); Assert(TimeControler.realTime.days==32,"panic reverted already applied date");
        });
        Test("calendar_preserves_manual_pause_turbo_and_physics_step", () =>
        {
            var p=Plugin(); EnableCalendar(p); Invoke(p,"Act",1); float fixedStep=Time.fixedDeltaTime; Jump(p,3,2); Assert(Time.timeScale==3 && Time.fixedDeltaTime==fixedStep && (bool)Read(p,"turbo"),"turbo changed");
            Invoke(p,"Act",7); Jump(p,3,4); Assert(Time.timeScale==0 && (bool)Read(p,"paused"),"pause changed");
        });
        Test("calendar_failed_clock_refresh_rolls_back_date_and_target", () =>
        {
            var p=Plugin(); EnableCalendar(p); TimeControler.main.toGoToTime=new TimeControler.DayTime{days=1,hours=4}; int target=TimeControler.main.toGoToTime.ToMinutes();
            JumpTarget(p,2,3); Invoke(p,"ArmDayJump"); TimeControler.main.failLightOnce=true; bool failed=false; try{Invoke(p,"ConfirmDayJump");}catch(Exception e){failed=e.GetBaseException() is IOException;}
            Assert(failed && TimeControler.realTime.days==0 && TimeControler.realTime.hours==23 && TimeControler.main.toGoToTime.ToMinutes()==target && TimeControler.main.dayChanges==0,"partial clock mutation left behind");
        });
        Test("calendar_unknown_revision_and_changed_month_length_are_rejected", () =>
        {
            var p=Plugin(); Invoke(p,"InstallCalendarSupport"); Invoke(p,"InstallManualSaveSupport"); Assert(!(bool)Read(p,"calendarReady") && !(bool)Read(p,"manualSaveReady"),"unknown binary accepted");
            EnableCalendar(p); CalendarManager.main.daysInMonth=31; Rejected(()=>Invoke(p,"ArmDayJump"));
        });
        Test("manual_save_captures_current_state_keeps_previous_file_and_does_not_sleep", () =>
        {
            var p=Plugin(); EnableCalendar(p); string folder=SaveFolder(); SaveingManager.main.path=folder; string path=Path.Combine(folder,"slot1.prp"); File.WriteAllText(path,"previous-save");
            TimeControler.realTime=new TimeControler.DayTime{days=16,hours=14,minutes=22}; Invoke(p,"SaveNow");
            Assert(RecoveryTrace.steps.SequenceEqual(new[]{"snapshot","write"}) && SaveingManager.main.fileWrites==1 && File.ReadAllText(path)==(16*1440+14*60+22)+":True","live state not serialized as mid-day save");
            Assert(File.ReadAllText((string)Read(p,"lastManualSaveBackup"))=="previous-save" && TimeControler.realTime.days==16 && TimeControler.realTime.hours==14 && SleepManager.main.manualSleeps==0 && SaveingManager.main.loads==0,"save changed day or lost previous file");
        });
        Test("manual_save_after_calendar_jump_uses_new_date", () =>
        {
            var p=Plugin(); EnableCalendar(p); SaveingManager.main.path=SaveFolder(); Jump(p,2,8,10,15); Invoke(p,"SaveNow");
            Assert(SaveingManager.main.data.dayTime.days==37 && SaveingManager.main.data.dayTime.hours==10 && SaveingManager.main.fileWrites==1,"jumped date not captured");
        });
        Test("manual_save_preserves_pause_and_cheat_selection", () =>
        {
            var p=Plugin(); EnableCalendar(p); SaveingManager.main.path=SaveFolder(); Invoke(p,"Act",7); Flags(p)[31]=true; Invoke(p,"SaveNow");
            Assert(Time.timeScale==0 && Flags(p)[31] && (bool)Read(p,"paused"),"save changed trainer selection");
        });
        Test("manual_save_gather_failure_does_not_overwrite_file_or_claim_success", () =>
        {
            var p=Plugin(); EnableCalendar(p); SaveingManager.main.path=SaveFolder(); string path=Path.Combine(SaveingManager.main.path,"slot1.prp");File.WriteAllText(path,"before"); SaveingManager.main.failGather=true;
            bool failed=false;try{Invoke(p,"SaveNow");}catch(IOException){failed=true;} Assert(failed && File.ReadAllText(path)=="before" && SaveingManager.main.fileWrites==0 && !(bool)Read(p,"manualSaveBusy") && (int)Read(p,"manualSaves")==0 && !SaveingManager.main.data.IsNapSave,"failed gather affected save");
        });
        Test("manual_save_write_failure_keeps_recovery_copy_and_unlocks_button", () =>
        {
            var p=Plugin(); EnableCalendar(p); SaveingManager.main.path=SaveFolder(); string path=Path.Combine(SaveingManager.main.path,"slot1.prp");File.WriteAllText(path,"before");SaveingManager.main.failWrite=true;
            bool failed=false;try{Invoke(p,"SaveNow");}catch(IOException){failed=true;} Assert(failed && File.ReadAllText((string)Read(p,"lastManualSaveBackup"))=="before" && !(bool)Read(p,"manualSaveBusy") && (int)Read(p,"manualSaves")==0,"write failure not handled");
        });
        Test("manual_save_rejects_invalid_slot_and_backup_failure_before_native_write", () =>
        {
            var p=Plugin(); EnableCalendar(p); SaveingManager.main.saveName="../backup.sav"; Rejected(()=>Invoke(p,"SaveNow"));
            SaveingManager.main.saveName="slot1.prp"; SaveingManager.main.path=SaveFolder();File.WriteAllText(Path.Combine(SaveingManager.main.path,"slot1.prp"),"before"); string blocked=Path.Combine(root,"blocked-root");File.WriteAllText(blocked,"file");BepInEx.Paths.BepInExRootPath=blocked;
            bool failed=false;try{Invoke(p,"SaveNow");}catch(IOException){failed=true;} Assert(failed && SaveingManager.main.fileWrites==0,"write ran without prior backup");
        });
        Test("manual_save_is_one_shot_and_has_double_click_guard", () =>
        {
            var p=Plugin(); EnableCalendar(p);SaveingManager.main.path=SaveFolder();Invoke(p,"SaveNow"); Rejected(()=>Invoke(p,"SaveNow")); Step(p,2,false);
            Assert(SaveingManager.main.fileWrites==1,"save automatically repeated"); Invoke(p,"SaveNow"); Assert(SaveingManager.main.fileWrites==2,"explicit second save refused");
        });
        Test("calendar_and_manual_save_wait_for_native_async_save_then_release", () =>
        {
            var p=Plugin(); EnableCalendar(p); object[] args={new List<int>{1,2}.GetEnumerator()}; Invoke(null,"NativeSaveRoutinePost",args); var routine=(IEnumerator)args[0];
            Rejected(()=>Invoke(p,"ArmDayJump")); Rejected(()=>Invoke(p,"SaveNow")); while(routine.MoveNext()){} Invoke(p,"ArmDayJump");
            Assert(((HashSet<object>)Read(p,"nativeSaveRoutines")).Count==0,"completed native save stayed busy");
        });
        Test("native_save_tracker_disposal_before_first_move_does_not_leave_busy_state", () =>
        {
            var p=Plugin();EnableCalendar(p);object[] args={new List<int>{1}.GetEnumerator()};Invoke(null,"NativeSaveRoutinePost",args);((IDisposable)args[0]).Dispose();Invoke(p,"ArmDayJump");
            Assert(((HashSet<object>)Read(p,"nativeSaveRoutines")).Count==0,"cancelled save stayed busy");
        });
        Test("calendar_and_save_menu_render_both_languages_at_small_size", () =>
        {
            var p=Plugin();EnableCalendar(p);Set(p,"open",true);Screen.width=640;Screen.height=480;Set(p,"tab",5);
            foreach(string language in new[]{"PL","EN"}){Config<string>(p,"language").Value=language;Invoke(p,"OnGUI");}
            Assert(GUILayout.horizontal==0 && GUILayout.scroll==0,"unbalanced calendar UI scopes");
        });
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "test-results.json"), JsonSerializer.Serialize(new {gameDllAvailable = true, gameApiCheckedSeparately = true, realUnity = false, realHarmony = false, results}, new JsonSerializerOptions {WriteIndented = true}));
        try { Directory.Delete(root, true); } catch { }
        Console.WriteLine("RESULT " + (results.Count - failed) + "/" + results.Count + " passed; fake game/Unity/Harmony behavioral harness.");
        Environment.ExitCode = failed == 0 ? 0 : 1;
    }
}
