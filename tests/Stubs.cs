using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace BepInEx.Configuration
{
    public class ConfigEntry<T> { public T Value; public ConfigEntry(T value) { Value = value; } }
    public class ConfigFile
    {
        public bool SaveOnConfigSet;
        public int saves;
        public Dictionary<string, object> entries = new Dictionary<string, object>();
        public ConfigEntry<T> Bind<T>(string section, string name, T value)
        {
            string key = section + "/" + name;
            object entry;
            if (entries.TryGetValue(key, out entry)) return (ConfigEntry<T>)entry;
            var result = new ConfigEntry<T>(value); entries[key] = result; return result;
        }
        public void Save() { saves++; }
    }
}
namespace BepInEx
{
    [AttributeUsage(AttributeTargets.Class)] public class BepInPlugin : Attribute { public BepInPlugin(string id, string name, string version) { } }
    public class Log { public List<string> warnings = new List<string>(); public void LogInfo(object value) { } public void LogWarning(object value) { warnings.Add(value.ToString()); } }
    public class BaseUnityPlugin : UnityEngine.Object { public Configuration.ConfigFile Config = new Configuration.ConfigFile(); public Log Logger = new Log(); }
    public static class Paths { public static string BepInExRootPath = Path.Combine(Path.GetTempPath(), "prepper-fixture"); }
}
namespace HarmonyLib
{
    public class CodeInstruction { public System.Reflection.Emit.OpCode opcode; public object operand; }
    public class HarmonyMethod { public MethodInfo method; public HarmonyMethod(MethodInfo value) { method = value; } }
    public class Registration { public MethodBase original; public HarmonyMethod prefix, postfix, finalizer; }
    public class Harmony
    {
        public readonly List<Registration> registrations = new List<Registration>();
        public Harmony(string id) { }
        public Processor CreateProcessor(MethodBase method) { return new Processor(this, method); }
        public void UnpatchSelf() { registrations.Clear(); }
    }
    public class Processor
    {
        Harmony owner; Registration registration;
        public Processor(Harmony harmony, MethodBase method) { owner = harmony; registration = new Registration {original = method}; }
        public Processor AddPrefix(HarmonyMethod method) { registration.prefix = method; return this; }
        public Processor AddPostfix(HarmonyMethod method) { registration.postfix = method; return this; }
        public Processor AddFinalizer(HarmonyMethod method) { registration.finalizer = method; return this; }
        public Processor AddTranspiler(HarmonyMethod method) { return this; }
        public void Patch() { owner.registrations.Add(registration); }
    }
}
namespace UnityEngine
{
    public class Object { public static Object FindObjectOfType(Type type) { return null; } public static void Destroy(Object obj) { } }
    public struct Vector2 { public float x, y; public Vector2(float a, float b) { x = a; y = b; } }
    public struct Vector3 { public float x, y, z; }
    public struct Rect { public float x, y, width, height; public Rect(float a, float b, float c, float d) { x = a; y = b; width = c; height = d; } public bool Contains(Vector2 p) { return p.x >= x && p.x < x + width && p.y >= y && p.y < y + height; } }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float red, float green, float blue, float alpha) { r = red; g = green; b = blue; a = alpha; }
        public static Color white { get { return new Color(1, 1, 1, 1); } }
        public static bool operator ==(Color a, Color b) { return a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a; }
        public static bool operator !=(Color a, Color b) { return !(a == b); }
        public override bool Equals(object obj) { return obj is Color && this == (Color)obj; }
        public override int GetHashCode() { return r.GetHashCode(); }
    }
    public enum HideFlags { HideAndDontSave }
    public class Texture2D : Object { public HideFlags hideFlags; public Texture2D(int w, int h) { } public void SetPixel(int x, int y, Color color) { } public void Apply() { } }
    public class GUIStyleState { public Texture2D background; public Color textColor; }
    public class GUIStyle
    {
        public bool wordWrap;
        public GUIStyleState normal = new GUIStyleState(), hover = new GUIStyleState(), active = new GUIStyleState(), focused = new GUIStyleState(), onNormal = new GUIStyleState(), onHover = new GUIStyleState(), onActive = new GUIStyleState(), onFocused = new GUIStyleState();
        public GUIStyle() { } public GUIStyle(GUIStyle other) { }
    }
    public class GUISkin { public GUIStyle label = new GUIStyle(), window = new GUIStyle(); }
    public static class Time { public static float timeScale = 1, fixedDeltaTime = .02f, realtimeSinceStartup, time; public static int frameCount; }
    public static class Screen { public static int width = 1280, height = 720; }
    public static class Mathf
    {
        public static float Clamp(float x, float min, float max) { if (x < min) return min; if (x > max) return max; return x; }
        public static float Min(float a, float b) { return Math.Min(a, b); }
    }
    public enum KeyCode { Delete = 127, None = 0, F7, F9, F10, F11, F12, Keypad0, Keypad1, Keypad2, Keypad3, Keypad4, Keypad5, Keypad6, Keypad7, Keypad8, Keypad9, KeypadPlus, KeypadMinus, LeftControl, RightControl, Escape, Mouse0 = 323, Mouse1, Mouse2, Mouse3, Mouse4, Mouse5, Mouse6 }
    public static class Input
    {
        public static HashSet<KeyCode> down = new HashSet<KeyCode>(), held = new HashSet<KeyCode>();
        public static HashSet<int> mouseDown = new HashSet<int>(), mouseHeld = new HashSet<int>(), mouseUp = new HashSet<int>();
        public static Vector3 mousePosition; public static Vector2 mouseScrollDelta; public static bool anyKeyDown;
        public static bool GetKey(KeyCode key) { return held.Contains(key); }
        public static bool GetKeyDown(KeyCode key) { return down.Contains(key); }
        public static bool GetKeyUp(KeyCode key) { return false; }
        public static bool GetMouseButton(int key) { return mouseHeld.Contains(key); }
        public static bool GetMouseButtonDown(int key) { return mouseDown.Contains(key); }
        public static bool GetMouseButtonUp(int key) { return mouseUp.Contains(key); }
        public static float GetAxis(string axis) { return 1; } public static float GetAxisRaw(string axis) { return 1; }
    }
    public static class GUIUtility { public static int keyboardControl; }
    public enum EventType { KeyDown, Other, MouseDown, MouseUp, ScrollWheel }
    public class Event { public static Event current = new Event(); public EventType type = EventType.Other; public KeyCode keyCode; public bool control; public int button; public void Use() { } }
    public class GUILayoutOption { }
    public static class GUI
    {
        public static string focusedControlName = ""; public static string GetNameOfFocusedControl() { return focusedControlName; } public static void SetNextControlName(string name) { }
        public static bool enabled = true; public static GUISkin skin = new GUISkin();
        public static Rect Window(int id, Rect rect, Action<int> draw, string name, GUIStyle style) { draw(id); return rect; }
        public static void Label(Rect rect, string text) { } public static void DragWindow(Rect rect) { }
    }
    public static class GUILayout
    {
        public static int horizontal, scroll;
        public static void BeginHorizontal() { horizontal++; } public static void EndHorizontal() { horizontal--; }
        public static void EndScrollView() { scroll--; } public static void FlexibleSpace() { } public static void Space(float size) { }
        public static GUILayoutOption Width(float value) { return new GUILayoutOption(); } public static GUILayoutOption Height(float value) { return new GUILayoutOption(); }
        public static bool Button(string text, params GUILayoutOption[] args) { return false; }
        public static bool Toggle(bool value, string text, params GUILayoutOption[] args) { return value; }
        public static bool Toggle(bool value, string text, string style, params GUILayoutOption[] args) { return value; }
        public static string TextField(string text, params GUILayoutOption[] args) { return text; }
        public static void Label(string text, params GUILayoutOption[] args) { } public static void Label(string text, GUIStyle style, params GUILayoutOption[] args) { }
        public static int Toolbar(int value, string[] text) { return value; } public static int SelectionGrid(int value, string[] text, int columns) { return value; }
        public static float HorizontalSlider(float value, float min, float max) { return value; }
        public static Vector2 BeginScrollView(Vector2 value, params GUILayoutOption[] args) { scroll++; return value; }
    }
}
public class StatusInfo { public string attribute; public StatusInfo(string value) { attribute = value; } }
public class StatusValue { public StatusInfo info; public float maxPoints = 100, points = 5; public int calls; public StatusValue(string name) { info = new StatusInfo(name); } public void SetPoints(float n) { points = n; calls++; } }
public class PrepperStatus
{
    public static PrepperStatus main;
    public bool noInteruptionsMode = true; public void NoInteruptionsMode(bool value) { noInteruptionsMode = value; TimeControler.main.SetBlockInput(value); }
    public IDictionary statusesDictionary = new Hashtable(); public bool blocked, throwUnblock;
    public PrepperStatus() { foreach (string name in new string[] {"SATITATION", "STAMINA", "PREPPERNES", "CAPACITY"}) statusesDictionary[name] = new StatusValue(name); }
    public void SetBlockPointsLoss(bool value) { if (!value && throwUnblock) throw new IOException("Unblock fixture failure"); blocked = value; }
}
public class ItemInfo { public string Name = "wood"; public int maxStack = 20; public bool stackable = true; public string DisplayName = "Drewno"; public int GetCraftMinutes(int n) { return 30; } }
public class DraggableItem { public int refreshes; public void RefreshItem(bool ease, bool setType) { refreshes++; } }
public class InterfaceItem
{
    public bool playerItem = true; public ItemInfo Info = new ItemInfo(); public int Quantity = 1;
    public DraggableItem drag = new DraggableItem();
    public object GetComponent(Type type) { return type == typeof(DraggableItem) ? drag : null; }
    public static void StackItems(ref InterfaceItem a, ref InterfaceItem b, int n) { } public void UpdateExpire() { }
}
public class ItemsInfo
{
    public static ItemsInfo main;
    public IDictionary itemsDictionary = new Hashtable();
    public ItemInfo GetItemInfo(string name) { return (ItemInfo)itemsDictionary[name]; }
}
public class ItemsManager
{
    public static ItemsManager main;
    public InterfaceItem[] inventoryItems = new InterfaceItem[0];
    public int dirty, cash; public bool throwDirty; public int maxSlots = 100;
    public List<int> submitted = new List<int>(); public List<KeyValuePair<string, int>> pending = new List<KeyValuePair<string, int>>();
    public void SetInventoryDirty() { dirty++; if (throwDirty) throw new IOException("Dirty fixture failure"); }
    public void UpdateMyCash() { cash++; }
    public void AddItemWithDelay(string name, int count) { submitted.Add(count); pending.Add(new KeyValuePair<string, int>(name, count)); }
    public InterfaceItem[] GetItemsFromEquipment() { return inventoryItems; }
    public int GetItemCount(string name, bool crafting) { return 0; }
    public bool RemoveItem(string name, int count, out int actual) { actual = count; return true; }
    public int removedCalls; public InterfaceItem lastRemoved;
    public bool RemoveItem(InterfaceItem item, int count)
    {
        removedCalls++; lastRemoved = item; item.Quantity -= count; item.drag.RefreshItem(false, false);
        if (item.Quantity <= 0) inventoryItems = Array.FindAll(inventoryItems, x => !Object.ReferenceEquals(x, item));
        return item.Quantity > 0;
    }
    public void ProcessGives()
    {
        foreach (var pair in pending)
        {
            ItemInfo info = ItemsInfo.main.GetItemInfo(pair.Key); int count = pair.Value; int limit = info.stackable ? info.maxStack : 1;
            var list = new List<InterfaceItem>(inventoryItems);
            foreach (InterfaceItem item in list) if (Object.ReferenceEquals(item.Info, info) && item.Quantity < limit)
            { int n = Math.Min(limit - item.Quantity, count); item.Quantity += n; count -= n; }
            while (count > 0 && list.Count < maxSlots) { int n = Math.Min(limit, count); list.Add(new InterfaceItem {Info = info, Quantity = n}); count -= n; }
            inventoryItems = list.ToArray();
        }
        pending.Clear();
    }
}
public class MainPlayer { public bool IsInputBlocked() { return inputBlocked; } public bool inputBlocked = true; public void BlockInput(bool value) { inputBlocked = value; } public List<RoomManager> hRooms = new List<RoomManager>(); public void AddRoom(RoomManager room) { hRooms.Add(room); } public void RemoveRoom(RoomManager room) { hRooms.Remove(room); } public static MainPlayer main; public float fWalkingSpeed = 4, fRunningSpeed = 8; public bool ForceDie; public object hBuildingRoom; }
public class TimeControler
{
    public struct DayTime { public int hours, minutes, days; public int ToMinutes() { return days * 1440 + hours * 60 + minutes; } }
    public static TimeControler main; public static bool inProgress; public static DayTime realTime; public static Action OnFFStop;
    public DayTime toGoToTime; public float lastTickRealTime, lastDayTimeValue; public int dayChanges, lightChanges; public bool failLightOnce;
    public GridedText realTimeText = new GridedText(), toGoToTimeText = new GridedText();
    public void ForceDayTimeUpdate() { lightChanges++; if (failLightOnce) { failLightOnce = false; throw new IOException("lighting failed"); } }
    public void OnDayChange() { dayChanges++; CalendarManager.main.newDay = true; }
    public float targetTimeScale; public bool blockInput = true, blockTimeScaleChange = true; public UnityEngine.Coroutine iChangeTimeScale, iSlowmo; public void SetBlockInput(bool value) { blockInput = value; } public void StopCoroutine(UnityEngine.Coroutine value) { }
    public int currentCountdownMinutes, maxMinutes, stops, invokes, doneCalls; public float minuteTime = 1, factor = 1; public bool armed;
    public void SetTimeScale(float n) { UnityEngine.Time.timeScale = n; }
    public void StartCountdown(int n) { currentCountdownMinutes = n; inProgress = n > 0; armed = n > 0; }
    public void Stop() { stops++; inProgress = false; armed = false; if (CraftingManager.craftingInProgress) CraftingManager.main.Hold(); if (OnFFStop != null) OnFFStop(); }
    public void CancelInvoke(string name) { armed = false; }
    public void Invoke(string name, float delay) { armed = true; invokes++; }
    public int GetCurrentMinutes() { return currentCountdownMinutes; }
    public void SetSlider(int n) { }
    public void SetMaxMinutes(int n) { maxMinutes = n; }
    private void Countdown() { currentCountdownMinutes--; if (currentCountdownMinutes > 0) return; CraftingManager.craftingInProgress = false; Stop(); doneCalls++; }
}
public class RocketBuilderGrid { public int timeNeeded = 60; }
public class BuilderCommand { public int timeNeeded = 60; }
public class BuilderManager
{
    public int finishTime, _remainingMinutes, finishCalls, stopCalls; public bool building;
    public void BuildNextPhase(RocketBuilderGrid grid) { }
    private void FastForwardTime(int n) { TimeControler.main.StartCountdown(n); building = true; finishTime = TimeControler.realTime.ToMinutes() + n; }
    public void StopBuilding(bool stopTime) { stopCalls++; building = false; _remainingMinutes = Math.Abs(TimeControler.realTime.ToMinutes() - finishTime); }
    public bool IsWorkDone() { return _remainingMinutes <= 0; }
    public void OnFinishBuilding() { building = false; finishCalls++; }
}
public class GeneralizedBuilderManager { public void Open() { } }
public class RoomManager
{
    public bool bFakeTurnedOnLamps;
    public int iHeight = 1, lightingRefreshes, ambientCalls;
    public UnityEngine.Transform transform = new UnityEngine.Transform();
    public IDictionary dItems = new Hashtable();
    public void RefreshLight() { lightingRefreshes++; }
    private void SetRoomAmbientLight(UnityEngine.Color color)
    {
        ambientCalls++;
        float floor = transform.position.y + .1875f - (iHeight - 1) * 2.75f;
        foreach (UnityEngine.GameObject obj in dItems.Keys)
        {
            var item = obj.component as Item; if (item == null || item.bDontModifyShader) continue;
            foreach (UnityEngine.Renderer r in item.hMeshRenderers) if (r.transform.position.y < 0 && r.bounds.center.y > floor)
                foreach (UnityEngine.Material m in r.materials) if (m.HasProperty("_RoomLight")) m.SetColor("_RoomLight", color);
        }
        foreach (UnityEngine.MeshRenderer renderer in transform.GetComponentsInChildren<UnityEngine.MeshRenderer>(true))
            foreach (UnityEngine.Material material in renderer.materials) if (material.HasProperty("_RoomLight")) material.SetColor("_RoomLight", color);
    }

