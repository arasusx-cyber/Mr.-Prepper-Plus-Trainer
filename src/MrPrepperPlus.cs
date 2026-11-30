using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using Object = System.Object;

[BepInPlugin("local.mrprepper.plus", "Mr Prepper Plus", Version)]
public partial class MrPrepperPlus : BaseUnityPlugin
{
    public const string Version = "0.6.6";
    const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    const int FeatureCount = 33;
    static MrPrepperPlus self;
    Assembly game;
    Harmony harmony;
    ConfigEntry<KeyCode>[] keys;
    ConfigEntry<bool>[] ctrl;
    ConfigEntry<float> speed, moveMultiplier;
    ConfigEntry<int> capacity, stackLimit;
    ConfigEntry<bool> experimentalStacks;
    readonly bool[] cheatEnabled = new bool[FeatureCount];
    readonly bool[] available = new bool[FeatureCount];
    readonly string[] failures = new string[FeatureCount];
    readonly float[] lastApplied = new float[FeatureCount];
    readonly Dictionary<int, List<Change>> changes = new Dictionary<int, List<Change>>();
    readonly List<Part> parts = new List<Part>();
    readonly string[] ids = {"Menu", "Turbo", "SpeedPlus", "SpeedMinus", "Normal", "Protect", "Give", "Pauza", "Health", "Stamina", "Preparedness", "Capacity", "Build", "Craft", "FreeCraft", "Movement", "Stacks", "Spoil", "Power", "CarHealth", "CarBoost", "CarFuel", "CarVisual", "CleanInspection", "ZeroSuspicion", "StackLimit", "DisableAll", "NoFaint", "NoForcedSleep", "InstantBuild", "InstantCraft", "PowerWithoutGenerators", "PlayerRoomLight"};
    readonly string[] namesPL = {"Menu", "Turbo", "Szybciej", "Wolniej", "Normalna szybkość", "Ochrona parametrów", "Dodaj przedmiot", "Pauza", "Sytość / zdrowie", "Stamina", "Przygotowanie", "Pojemność plecaka", "Szybkie budowanie (1 min)", "Szybki crafting (1 min/szt.)", "Crafting bez zużycia (test)", "Szybkość chodzenia", "Uzupełnij zwykłe stosy", "Brak psucia żywności", "Generatory bez zużycia", "Wytrzymałość auta", "Doładowanie auta bez zużycia", "Paliwo auta", "Brak uszkodzeń wizualnych", "Czysty raport kontroli", "Zerowa podejrzliwość", "Limit stosów (eksperyment)", "Wyłącz wszystkie opcje", "Bez omdleń", "Bez nocnego przymusu snu", "INSTANT: budowanie / naprawy", "INSTANT: crafting / gotowanie / rozbiórka", "Zasilanie bez generatorów", "Oświetl pokój Preppersa"};
    readonly string[] namesEN = {"Menu", "Turbo", "Faster", "Slower", "Normal speed", "Protect status points", "Give item", "Pause", "Satiety / health", "Stamina", "Preparedness", "Inventory capacity", "Fast building (1 min)", "Fast crafting (1 min/item)", "Free crafting (test)", "Movement speed", "Fill normal stacks", "No food expiry", "Generators: no fuel use", "Car durability", "Car boost: no consumption", "Car fuel", "No visual car damage", "Clean inspection report", "Zero suspicion", "Stack limit (experimental)", "Disable all options", "No fainting", "No forced night sleep", "INSTANT: building / repairs", "INSTANT: crafting / cooking / dismantling", "Power without generators", "Light Prepper room"};
    bool open, turbo, paused, protect, ownsTime;
    object protectedObject;
    readonly List<object> protectionTargets = new List<object>();
    float previousScale = 1f, previousFixed = .02f, nextTick;
    bool configDirty;
    float saveConfigAt;
    int capture = -1;
    string message = "";

    class Change { public object obj; public FieldInfo field; public object old, applied; }
    class Part { public int feature; public string name, error; public bool ready; public int hits; }

