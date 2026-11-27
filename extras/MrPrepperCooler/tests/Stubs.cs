using System;
using System.Collections.Generic;
using System.Reflection;
namespace BepInEx.Configuration
{
    public class ConfigEntry<T> { public T Value; public ConfigEntry(T value) { Value = value; } }
    public class ConfigFile { public ConfigEntry<T> Bind<T>(string section, string name, T value) { return new ConfigEntry<T>(value); } public void Save() { } }
}
namespace BepInEx
{
    public class BepInPlugin : Attribute { public BepInPlugin(string a, string b, string c) { } }
    public class Log { public void LogInfo(object o) { } public void LogWarning(object o) { } }
    public class BaseUnityPlugin : UnityEngine.Object { public Configuration.ConfigFile Config = new Configuration.ConfigFile(); public Log Logger = new Log(); }
}
namespace HarmonyLib
{
    public class HarmonyMethod { public HarmonyMethod(MethodInfo m) { } }
    public class Harmony { public Harmony(string id) { } public void Patch(MethodBase original, HarmonyMethod prefix = null, HarmonyMethod postfix = null) { } public void UnpatchSelf() { } }
}
namespace UnityEngine
{
    public class Object { }
    public struct Rect { public Rect(float x, float y, float w, float h) { } }
    public static class GUI { public static void Label(Rect rect, string text) { } }
    public enum KeyCode { F6, LeftControl, RightControl }
    public static class Input
    {
        public static HashSet<KeyCode> down = new HashSet<KeyCode>(), held = new HashSet<KeyCode>();
        public static bool GetKeyDown(KeyCode key) { return down.Contains(key); } public static bool GetKey(KeyCode key) { return held.Contains(key); }
    }
    public static class Time { public static float realtimeSinceStartup; }
    public struct Resolution { public int refreshRate; }
    public static class Screen { public static int width = 1280; public static Resolution currentResolution; }
    public static class Application { public static bool isFocused = true, runInBackground = true; public static int targetFrameRate = 60; }
    public enum ShadowResolution { Low, Medium, High, VeryHigh }
    public static class QualitySettings { public static int vSyncCount = 1, pixelLightCount = 4; public static float shadowDistance = 100; public static ShadowResolution shadowResolution = ShadowResolution.High; public static bool realtimeReflectionProbes = true; }
}
public class Effect { public bool enabled { get; set; } = true; }
public class Profile
{
    public Effect ambientOcclusion = new Effect(), screenSpaceReflection = new Effect(), motionBlur = new Effect(), depthOfField = new Effect(), antialiasing = new Effect(), bloom = new Effect(), grain = new Effect();
}
public class QualityManager
{
    public static QualityManager main;
    public Effect hScreenSpaceAmbientObscurance = new Effect(), hDepthOfField = new Effect(), hAntialiasing = new Effect();
    public Profile hPostProcessingProfile = new Profile();
}
