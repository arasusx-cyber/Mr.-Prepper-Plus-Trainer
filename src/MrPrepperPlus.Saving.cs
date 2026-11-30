using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using UnityEngine;
using Object = System.Object;

public partial class MrPrepperPlus
{
    bool manualSaveReady, manualSaveBusy;
    string manualSaveSupportError = "", lastManualSaveReport = "", lastManualSaveBackup = "";
    float nextManualSave;
    int manualSaves;
    readonly HashSet<object> nativeSaveRoutines = new HashSet<object>();
    class NativeSaveTracker : IEnumerator, IDisposable
    {
        public MrPrepperPlus owner; public IEnumerator inner; bool finished;
        public object Current { get { return inner.Current; } }
        public bool MoveNext()
        {
            if (finished) return false;
            try { if (inner.MoveNext()) return true; Dispose(); return false; }
            catch { Dispose(); throw; }
        }
        public void Reset() { throw new NotSupportedException(); }
        public void Dispose()
        {
            if (finished) return; finished = true; owner.nativeSaveRoutines.Remove(this);
            IDisposable disposable = inner as IDisposable; if (disposable != null) disposable.Dispose();
        }
    }

    void InstallManualSaveSupport()
    {
        try
        {
            RequireCalendarContextAPI();
            RequireFields("SaveingManager", "saveName"); RequireFields("PlayerData", "IsNapSave");
            RequireMethod("SaveingManager", "GetSavePath", Type.EmptyTypes, typeof(string));
            RequireMethod("SaveingManager", "GatherSaveData", Type.EmptyTypes, typeof(void));
            RequireMethod("SaveingManager", "InterialSave", Type.EmptyTypes, typeof(void));
            PatchMethod(RequireMethod("SaveingManager", "ISaveAsync", Type.EmptyTypes, typeof(IEnumerator)), null, "NativeSaveRoutinePost", null);
            manualSaveReady = true; manualSaveSupportError = "";
        }
        catch (Exception e) { manualSaveSupportError = Error(e); Logger.LogWarning("Manual save: " + manualSaveSupportError); }
    }
    static void NativeSaveRoutinePost(ref IEnumerator __result)
    {
        if (self == null || __result == null) return;
        NativeSaveTracker tracker = new NativeSaveTracker {owner = self, inner = __result}; self.nativeSaveRoutines.Add(tracker); __result = tracker;
    }
    string CurrentManualSavePath(object saves)
    {
        string name = Convert.ToString(Read(saves, "saveName"));
        if (String.IsNullOrEmpty(name) || name != Path.GetFileName(name) || name.IndexOfAny(new char[] {'/', '\\', ':'}) >= 0 || !name.EndsWith(".prp", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(L("Brak prawidłowego, aktywnego slotu zapisu.", "No valid active save slot."));
        string folder = Convert.ToString(Call(saves, "GetSavePath", Type.EmptyTypes));
        if (String.IsNullOrEmpty(folder) || !Path.IsPathRooted(folder)) throw new InvalidOperationException("Save directory unavailable");
        return Path.GetFullPath(Path.Combine(folder, name));
    }
    void SaveNow()
    {
        RequireKnownGame();
        if (!manualSaveReady) throw new InvalidOperationException(L("Zapis niedostępny: ", "Save unavailable: ") + manualSaveSupportError);
        if (Time.realtimeSinceStartup < nextManualSave) throw new InvalidOperationException(L("Poczekaj chwilę przed kolejnym zapisem.", "Wait a moment before saving again."));
        DayContext context = CurrentDayContext(); string path = CurrentManualSavePath(context.saves);
        string backup = "";
        // Preserve the actual active slot before the native serializer can overwrite it.
        if (File.Exists(path))
        {
            string folder = Path.Combine(Paths.BepInExRootPath, "MrPrepperPlusManualSaveBackups", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(folder); backup = Path.Combine(folder, Path.GetFileName(path));
            File.Copy(path, backup, false); lastManualSaveBackup = backup;
        }
        if (!SameDayContext(context, CurrentDayContext()) || CurrentManualSavePath(context.saves) != path)
            throw new InvalidOperationException(L("Zmieniła się wczytana gra. Powtórz zapis.", "The loaded game changed. Retry saving."));
        armedDayJump = null; armedReentry = null; manualSaveBusy = true; nextManualSave = Time.realtimeSinceStartup + 1;
        object oldNapFlag = Read(context.data, "IsNapSave");
        try
        {
            // Match a native mid-day/nap save, synchronously: no sleep or new-day resets.
            Write(context.data, "IsNapSave", true);
            Call(context.saves, "GatherSaveData", Type.EmptyTypes);
            if (!Object.ReferenceEquals(context.data, Read(context.saves, "data")) || CurrentManualSavePath(context.saves) != path)
                throw new InvalidOperationException("Save context changed while gathering state");
            Call(context.saves, "InterialSave", Type.EmptyTypes);
            if (!File.Exists(path) || new FileInfo(path).Length == 0) throw new IOException("Native save did not produce a nonempty file");
            manualSaves++; lastManualSaveReport = L("Zapisano bieżący postęp w slocie: ", "Current progress saved to slot: ") + Path.GetFileName(path)
                + (backup.Length == 0 ? "" : L(". Poprzedni plik zachowano w kopii.", ". A copy of the previous file was kept."));
            message = lastManualSaveReport; Logger.LogInfo(lastManualSaveReport);
        }
        catch (Exception e)
        {
            try { Write(context.data, "IsNapSave", oldNapFlag); } catch { }
            lastManualSaveReport = L("Zapis nie został potwierdzony: ", "Save was not confirmed: ") + Error(e);
            if (backup.Length > 0) lastManualSaveReport += L(". Poprzedni plik: ", ". Previous file: ") + backup;
            Logger.LogWarning(lastManualSaveReport); throw new IOException(lastManualSaveReport, e);
        }
        finally { manualSaveBusy = false; }
    }
    void DrawManualSave()
    {
        GUI.enabled = manualSaveReady && !manualSaveBusy && nativeSaveRoutines.Count == 0 && Time.realtimeSinceStartup >= nextManualSave;
        if (GUILayout.Button(L("ZAPISZ TERAZ — bieżący slot, bez spania", "SAVE NOW — current slot, without sleeping"))) Safe(SaveNow);
        GUI.enabled = true;
        GUILayout.Label(L("Zapisuje bieżący plecak i postęp bez zmiany dnia. Poprzedni plik slotu trafia do BepInEx/MrPrepperPlusManualSaveBackups. Użyj po zakończeniu rozmowy lub pracy.", "Saves current inventory and progress without changing the day. The previous slot file is copied to BepInEx/MrPrepperPlusManualSaveBackups. Use after dialogue or work finishes."), wrapStyle);
        if (!manualSaveReady) GUILayout.Label(manualSaveSupportError, wrapStyle);
        if (lastManualSaveReport.Length > 0) GUILayout.Label(lastManualSaveReport, wrapStyle);
    }
}