    public int rewards; public bool bConstructed; public float fConstructionProgress = .25f;
    public int GetBuildingTime() { return 60; }
    public float AddProgress() { if (fConstructionProgress == 1 && !bConstructed) rewards++; return fConstructionProgress; }
}
public class ItemControl
{
    public enum Action { craft, disassemble }
    public int quantity, minutes, startMinutes, nextMinutesDone;
    public Action action; public System.Action<int> onDone;
    public void Craft(int n) { if (onDone != null) onDone(n); }
}
public class CraftingManager
{
    public struct Order { public ItemControl item; public int quantity, minutes; public ItemControl.Action action; }
    public static CraftingManager main; public static Order currentOrder; public static bool craftingInProgress;
    public int allMinutesForCraftAnim, singleTiemMinutes, outputs, ingredients, holds;
    public void Setup(int count, int unit)
    {
        currentOrder = new Order {quantity = count, minutes = count * unit, item = new ItemControl {quantity = count, minutes = count * unit, startMinutes = count * unit, nextMinutesDone = (count - 1) * unit}};
        currentOrder.item.onDone = delegate(int n) { outputs += n; ingredients += n * 2; };
        allMinutesForCraftAnim = count * unit; singleTiemMinutes = unit; craftingInProgress = true;
        TimeControler.main.StartCountdown(count * unit);
    }
    private void Continue(Order order) { currentOrder = order; }
    private IEnumerator UpdateProgress()
    {
        while (true)
        {
            int current = TimeControler.main.GetCurrentMinutes();
            float ratio = 1f - (float)current / allMinutesForCraftAnim;
            if (current <= currentOrder.item.nextMinutesDone || current > allMinutesForCraftAnim || ratio < 0 || current == 0)
            {
                currentOrder.item.quantity--; currentOrder.item.Craft(1); currentOrder.item.nextMinutesDone -= singleTiemMinutes;
                if (currentOrder.item.quantity <= 0 || current > allMinutesForCraftAnim || ratio < 0 || current == 0) { craftingInProgress = false; yield break; }
            }
            if (!craftingInProgress) yield break;
            yield return null;
        }
    }
    public void Hold() { holds++; craftingInProgress = false; TimeControler.main.Stop(); }
}
public class V1PlayerHealth
{
    public bool agentTriggeredDeath, dead;
    public void Dead() { dead = true; }
    public void SoftDead() { dead = true; }
}
public class FakeClock { public bool active = true; public void SetActive(bool value) { active = value; } }
public enum BuffType { NightTime, Sleepy, KeepCalm }
public class BuffsManager
{
    public static BuffsManager main; public List<BuffType> removed = new List<BuffType>();
    public void DeactivateBuff(BuffType type) { removed.Add(type); }
}
public class SleepManager
{
    public enum State { sleepNotPossible, sleepPossible, sleepOnly, sleeping }
    public static SleepManager main; public State state = State.sleepOnly; public bool sleepTime = true; public float timeLoseSightValue = 1;
    public FakeClock clock = new FakeClock(); public int starts, manualSleeps; public bool blurred = true;
    public bool IsSleeping() { return state == State.sleeping; }
    private void ChangeState(State value) { state = value; }
    public void TiredBlure(bool value) { blurred = value; }
    public void SleepTime() { starts++; }
    public void Sleep(int days) { manualSleeps++; state = State.sleeping; }
    private IEnumerator SleepTimeControler() { state = State.sleepOnly; yield return null; }
}
public class SaveingManager
{
    public bool WasLoaded { get; set; } = true;
    public bool failGather; public int gathers, loads, fileWrites; public PlayerData data = new PlayerData(); public void GatherSaveData() { gathers++; RecoveryTrace.steps.Add("snapshot"); if (failGather) throw new IOException("snapshot failed"); data.dayTime = TimeControler.realTime; if (onGather != null) onGather(); } public void Load() { loads++; } public void SaveFile() { fileWrites++; }
    public Action onGather; public bool fakeTimeMode, failWrite; public string saveName = "slot1.prp";
    private IEnumerator ISaveAsync() { yield return null; }
    private void InterialSave() { if (failWrite) throw new IOException("disk failed"); Directory.CreateDirectory(path); File.WriteAllText(Path.Combine(path,saveName), data.dayTime.ToMinutes() + ":" + data.IsNapSave); fileWrites++; RecoveryTrace.steps.Add("write"); }
    public static SaveingManager main; public string path;
    public string GetSavePath() { return path; }
}