    void Awake()
    {
        self = this;
        InitSettings();
        foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            if (a.GetName().Name == "Assembly-CSharp") game = a;
        InspectGameBinary();
        harmony = new Harmony("local.mrprepper.plus.v3");
        InstallPatches();
        InstallAdvancedPatches();
        InstallPowerPatches();
        InstallRoomLightPatches();
        InstallRecoverySupport();
        InstallCalendarSupport();
        InstallManualSaveSupport();
        InstallInputPatches();
        message = L("Wczytaj zapis i odśwież listę przedmiotów. F12 wyłącza wszystkie opcje.", "Load a save and refresh items. F12 disables all options.");
        Logger.LogInfo("Mr Prepper Plus " + Version + "; F7 menu, F12 disable all. Game hooks still require in-game verification.");
    }

    void InitSettings()
    {
        Config.SaveOnConfigSet = false;
        KeyCode[] defaults = {KeyCode.F7, KeyCode.Keypad8, KeyCode.KeypadPlus, KeyCode.KeypadMinus, KeyCode.F9, KeyCode.F10, KeyCode.None, KeyCode.Keypad0, KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3, KeyCode.Keypad4, KeyCode.Keypad5, KeyCode.Keypad6, KeyCode.Keypad7, KeyCode.Keypad9, KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3, KeyCode.Keypad4, KeyCode.Keypad5, KeyCode.Keypad6, KeyCode.Keypad7, KeyCode.Keypad8, KeyCode.Keypad9, KeyCode.Keypad0, KeyCode.F12, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None};
        keys = new ConfigEntry<KeyCode>[FeatureCount];
        ctrl = new ConfigEntry<bool>[FeatureCount];
        for (int i = 0; i < FeatureCount; i++)
        {
            keys[i] = Config.Bind("HotkeysV2", ids[i], defaults[i]);
            ctrl[i] = Config.Bind("HotkeysCtrlV2", ids[i], i >= 16 && i <= 25);
        }
        speed = Config.Bind("Time", "Multiplier", 3f);
        capacity = Config.Bind("Trainer", "Capacity", 1000);
        moveMultiplier = Config.Bind("Trainer", "MovementMultiplier", 2f);
        stackLimit = Config.Bind("Trainer", "StackLimit", 999);
        experimentalStacks = Config.Bind("Trainer", "AllowExperimentalStacks", false);
        speed.Value = FiniteClamp(speed.Value, 1, 8, 3);
        moveMultiplier.Value = FiniteClamp(moveMultiplier.Value, 1, 5, 2);
        capacity.Value = Math.Max(100, Math.Min(10000, capacity.Value));
        stackLimit.Value = Math.Max(100, Math.Min(999, stackLimit.Value));
        InitUISettings();
        InitInventorySettings();
        InitBackupSettings();
        InitRoomLightSettings();
        InitPersistenceSettings();
        for (int i = 0; i < FeatureCount; i++) lastApplied[i] = -1f;
        SettingsChanged();
    }

