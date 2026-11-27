using System;
using BepInEx.Configuration;
using UnityEngine;

public partial class MrPrepperPlus
{
    ConfigEntry<bool> rememberEnabledOptions;
    readonly ConfigEntry<bool>[] startupOptions = new ConfigEntry<bool>[FeatureCount];
    readonly bool[] pendingStartupOptions = new bool[FeatureCount];
    bool shuttingDown;
    float nextStartupRestore;
    static bool PersistentOption(int i)
    { return i == 1 || i == 5 || (i >= 8 && i < FeatureCount && i != 16 && i != 26); }
    void InitPersistenceSettings()
    {
        rememberEnabledOptions = Config.Bind("StartupV1", "RememberEnabledOptions", true);
        for (int i = 0; i < FeatureCount; i++)
        {
            if (!PersistentOption(i)) continue;
            startupOptions[i] = Config.Bind("StartupV1", ids[i], false);
            pendingStartupOptions[i] = rememberEnabledOptions.Value && startupOptions[i].Value;
        }
    }
    bool CaptureEnabledOptions()
    {
        if (shuttingDown || rememberEnabledOptions == null) return false;
        bool changed = false;
        for (int i = 0; i < FeatureCount; i++)
        {
            if (!PersistentOption(i)) continue;
            bool wanted = rememberEnabledOptions.Value && (Enabled(i) || pendingStartupOptions[i]);
            if (startupOptions[i].Value == wanted) continue;
            startupOptions[i].Value = wanted; changed = true;
        }
        return changed;
    }
    void ClearPendingStartup()
    { Array.Clear(pendingStartupOptions, 0, pendingStartupOptions.Length); }
    int PendingStartupCount()
    { int count = 0; foreach (bool pending in pendingStartupOptions) if (pending) count++; return count; }
    void ForgetPendingAction(int i)
    {
        if (PersistentOption(i)) pendingStartupOptions[i] = false;
        if (i == 4 || i == 7) pendingStartupOptions[1] = false;
    }
    void SetRememberEnabledOptions(bool enabled)
    {
        rememberEnabledOptions.Value = enabled;
        ClearPendingStartup();
        SaveSettings();
    }
    void RestoreEnabledOptions()
    {
        if (shuttingDown || !rememberEnabledOptions.Value || PendingStartupCount() == 0 || Time.realtimeSinceStartup < nextStartupRestore) return;
        nextStartupRestore = Time.realtimeSinceStartup + .5f;
        if (!knownGame || Time.timeScale <= 0) return;
        // Native late-load callbacks initialize inventory, status and movement before WasLoaded becomes true.
        try
        {
            if (!Convert.ToBoolean(Read(Instance("SaveingManager"), "WasLoaded"))) return;
            Instance("MainPlayer"); Instance("PrepperStatus"); Instance("TimeControler");
        }
        catch { return; }
        int restored = 0, skipped = 0;
        for (int i = 0; i < FeatureCount; i++)
        {
            if (!pendingStartupOptions[i]) continue;
            if (!available[i] || (i == 25 && !experimentalStacks.Value))
            { pendingStartupOptions[i] = false; skipped++; continue; }
            try
            {
                if (!Enabled(i))
                {
                    if (i == 1) Turbo();
                    else if (i == 5) Protect();
                    else ToggleCheat(i);
                }
                pendingStartupOptions[i] = false; restored++;
            }
            catch (Exception e) { Fail(i, e); }
        }
        if (restored == 0 && skipped == 0) return;
        SaveSettings();
        message = L("Przywrócono zapamiętane opcje: ", "Restored remembered options: ") + restored;
        if (skipped > 0) message += L(". Pominięto niedostępne: ", ". Skipped unavailable: ") + skipped;
        Logger.LogInfo(message);
    }
}
