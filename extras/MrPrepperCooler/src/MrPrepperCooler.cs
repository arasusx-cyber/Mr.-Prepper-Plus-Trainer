using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

[BepInPlugin("local.mrprepper.cooler", "Mr Prepper Cooler", "0.1.0")]
public partial class MrPrepperCooler : BaseUnityPlugin
{
    const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    const string GameHash = "6518fce1cdc9d9c97d8ddfce4341da20e8c94ca6b2e11f0b99c0cbbb10b6bf15";
    static MrPrepperCooler self;
    ConfigEntry<bool> activeSetting, pauseInBackground, keepVSync;
    ConfigEntry<int> targetFPS, backgroundFPS, profile;
    ConfigEntry<KeyCode> toggleKey;
    Harmony harmony;
    FieldInfo qualityMain;
    bool focused = true, running;
    float noticeUntil, nextQuality;
    string pacing = "", hookStatus = "";

    void Awake()
    {
        self = this;
        activeSetting = Config.Bind("Cooler", "Enabled", true);
        targetFPS = Config.Bind("Cooler", "TargetFPS", 30);
        keepVSync = Config.Bind("Cooler", "PreferVSync", true);
        pauseInBackground = Config.Bind("Cooler", "PauseInBackground", true);
        backgroundFPS = Config.Bind("Cooler", "BackgroundFPS", 5);
        profile = Config.Bind("Cooler", "GraphicsProfile", 0);
        toggleKey = Config.Bind("Cooler", "ToggleKey", KeyCode.F6);
        focused = Application.isFocused; running = true;
        InstallHooks();
        noticeUntil = Time.realtimeSinceStartup + 9;
        LateUpdate();
        Logger.LogInfo("Mr Prepper Cooler 0.1.0: default 30 FPS; F6 on/off, Ctrl+F6 graphics profile. " + hookStatus);
    }
    static bool Active { get { return self != null && self.running && self.activeSetting != null && self.activeSetting.Value; } }
    static int Clamp(int value, int low, int high) { return Math.Max(low, Math.Min(high, value)); }
    // Unity ignores targetFrameRate while VSync is nonzero. Use an actual refresh divisor when possible.
    public static int ChooseVSync(int refresh, int target, bool prefer)
    {
        if (!prefer || refresh <= 0 || target <= 0) return 0;
        int divisor = (int)Math.Round((double)refresh / target);
        if (divisor < 1 || divisor > 4) return 0;
        double effective = (double)refresh / divisor;
        return Math.Abs(effective - target) <= target * .025 ? divisor : 0;
    }
    void Update()
    {
        if (!Input.GetKeyDown(toggleKey.Value)) return;
        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) profile.Value = (Clamp(profile.Value, 0, 2) + 1) % 3;
        else activeSetting.Value = !activeSetting.Value;
        Config.Save(); nextQuality = 0; noticeUntil = Time.realtimeSinceStartup + 7;
        LateUpdate();
    }
    void LateUpdate()
    {
        if (!Active) { RestoreAll(); return; }
        ApplyPacing();
        if (Time.realtimeSinceStartup >= nextQuality)
        {
            nextQuality = Time.realtimeSinceStartup + 1;
            try { ApplyQuality(); } catch (Exception e) { Logger.LogWarning("Cooler quality: " + e.Message); }
        }
    }
    void ApplyPacing()
    {
        int fps = Clamp(targetFPS.Value, 15, 120);
        int sync = ChooseVSync(Screen.currentResolution.refreshRate, fps, keepVSync.Value);
        if (!focused) { fps = Clamp(backgroundFPS.Value, 1, 15); sync = 0; }
        Track(frameChanges, typeof(Application), "runInBackground", !pauseInBackground.Value);
        Track(frameChanges, typeof(QualitySettings), "vSyncCount", sync);
        Track(frameChanges, typeof(Application), "targetFrameRate", fps);
        pacing = !focused ? "tlo / background: " + fps + " FPS" : sync > 0 ? fps + " FPS (VSync /" + sync + ")" : fps + " FPS (limit programowy / software cap)";
    }
    void OnApplicationFocus(bool value) { focused = value; if (Active) ApplyPacing(); }
    void OnEnable() { running = true; }
    void OnDisable() { running = false; RestoreAll(); }
    void OnDestroy()
    {
        running = false; RestoreAll();
        if (harmony != null) harmony.UnpatchSelf();
        if (self == this) self = null;
    }
    void OnGUI()
    {
        if (Time.realtimeSinceStartup > noticeUntil) return;
        GUI.Label(new Rect(12, 44, Math.Max(100, Screen.width - 24), 55),
            "Cooler: " + (Active ? pacing : "OFF") + " | profil/profile " + Clamp(profile.Value, 0, 2) +
            "\nF6: ON/OFF | Ctrl+F6: 0 limit, 1 laptop, 2 ciszej/quiet");
    }
    static bool NativeLimiterPre() { return !Active; }
    static void QualityPre() { if (Active) self.RestoreAll(); }
    static void QualityPost()
    {
        if (!Active) return;
        self.nextQuality = 0; self.ApplyPacing();
        try { self.ApplyQuality(); } catch (Exception e) { self.Logger.LogWarning("Cooler after quality settings: " + e.Message); }
    }
    void InstallHooks()
    {
        try
        {
            Assembly game = null;
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies()) if (a.GetName().Name == "Assembly-CSharp") { game = a; break; }
            if (game == null) throw new InvalidOperationException("Assembly-CSharp unavailable");
            string hash;
            using (FileStream file = File.OpenRead(game.Location)) using (SHA256 sha = SHA256.Create())
                hash = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "").ToLowerInvariant();
            if (hash != GameHash) throw new InvalidOperationException("uninspected game revision; only generic Unity frame cap enabled");
            harmony = new Harmony("local.mrprepper.cooler");
            Type limiter = game.GetType("FrameRateLimiter", true);
            foreach (string name in new string[] {"Start", "Update"})
                harmony.Patch(RequiredMethod(limiter, name), prefix: new HarmonyMethod(typeof(MrPrepperCooler).GetMethod("NativeLimiterPre", F)));
            Type quality = game.GetType("QualityManager", true);
            qualityMain = quality.GetField("main", F);
            if (qualityMain == null || !qualityMain.IsStatic) throw new MissingFieldException("QualityManager.main");
            harmony.Patch(RequiredMethod(quality, "SetQualitySettings"),
                prefix: new HarmonyMethod(typeof(MrPrepperCooler).GetMethod("QualityPre", F)),
                postfix: new HarmonyMethod(typeof(MrPrepperCooler).GetMethod("QualityPost", F)));
            hookStatus = "Native frame limiter and quality settings hooks found.";
        }
        catch (Exception e) { hookStatus = e.Message; Logger.LogWarning("Cooler: " + hookStatus); }
    }
    static MethodInfo RequiredMethod(Type type, string name)
    { MethodInfo m = type.GetMethod(name, F, null, Type.EmptyTypes, null); if (m == null) throw new MissingMethodException(type.Name, name); return m; }
}