public class ItemInstance { public float points = 50; }
public class PowerThing
{
    public bool hasPower, powerToggleOn = true, on = true; public int power = 1, turns; public Action callback;
    public void TurnOn(bool value, bool updatePower) { hasPower = value; on = value && powerToggleOn; turns++; if (callback != null) callback(); }
}
public class PowerReceiver : PowerThing { }
public class PowerSource : PowerThing
{
    public ItemInstance item = new ItemInstance(); public bool needsFuel = true; public float fuelUsePerDay = 24, fuelUsePerSec = .5f;
    public void UpdateFuelUse() { SetFuel(item.points - 1); }
    public void Skip(int hours) { SetFuel(item.points - hours); }
    public void SetFuel(float value) { item.points = value; }
    public void SetLoad(float value) { }
}
public class PowerManager
{
    public static PowerManager main; public List<PowerSource> powerSources = new List<PowerSource>(); public List<PowerReceiver> powerReceivers = new List<PowerReceiver>();
    public int power, nativeUpdates; public bool powerOn;
    public void UpdatePower() { nativeUpdates++; int demand = powerReceivers.Count; power = powerSources.Count * 10 - demand; TurnOnEverything(power >= 0); }
    public void TurnOnEverything(bool on) { powerOn = on; foreach (PowerReceiver receiver in powerReceivers) receiver.TurnOn(on, false); }
}