    string L(string pl, string en) { return language != null && language.Value == "EN" ? en : pl; }
    string Name(int i) { return L(namesPL[i], namesEN[i]); }
    static float FiniteClamp(float v, float min, float max, float fallback)
    { return float.IsNaN(v) || float.IsInfinity(v) ? fallback : Mathf.Clamp(v, min, max); }
    void SettingsChanged() { configDirty = true; saveConfigAt = Time.realtimeSinceStartup + .8f; }
    void SaveSettings()
    {
        try { CaptureEnabledOptions(); Config.Save(); configDirty = false; }
        catch (Exception e) { Logger.LogWarning("Config: " + Error(e)); }
    }
    static string Error(Exception e) { return e.GetBaseException().Message; }
    void Safe(Action a)
    {
        try { a(); }
        catch (Exception e) { message = Error(e); Logger.LogWarning(message); }
    }
    void Fail(int i, Exception e)
    {
        string text = Error(e);
        if (failures[i] != text) Logger.LogWarning(ids[i] + ": " + text);
        failures[i] = text;
    }
    void Applied(int i) { lastApplied[i] = Time.realtimeSinceStartup; failures[i] = null; }
    static bool On(int i) { return self != null && self.cheatEnabled[i]; }
    static bool Live(object obj)
    { return obj != null && (!(obj is UnityEngine.Object) || (UnityEngine.Object)obj != null); }
    Type TypeOf(string name)
    {
        if (game == null) throw new InvalidOperationException(L("Brak Assembly-CSharp gry.", "Game Assembly-CSharp is missing."));
        Type type = game.GetType(name);
        if (type == null) throw new MissingMemberException("Type: " + name);
        return type;
    }
    object Instance(string name)
    {
        Type type = TypeOf(name);
        object obj = null;
        FieldInfo field = type.GetField("main", F);
        if (field != null && field.IsStatic) obj = field.GetValue(null);
        foreach (string propertyName in new string[] {"main", "Instance"})
        {
            if (Live(obj)) break;
            PropertyInfo property = type.GetProperty(propertyName, F);
            MethodInfo getter = property == null ? null : property.GetGetMethod(true);
            if (getter != null && getter.IsStatic && property.GetIndexParameters().Length == 0) obj = property.GetValue(null, null);
        }
        if (!Live(obj)) obj = UnityEngine.Object.FindObjectOfType(type);
        if (!Live(obj)) throw new InvalidOperationException(L("Wczytaj zapis: ", "Load a save: ") + name);
        return obj;
    }
    static FieldInfo FindField(Type type, string name)
    {
        for (Type t = type; t != null; t = t.BaseType)
        {
            FieldInfo f = t.GetField(name, F | BindingFlags.DeclaredOnly);
            if (f != null) return f;
        }
        return null;
    }
    static FieldInfo Field(object obj, string name)
    {
        if (!Live(obj)) throw new InvalidOperationException("Missing object: " + name);
        FieldInfo f = FindField(obj.GetType(), name);
        if (f == null) throw new MissingFieldException(obj.GetType().FullName, name);
        return f;
    }
    static object Read(object obj, string name)
    {
        if (!Live(obj)) throw new InvalidOperationException("Missing object: " + name);
        FieldInfo f = FindField(obj.GetType(), name);
        if (f != null) return f.GetValue(obj);
        PropertyInfo p = obj.GetType().GetProperty(name, F);
        if (p != null && p.GetGetMethod(true) != null && p.GetIndexParameters().Length == 0) return p.GetValue(obj, null);
        throw new MissingMemberException(obj.GetType().FullName, name);
    }
    static object TypedValue(object value, Type target)
    {
        if (value == null) return value;
        if (target.IsInstanceOfType(value)) return value;
        Type underlying = Nullable.GetUnderlyingType(target) ?? target;
        if (underlying.IsEnum) return Enum.ToObject(underlying, value);
        return Convert.ChangeType(value, underlying, CultureInfo.InvariantCulture);
    }
    static void Write(object obj, string name, object value)
    {
        FieldInfo f = FindField(obj.GetType(), name);
        if (f != null) { f.SetValue(obj, TypedValue(value, f.FieldType)); return; }
        PropertyInfo p = obj.GetType().GetProperty(name, F);
        if (p != null && p.GetSetMethod(true) != null && p.GetIndexParameters().Length == 0)
        { p.SetValue(obj, TypedValue(value, p.PropertyType), null); return; }
        throw new MissingMemberException(obj.GetType().FullName, name);
    }
    object Call(object obj, string name, Type[] types, params object[] args)
    {
        MethodInfo method = obj.GetType().GetMethod(name, F, null, types, null);
        if (method == null) throw new MissingMethodException(obj.GetType().FullName, name);
        return method.Invoke(obj, args);
    }
    void ChangeField(int id, object obj, string name, object value)
    {
        FieldInfo f = Field(obj, name);
        object normalized = TypedValue(value, f.FieldType);
        if (normalized is float && (float.IsNaN((float)normalized) || float.IsInfinity((float)normalized)))
            throw new ArgumentOutOfRangeException(name, "Non-finite value");
        if (normalized is double && (double.IsNaN((double)normalized) || double.IsInfinity((double)normalized)))
            throw new ArgumentOutOfRangeException(name, "Non-finite value");
        List<Change> list;
        if (!changes.TryGetValue(id, out list)) { list = new List<Change>(); changes[id] = list; }
        list.RemoveAll(delegate(Change c) { return !Live(c.obj); });
        Change change = list.Find(delegate(Change c) { return Object.ReferenceEquals(c.obj, obj) && c.field == f; });
        object original = change == null ? f.GetValue(obj) : change.old;
        f.SetValue(obj, normalized);
        if (change == null) { change = new Change {obj = obj, field = f, old = original}; list.Add(change); }
        change.applied = f.GetValue(obj);
    }
    object Original(int id, object obj, string name)
    {
        List<Change> list;
        if (changes.TryGetValue(id, out list)) foreach (Change c in list)
            if (Object.ReferenceEquals(c.obj, obj) && c.field.Name == name) return c.old;
        return Read(obj, name);
    }
    void RestoreFields(int id)
    {
        List<Change> list;
        if (!changes.TryGetValue(id, out list)) return;
        for (int n = list.Count - 1; n >= 0; n--)
        {
            Change c = list[n];
            try
            {
                if (Live(c.obj) && Object.Equals(c.field.GetValue(c.obj), c.applied)) c.field.SetValue(c.obj, c.old);
                list.RemoveAt(n);
            }
            catch (Exception e) { Fail(id, e); }
        }
    }
    object Status(string attr)
    {
        object owner = Instance("PrepperStatus");
        IDictionary dictionary = Read(owner, "statusesDictionary") as IDictionary;
        if (dictionary != null) foreach (DictionaryEntry entry in dictionary)
        {
            if (!Live(entry.Value)) continue;
            object info = Read(entry.Value, "info");
            if (String.Equals(Convert.ToString(Read(info, "attribute")), attr, StringComparison.OrdinalIgnoreCase)) return entry.Value;
        }
        throw new MissingMemberException("Status: " + attr);
    }
    void FillStatus(string attr)
    {
        object status = Status(attr);
        float max = Convert.ToSingle(Read(status, "maxPoints"));
        if (float.IsNaN(max) || float.IsInfinity(max) || max <= 0) throw new InvalidOperationException("Invalid maxPoints: " + attr);
        Call(status, "SetPoints", new Type[] {typeof(float)}, max);
    }
    void SetScale(float value) { Call(Instance("TimeControler"), "SetTimeScale", new Type[] {typeof(float)}, value); }
    void EnterTime(float value)
    {
        bool first = !ownsTime;
        float oldScale = Time.timeScale, oldFixed = Time.fixedDeltaTime;
        SetScale(value);
        if (first) { previousScale = oldScale; previousFixed = oldFixed; }
        ownsTime = true;
    }
    void RestoreTime()
    {
        if (ownsTime)
        {
            SetScale(previousScale);
            Time.fixedDeltaTime = previousFixed;
        }
        ownsTime = turbo = paused = false;
    }
    void Turbo()
    {
        if (turbo) { RestoreTime(); message = L("Przywrócono tempo sprzed turbo.", "Restored the previous time scale."); return; }
        speed.Value = FiniteClamp(speed.Value, 1, 8, 3);
        EnterTime(speed.Value); turbo = true; paused = false;
        message = "Turbo " + speed.Value.ToString("0.0") + "x";
    }
    void Pause()
    {
        if (paused) { RestoreTime(); message = L("Wznowiono poprzednie tempo.", "Resumed the previous time scale."); return; }
        EnterTime(0); paused = true; turbo = false; message = L("Pauza", "Paused");
    }
    void Normal()
    {
        SetScale(1); ownsTime = turbo = paused = false; message = L("Normalna szybkość: 1x", "Normal speed: 1x");
    }
    void Adjust(float delta)
    {
        speed.Value = FiniteClamp(speed.Value + delta, 1, 8, 3);
        if (turbo) SetScale(speed.Value);
        SettingsChanged();
    }
    void Protect()
    {
        if (protect) { DisableProtection(); message = L("Ochrona wyłączona.", "Protection disabled."); return; }
        object obj = Instance("PrepperStatus");
        Call(obj, "SetBlockPointsLoss", new Type[] {typeof(bool)}, true);
        if (!protectionTargets.Contains(obj)) protectionTargets.Add(obj);
        protectedObject = obj; protect = true; Applied(5);
        message = L("Ochrona parametrów włączona.", "Status protection enabled.");
    }
    void RebindProtection()
    {
        if (!protect) return;
        object current = Instance("PrepperStatus");
        if (!Object.ReferenceEquals(current, protectedObject))
        {
            Call(current, "SetBlockPointsLoss", new Type[] {typeof(bool)}, true);
            if (!protectionTargets.Contains(current)) protectionTargets.Add(current);
            protectedObject = current;
        }
        ReleaseProtectionTargets(current);
        Applied(5);
    }
    void ReleaseProtectionTargets(object keep)
    {
        Exception failure = null;
        for (int i = protectionTargets.Count - 1; i >= 0; i--)
        {
            object target = protectionTargets[i];
            if (Object.ReferenceEquals(target, keep)) continue;
            try
            {
                if (Live(target)) Call(target, "SetBlockPointsLoss", new Type[] {typeof(bool)}, false);
                protectionTargets.RemoveAt(i);
            }
            catch (Exception e) { failure = e; }
        }
        if (failure != null) throw failure;
    }
    void DisableProtection()
    {
        protect = false;
        try { ReleaseProtectionTargets(null); }
        finally { protectedObject = protectionTargets.Count == 0 ? null : protectionTargets[0]; }
    }
    void ToggleCheat(int i)
    {
        if (i == 16) { QueueInventoryAction(FillStacksOnce); return; }
        if (cheatEnabled[i]) { cheatEnabled[i] = false; RestoreFields(i); if (i == 28) RestoreNightController(); if (i == 30) UpdateCraftSessions(); if (i == 31) RestorePowerGrid(); if (i == 32) RestoreRoomLighting(); }
        else
        {
            if (!available[i]) throw new InvalidOperationException(L("Brak zgodnej funkcji: ", "No compatible feature: ") + Name(i));
            if (i == 25 && !experimentalStacks.Value) throw new InvalidOperationException(L("Najpierw włącz eksperymentalne stosy w ustawieniach.", "Enable experimental stacks in Settings first."));
            cheatEnabled[i] = true; failures[i] = null; lastApplied[i] = -1;
            if (IsPeriodic(i)) try { TickCheat(i); } catch (Exception e) { Fail(i, e); }
        }
        message = Name(i) + (cheatEnabled[i] ? ": ON" : ": OFF");
    }
    static bool IsPeriodic(int i) { return i == 8 || i == 9 || i == 10 || i == 11 || i == 15 || i == 32 || i == 31 || i == 19 || i == 20 || i == 24 || i == 28; }
    void TickCheat(int i)
    {
        switch (i)
        {
            case 8: FillStatus("SATITATION"); break;
            case 9: FillStatus("STAMINA"); break;
            case 10: FillStatus("PREPPERNES"); break;
            case 11: ChangeField(i, Status("CAPACITY"), "maxPoints", Math.Max(100, Math.Min(10000, capacity.Value))); break;
            case 15:
                object player = Instance("MainPlayer");
                float multiplier = FiniteClamp(moveMultiplier.Value, 1, 5, 2);
                foreach (string name in new string[] {"fWalkingSpeed", "fRunningSpeed"})
                    ChangeField(i, player, name, Convert.ToSingle(Original(i, player, name)) * multiplier);
                break;
            case 18: return; // Consumption hooks preserve native generator rates.
            case 31: SupplyWithoutGenerators(Instance("PowerManager")); break;
            case 32: UpdateRoomLighting(); break;
            case 19: ChangeField(i, Instance("Cars.AutonomusCarController"), "goodMode", true); break;
            case 20: ChangeField(i, Instance("Cars.AutonomusCarController"), "boostUsage", 0f); break;
            case 24: Call(Instance("AgentInvestigating"), "set_Suspiciousness", new Type[] {typeof(int)}, 0); break;
            case 28: MaintainNightBypass(); break;
            default: return;
        }
        Applied(i);
    }
    bool CtrlDown() { return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl); }
    string KeyLabel(int i) { return (ctrl[i].Value ? "Ctrl+" : "") + keys[i].Value.ToString().Replace("Keypad", "NUM "); }
    void Act(int i)
    {
        Safe(delegate
        {
            ForgetPendingAction(i);
            switch (i)
            {
                case 0: open = !open; capture = -1; if (!open) SaveSettings(); break;
                case 1: Turbo(); break;
                case 2: Adjust(1); break;
                case 3: Adjust(-1); break;
                case 4: Normal(); break;
                case 5: Protect(); break;
                case 6: Give(); break;
                case 7: Pause(); break;
                case 26: DisableAll(); break;
                default: ToggleCheat(i); break;
            }
        });
        if (CaptureEnabledOptions()) SaveSettings();
    }
    void Update()
    {
        PollPointerCapture();
        // Handle emergency disable before a completed backup can resume an item action.
        if (keys[26].Value != KeyCode.None && CtrlDown() == ctrl[26].Value && Input.GetKeyDown(keys[26].Value)) { Act(26); return; }
        PollRecovery();
        PollDayJump();
        if (HandleBackpackDeleteKey()) return;
        RestoreEnabledOptions();
        PollBackup();
        TickGive();
        UpdateAdvanced();
        TickBackpack();
        if (Time.realtimeSinceStartup >= nextTick)
        {
            nextTick = Time.realtimeSinceStartup + .25f;
            if (protect) try { RebindProtection(); } catch (Exception e) { Fail(5, e); }
            else if (protectionTargets.Count > 0) try { DisableProtection(); failures[5] = null; } catch (Exception e) { Fail(5, e); }
            for (int i = 8; i < FeatureCount; i++) if (cheatEnabled[i] && IsPeriodic(i))
                try { TickCheat(i); } catch (Exception e) { Fail(i, e); }
            // Retry failed restoration even after an option has been disabled.
            for (int i = 8; i < FeatureCount; i++) if (!cheatEnabled[i]) RestoreFields(i);
            if (!On(32) && roomLightMaterials.Count > 0) try { RestoreRoomLighting(); } catch (Exception e) { Fail(32, e); }
            if (!On(31) && powerManagersTouched.Count > 0) try { RestorePowerGrid(); } catch (Exception e) { Fail(31, e); }
        }
        if (CaptureEnabledOptions()) SettingsChanged();
        if (configDirty && Time.realtimeSinceStartup >= saveConfigAt) SaveSettings();
        if (capture >= 0) return;
        if (open && GUIUtility.keyboardControl != 0)
        { if (keys[0].Value != KeyCode.None && CtrlDown() == ctrl[0].Value && Input.GetKeyDown(keys[0].Value)) Act(0); return; }
        for (int i = 0; i < FeatureCount; i++)
            if (i != 26 && keys[i].Value != KeyCode.None && CtrlDown() == ctrl[i].Value && Input.GetKeyDown(keys[i].Value)) { Act(i); break; }
    }
    void DisableAll()
    {
        ClearPendingStartup();
        CancelPendingRecovery();
        armedDayJump = null;
        capture = -1;
        pendingInventoryAction = null;
        CancelGive();
        for (int i = 8; i < FeatureCount; i++) { cheatEnabled[i] = false; RestoreFields(i); }
        try { RestoreNightController(); } catch (Exception e) { Fail(28, e); }
        UpdateCraftSessions();
        try { RestorePowerGrid(); } catch (Exception e) { Fail(31, e); }
        try { RestoreRoomLighting(); } catch (Exception e) { Fail(32, e); }
        try { DisableProtection(); } catch (Exception e) { Fail(5, e); }
        try { RestoreTime(); }
        catch (Exception e)
        {
            if (ownsTime) { Time.timeScale = previousScale; Time.fixedDeltaTime = previousFixed; }
            ownsTime = turbo = paused = false; Fail(1, e);
        }
        message = L("Opcje wyłączone. Dodanych przedmiotów i postępu gry nie cofnięto.", "Options disabled. Added items and game progress are retained.");
        int pending = protectionTargets.Count;
        foreach (List<Change> list in changes.Values) pending += list.Count;
        if (pending > 0) message += L(" Ustawienia oczekujące na cofnięcie: ", " Settings awaiting restoration: ") + pending + ".";
        if (!shuttingDown) SaveSettings();
    }
    void ApplyProfile(int profile)
    {
        DisableAll();
        int[] requested = profile == 1 ? new int[] {9, 11, 12, 13} : profile == 2 ? new int[] {8, 9, 10, 15} : new int[0];
        List<string> skipped = new List<string>();
        foreach (int i in requested)
        {
            if (!available[i]) { skipped.Add(Name(i)); continue; }
            cheatEnabled[i] = true; failures[i] = null; lastApplied[i] = -1;
            if (IsPeriodic(i)) try { TickCheat(i); } catch (Exception e) { Fail(i, e); }
        }
        message = L("Zastosowano profil. Niedostępne: ", "Profile applied. Unavailable: ") + (skipped.Count == 0 ? "0" : String.Join(", ", skipped.ToArray()));
        SaveSettings();
    }
    void OnApplicationQuit() { SaveSettings(); }
    void OnDestroy()
    {
        SaveSettings();
        shuttingDown = true;
        DisableAll();
        if (harmony != null) harmony.UnpatchSelf();
        self = null;
        if (windowTexture != null) UnityEngine.Object.Destroy(windowTexture);
    }
}
