using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using BepInEx.Configuration;
using UnityEngine;
class Program
{
    const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static readonly Type T = typeof(MrPrepperCooler);
    static readonly List<object> results = new List<object>();
    static int failed;
    static void Assert(bool pass, string why) { if (!pass) throw new Exception(why); }
    static object Call(object p, string name, params object[] args) { try { return T.GetMethod(name, F).Invoke(p, args); } catch (TargetInvocationException e) { throw e.InnerException; } }
    static ConfigEntry<V> C<V>(MrPrepperCooler p, string name) { return (ConfigEntry<V>)T.GetField(name, F).GetValue(p); }
    static MrPrepperCooler Plugin(int hz = 60)
    {
        Screen.currentResolution = new Resolution {refreshRate = hz}; Time.realtimeSinceStartup = 1;
        Application.targetFrameRate = 60; Application.runInBackground = true; Application.isFocused = true;
        QualitySettings.vSyncCount = 1; QualitySettings.shadowDistance = 100; QualitySettings.shadowResolution = ShadowResolution.High; QualitySettings.pixelLightCount = 4; QualitySettings.realtimeReflectionProbes = true;
        QualityManager.main = new QualityManager(); Input.down.Clear(); Input.held.Clear();
        var p = new MrPrepperCooler(); Call(p, "Awake"); T.GetField("qualityMain", F).SetValue(p, typeof(QualityManager).GetField("main")); return p;
    }
    static void Tick(MrPrepperCooler p) { Time.realtimeSinceStartup += 2; Call(p, "LateUpdate"); }
    static void Test(string name, Action action)
    { try { action(); results.Add(new {name, passed = true}); Console.WriteLine("PASS " + name); } catch (Exception e) { failed++; results.Add(new {name, passed = false, error = e.ToString()}); Console.WriteLine("FAIL " + name + ": " + e.Message); } }
    static void Main()
    {
        Test("refresh_divisors_preserve_real_30_fps_when_possible", () =>
        { foreach (int hz in new[] {30, 60, 90, 120}) Assert(MrPrepperCooler.ChooseVSync(hz, 30, true) == hz / 30, "wrong divisor " + hz); });
        Test("unsupported_refresh_uses_software_cap_instead_of_ignoring_target", () =>
        { foreach (int hz in new[] {0, 50, 75, 144, 165, 240}) Assert(MrPrepperCooler.ChooseVSync(hz, 30, true) == 0, "bad VSync " + hz); Assert(MrPrepperCooler.ChooseVSync(60, 30, false) == 0, "preference ignored"); });
        Test("default_caps_30_and_leaves_image_settings_unchanged", () =>
        { var p = Plugin(); Tick(p); Assert(Application.targetFrameRate == 30 && QualitySettings.vSyncCount == 2, "cap missing"); Assert(QualitySettings.shadowDistance == 100 && QualityManager.main.hPostProcessingProfile.ambientOcclusion.enabled && QualityManager.main.hDepthOfField.enabled, "default changed quality"); });
        Test("144_hz_has_vsync_disabled_and_software_30_cap", () =>
        { var p = Plugin(144); Assert(QualitySettings.vSyncCount == 0 && Application.targetFrameRate == 30, "target would be ignored"); });
        Test("game_fps_overrides_are_corrected_by_late_update", () =>
        { var p = Plugin(); Application.targetFrameRate = 144; QualitySettings.vSyncCount = 0; Tick(p); Assert(Application.targetFrameRate == 30 && QualitySettings.vSyncCount == 2, "override persists"); });
        Test("background_pause_and_low_fps_then_focus_restore", () =>
        { var p = Plugin(); Call(p, "OnApplicationFocus", false); Assert(!Application.runInBackground && Application.targetFrameRate == 5 && QualitySettings.vSyncCount == 0, "background busy"); Call(p, "OnApplicationFocus", true); Assert(Application.targetFrameRate == 30 && QualitySettings.vSyncCount == 2, "foreground not restored"); });
        Test("background_pause_is_optional", () =>
        { var p = Plugin(); C<bool>(p, "pauseInBackground").Value = false; Call(p, "OnApplicationFocus", false); Assert(Application.runInBackground && Application.targetFrameRate == 5, "optional background ignored"); });
        Test("f6_disables_and_restores_original_settings", () =>
        { var p = Plugin(); Input.down.Add(KeyCode.F6); Call(p, "Update"); Assert(!C<bool>(p, "activeSetting").Value && Application.targetFrameRate == 60 && QualitySettings.vSyncCount == 1 && Application.runInBackground, "original settings lost"); Assert((bool)Call(null, "NativeLimiterPre"), "native limiter still blocked"); });
        Test("ctrl_f6_cycles_quality_without_toggling_enabled", () =>
        { var p = Plugin(); Input.down.Add(KeyCode.F6); Input.held.Add(KeyCode.LeftControl); Call(p, "Update"); Assert(C<int>(p, "profile").Value == 1 && C<bool>(p, "activeSetting").Value, "hotkey conflict"); });
        Test("laptop_profile_disables_expensive_effects_and_caps_shadows", () =>
        { var p = Plugin(); C<int>(p, "profile").Value = 1; Tick(p); var q = QualityManager.main; Assert(QualitySettings.shadowDistance == 40 && QualitySettings.pixelLightCount == 2 && QualitySettings.shadowResolution == ShadowResolution.Medium && !QualitySettings.realtimeReflectionProbes, "globals not reduced"); Assert(!q.hScreenSpaceAmbientObscurance.enabled && !q.hPostProcessingProfile.ambientOcclusion.enabled && !q.hPostProcessingProfile.screenSpaceReflection.enabled && !q.hPostProcessingProfile.motionBlur.enabled, "effects retained"); Assert(q.hDepthOfField.enabled && q.hPostProcessingProfile.bloom.enabled, "strong profile used"); });
        Test("quiet_profile_then_limit_only_restores_effect_properties", () =>
        { var p = Plugin(); C<int>(p, "profile").Value = 2; Tick(p); var q = QualityManager.main; Assert(!q.hDepthOfField.enabled && !q.hAntialiasing.enabled && !q.hPostProcessingProfile.bloom.enabled && QualitySettings.shadowDistance == 20, "quiet profile incomplete"); C<int>(p, "profile").Value = 0; Tick(p); Assert(q.hDepthOfField.enabled && q.hPostProcessingProfile.bloom.enabled && QualitySettings.shadowDistance == 100 && QualitySettings.shadowResolution == ShadowResolution.High, "original quality not restored"); });
        Test("profiles_do_not_increase_already_lower_quality", () =>
        { var p = Plugin(); QualitySettings.shadowDistance = 10; QualitySettings.pixelLightCount = 0; QualitySettings.shadowResolution = ShadowResolution.Low; C<int>(p, "profile").Value = 1; Tick(p); Assert(QualitySettings.shadowDistance == 10 && QualitySettings.pixelLightCount == 0 && QualitySettings.shadowResolution == ShadowResolution.Low, "lower quality increased"); });
        Test("scene_replacement_restores_old_effects_and_applies_new", () =>
        { var p = Plugin(); C<int>(p, "profile").Value = 2; Tick(p); var old = QualityManager.main; QualityManager.main = new QualityManager(); Tick(p); Assert(old.hDepthOfField.enabled && !QualityManager.main.hDepthOfField.enabled, "scene owner leaked"); });
        Test("native_quality_change_becomes_new_restore_baseline", () =>
        { var p = Plugin(); C<int>(p, "profile").Value = 1; Tick(p); Call(null, "QualityPre"); QualitySettings.shadowDistance = 60; Application.targetFrameRate = 72; QualitySettings.vSyncCount = 0; Call(null, "QualityPost"); Assert(QualitySettings.shadowDistance == 40 && Application.targetFrameRate == 30, "new settings bypassed cap"); C<bool>(p, "activeSetting").Value = false; Tick(p); Assert(QualitySettings.shadowDistance == 60 && Application.targetFrameRate == 72 && QualitySettings.vSyncCount == 0, "user setting lost"); });
        Test("external_change_is_preserved_if_disabled_before_reapply", () =>
        { var p = Plugin(); Application.targetFrameRate = 75; C<bool>(p, "activeSetting").Value = false; Tick(p); Assert(Application.targetFrameRate == 75, "external setting overwritten"); });
        Test("component_disable_restores_own_overrides", () =>
        { var p = Plugin(); C<int>(p, "profile").Value = 2; Tick(p); Call(p, "OnDisable"); Assert(QualityManager.main.hDepthOfField.enabled && QualitySettings.shadowDistance == 100 && Application.targetFrameRate == 60 && (bool)Call(null, "NativeLimiterPre"), "component cleanup missing"); });
        Test("invalid_config_is_clamped", () =>
        { var p = Plugin(); C<int>(p, "targetFPS").Value = int.MaxValue; C<int>(p, "profile").Value = -4; Tick(p); Assert(Application.targetFrameRate == 120 && QualitySettings.shadowDistance == 100, "invalid config escaped"); C<int>(p, "backgroundFPS").Value = -10; Call(p, "OnApplicationFocus", false); Assert(Application.targetFrameRate == 1, "negative frame cap"); });
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "test-results.json"), JsonSerializer.Serialize(new {realUnity = false, realHarmony = false, results}, new JsonSerializerOptions {WriteIndented = true}));
        Console.WriteLine("RESULT " + (results.Count - failed) + "/" + results.Count + " passed; behavioral fixture, not live Unity."); Environment.ExitCode = failed == 0 ? 0 : 1;
    }
}