namespace UnityEngine
{
    public class Material : Object
    {
        public Color color = new Color(0,0,0,1); public bool roomLightProperty = true;
        public bool HasProperty(string name) { return name == "_RoomLight" && roomLightProperty; }
        public Color GetColor(string name) { return color; }
        public void SetColor(string name, Color value) { color = value; }
    }
    public struct Bounds { public Vector3 center; }
    public class Transform : Object
    {
        public Vector3 position; public List<Renderer> children = new List<Renderer>();
        public T[] GetComponentsInChildren<T>(bool includeInactive) where T : class
        { var result = new List<T>(); foreach (Renderer child in children) if (child is T) result.Add(child as T); return result.ToArray(); }
    }
    public class Renderer : Object { public Material[] materials = new Material[0]; public Transform transform = new Transform(); public Bounds bounds; }
    public class MeshRenderer : Renderer { }
    public class GameObject : Object { public object component; public object GetComponent(Type type) { return component; } }
}
public class Item { public bool bDontModifyShader; public UnityEngine.Renderer[] hMeshRenderers = new UnityEngine.Renderer[0]; }

namespace UnityEngine { public class Coroutine : Object { } }
namespace UnityEngine.SceneManagement
{
    public struct Scene { public string name; public bool isLoaded; public bool IsValid() { return !String.IsNullOrEmpty(name); } }
    public static class SceneManager
    {
        public static List<Scene> scenes = new List<Scene>(); public static int sceneCount { get { return scenes.Count; } }
        public static Scene GetSceneAt(int index) { return scenes[index]; }
    }
}
public class MainCamera
{
    public static MainCamera main; public bool bBlockCamera = true, bBlockInput = true, bOriginalCameraBlockingState = true, bViewBlocked = true;
    public IEnumerator cMoveCameraSmoothly; public int cancelledMovements;
    public void SetBlockCamera(bool value, bool overrride) { bBlockCamera = bBlockInput = value; }
    public void ResetCursorToStandard() { }
    public void StopCoroutine(IEnumerator value) { cancelledMovements++; }
}
public class LocationManager
{
    public static LocationManager main; public int id = 1; public int GetCurrentLocationID() { return id; }
}
public class LoadingScreen
{
    public static LoadingScreen main; public bool bIsCurrentlyLoading; public IEnumerator cLoadAsyncScene;
    public int reentries, fullLoads; public string lastScene;
    public void LoadLocation(string scene) { RecoveryTrace.steps.Add("load"); lastScene = scene; reentries++; bIsCurrentlyLoading = true; cLoadAsyncScene = new List<int> {1}.GetEnumerator(); }
    public void LoadGame() { fullLoads++; }
    public void Complete() { bIsCurrentlyLoading = false; cLoadAsyncScene = null; UnityEngine.Time.timeScale = 1; }
}
public class DialogueActions { public bool cancelled; public void CancelInvoke(string name) { cancelled = name == "ShowIt"; } }
namespace Characters
{
    public class Dialogue
    {
        public bool Finished { get; set; } public bool WasDisplayed; public int finishes, rewards; public DialogueActions actions = new DialogueActions();
        public object GetComponent(Type type) { return actions; }
        public void Show() { DialogueUI.Instance.currentDialogue = this; }
        private void MoveCamera() { }
        private void OnNextHide() { }
        private void OnFinish() { finishes++; Finished = true; DialogueUI.Instance.currentDialogue = null; MainPlayer.main.BlockInput(false); }
        public void LateCallback() { rewards++; }
    }
    public class DialogueUI
    {
        public static DialogueUI Instance { get; set; } public Dialogue currentDialogue; public bool Shown { get; private set; } public int stopped;
        public void StopTimerCoroutine() { stopped++; }
        public void Show(Action onShow, bool scaled) { Shown = true; }
        public void Hide(Action onHide, bool scaled) { Shown = false; }
        private void OnShown(Action callback) { Shown = true; if (callback != null) callback(); }
        private void OnHid(Action callback) { if (callback != null) callback(); }
        public void SetTarget(Dialogue dialogue, UnityEngine.Transform target, UnityEngine.Vector3 offset) { currentDialogue = dialogue; }
    }
}

public static class RecoveryTrace { public static List<string> steps = new List<string>(); }

public class PlayerData { public bool IsNapSave; public TimeControler.DayTime dayTime; }
public class GridedText { public string text; public void Display(string value) { text = value; } }
public class CalendarManager
{
    public static CalendarManager main; public int daysInMonth = 30, monthMod, checks, placeholders; public bool newDay;
    private void UpdatePlaceholders() { placeholders++; }
    public void UpdateChecks() { checks++; }
}
public class AgentInvestigating { public static AgentInvestigating Instance { get; set; } public bool Investigating { get; set; } }
public class InventoryManager { public static InventoryManager main; public bool centered; public bool IsSomethingInScreenCenter() { return centered; } }
