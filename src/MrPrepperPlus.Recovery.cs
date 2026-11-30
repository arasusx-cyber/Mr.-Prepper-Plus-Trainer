using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class MrPrepperPlus
{
    readonly HashSet<object> recoveredDialogues = new HashSet<object>();
    object lastRecoveryDialogue;
    bool recoveryReady, reentryReady;
    string recoverySupportError = "", reentrySupportError = "", recoveryLastReport = "";
    int dialogueRecoveries, locationReentries;
    int recoveryGeneration;
    class RecoveryUICallback
    {
        public MrPrepperPlus owner; public int generation; public Action callback;
        public void Invoke() { if (generation == owner.recoveryGeneration && callback != null) callback(); }
    }
    Reentry armedReentry, pendingReentry;
    class Reentry
    {
        public object location, loading, saves; public string scene;
        public int id; public float at, expires; public bool loadingStarted;
    }
    void InstallRecoverySupport()
    {
        try
        {
            RequireKnownGame();
            RequireMethod("MainPlayer", "BlockInput", new Type[] {typeof(bool)}, typeof(void));
            RequireMethod("MainCamera", "SetBlockCamera", new Type[] {typeof(bool), typeof(bool)}, typeof(void));
            RequireMethod("MainCamera", "ResetCursorToStandard", Type.EmptyTypes, typeof(void));
            RequireFields("MainCamera", "cMoveCameraSmoothly", "bOriginalCameraBlockingState", "bViewBlocked");
            RequireMethod("PrepperStatus", "NoInteruptionsMode", new Type[] {typeof(bool)}, typeof(void));
            RequireMethod("TimeControler", "SetBlockInput", new Type[] {typeof(bool)}, typeof(void));
            RequireFields("TimeControler", "blockTimeScaleChange", "iChangeTimeScale", "iSlowmo", "targetTimeScale");
            RequireMethod("Characters.DialogueUI", "StopTimerCoroutine", Type.EmptyTypes, typeof(void));
            RequireMethod("Characters.DialogueUI", "Hide", new Type[] {typeof(Action), typeof(bool)}, typeof(void));
            RequireMethod("Characters.DialogueUI", "set_Shown", new Type[] {typeof(bool)}, typeof(void));
            RequireMethod("Characters.Dialogue", "OnFinish", Type.EmptyTypes, typeof(void));
            foreach (string name in new string[] {"OnShown", "OnHid"})
                Method("Characters.DialogueUI", name, new Type[] {typeof(Action)}, "RecoveredUICallbackPre", null, null);
            foreach (string name in new string[] {"Show", "Hide"})
                Method("Characters.DialogueUI", name, new Type[] {typeof(Action), typeof(bool)}, "WrapRecoveryUICallbackPre", null, null);
            Method("Characters.DialogueUI", "SetTarget", new Type[] {TypeOf("Characters.Dialogue"), typeof(Transform), typeof(Vector3)}, null, "RecoveryDialogueTargetPost", null);
            Method("Characters.Dialogue", "Show", Type.EmptyTypes, "RecoveryDialogueShowPre", null, null);
            foreach (string name in new string[] {"MoveCamera", "OnFinish", "OnNextHide"})
                Method("Characters.Dialogue", name, Type.EmptyTypes, "RecoveredDialogueCallPre", null, null);
            recoveryReady = true;
        }
        catch (Exception e) { recoverySupportError = Error(e); Logger.LogWarning("Dialogue recovery: " + recoverySupportError); }
        try
        {
            RequireKnownGame();
            if (!recoveryReady) throw new InvalidOperationException("Dialogue cleanup unavailable");
            RequireMethod("LocationManager", "GetCurrentLocationID", Type.EmptyTypes, typeof(int));
            RequireMethod("LoadingScreen", "LoadLocation", new Type[] {typeof(string)}, typeof(void));
            RequireFields("LoadingScreen", "bIsCurrentlyLoading", "cLoadAsyncScene");
            RequireMethod("SaveingManager", "GatherSaveData", Type.EmptyTypes, typeof(void));
            reentryReady = true;
        }
        catch (Exception e) { reentrySupportError = Error(e); Logger.LogWarning("Location reentry: " + reentrySupportError); }
    }
    static void RecoveryDialogueTargetPost(object __0)
    { if (self != null && Live(__0)) self.lastRecoveryDialogue = __0; }
    static void RecoveryDialogueShowPre(object __instance)
    {
        if (self == null) return;
        self.recoveredDialogues.RemoveWhere(delegate(object d) { return !Live(d); });
        self.recoveredDialogues.Remove(__instance); self.lastRecoveryDialogue = __instance;
    }
    static void WrapRecoveryUICallbackPre(ref Action __0)
    {
        if (self == null || !self.recoveryReady) return;
        __0 = new RecoveryUICallback {owner = self, generation = self.recoveryGeneration, callback = __0}.Invoke;
    }
    static bool RecoveredUICallbackPre(Action __0)
    {
        RecoveryUICallback wrapped = __0 == null ? null : __0.Target as RecoveryUICallback;
        if (wrapped != null) return wrapped.generation == wrapped.owner.recoveryGeneration;
        return self == null || __0 == null || __0.Target == null || !self.recoveredDialogues.Contains(__0.Target);
    }
    static bool RecoveredDialogueCallPre(object __instance)
    { return self == null || !self.recoveredDialogues.Contains(__instance); }
    void StopRecoveryRoutine(object owner, string field)
    {
        object routine = Read(owner, field); if (routine == null) return;
        Type type = routine is IEnumerator ? typeof(IEnumerator) : typeof(Coroutine);
        Call(owner, "StopCoroutine", new Type[] {type}, routine); Write(owner, field, null);
    }
    void RecoveryStep(List<string> errors, string name, Action action)
    { try { action(); } catch (Exception e) { errors.Add(name + ": " + Error(e)); } }
    void UnstuckDialogue()
    {
        RequireKnownGame();
        if (!recoveryReady) throw new InvalidOperationException(L("Unstuck niedostępny: ", "Unstuck unavailable: ") + recoverySupportError);
        object player = Instance("MainPlayer"), camera = Instance("MainCamera"), ui = Instance("Characters.DialogueUI"), clock = Instance("TimeControler");
        if (Convert.ToBoolean(Read(player, "ForceDie"))) throw new InvalidOperationException(L("Trwa wymuszona sekwencja śmierci.", "A forced death sequence is active."));
        recoveryGeneration++;
        object current = Read(ui, "currentDialogue"), dialogue = Live(current) ? current : lastRecoveryDialogue;
        List<string> errors = new List<string>();
        RecoveryStep(errors, "dialogue timer", delegate { Call(ui, "StopTimerCoroutine", Type.EmptyTypes); });
        if (Live(dialogue))
        {
            RecoveryStep(errors, "pending dialogue show", delegate
            {
                object actions = Call(dialogue, "GetComponent", new Type[] {typeof(Type)}, TypeOf("DialogueActions"));
                if (Live(actions)) Call(actions, "CancelInvoke", new Type[] {typeof(string)}, "ShowIt");
            });
        }
        RecoveryStep(errors, "hide dialogue UI", delegate { Call(ui, "Hide", new Type[] {typeof(Action), typeof(bool)}, null, false); });
        if (Live(dialogue))
        {
            // OnFinish clears transient dialogue state. It does not run OnEndParagraphs or reward callbacks.
            RecoveryStep(errors, "finish dialogue cleanup", delegate
            {
                if (Live(current) || !Convert.ToBoolean(Read(dialogue, "Finished")))
                    Call(dialogue, "OnFinish", Type.EmptyTypes);
            });
            recoveredDialogues.Add(dialogue);
        }
        RecoveryStep(errors, "clear dialogue target", delegate { Write(ui, "currentDialogue", null); Write(ui, "Shown", false); });
        RecoveryStep(errors, "story controls", delegate { Call(Instance("PrepperStatus"), "NoInteruptionsMode", new Type[] {typeof(bool)}, false); });
        if (Live(dialogue)) RecoveryStep(errors, "dialogue calm state", delegate
        { Type buff = TypeOf("BuffType"); Call(Instance("BuffsManager"), "DeactivateBuff", new Type[] {buff}, Enum.Parse(buff, "KeepCalm")); });
        RecoveryStep(errors, "player controls", delegate { Call(player, "BlockInput", new Type[] {typeof(bool)}, false); });
        RecoveryStep(errors, "camera movement", delegate { StopRecoveryRoutine(camera, "cMoveCameraSmoothly"); Write(camera, "bOriginalCameraBlockingState", false); Write(camera, "bViewBlocked", false); });
        RecoveryStep(errors, "camera controls", delegate { Call(camera, "SetBlockCamera", new Type[] {typeof(bool), typeof(bool)}, false, true); Call(camera, "ResetCursorToStandard", Type.EmptyTypes); });
        RecoveryStep(errors, "clock controls", delegate { Call(clock, "SetBlockInput", new Type[] {typeof(bool)}, false); });
        if (!Convert.ToBoolean(ReadStatic("TimeControler", "inProgress")))
            RecoveryStep(errors, "clock speed", delegate
            {
                StopRecoveryRoutine(clock, "iChangeTimeScale"); StopRecoveryRoutine(clock, "iSlowmo");
                Write(clock, "blockTimeScaleChange", false);
                RestoreRecoveryClock();
            });
        GUIUtility.keyboardControl = 0; dialogueRecoveries++;
        recoveryLastReport = errors.Count == 0 ? L("Unstuck: przywrócono sterowanie po dialogu.", "Unstuck: dialogue controls restored.")
            : L("Unstuck częściowy: ", "Partial unstuck: ") + String.Join("; ", errors.ToArray());
        message = recoveryLastReport; Logger.LogInfo(recoveryLastReport);
    }
    void RestoreRecoveryClock()
    {
        float value = paused ? 0 : turbo ? FiniteClamp(speed.Value, 1, 8, 3) : 1;
        Write(Instance("TimeControler"), "targetTimeScale", value); SetScale(value);
    }
    Reentry CurrentReentry()
    {
        RequireKnownGame(); if (!reentryReady) throw new InvalidOperationException(L("Ponowne wejście niedostępne: ", "Reentry unavailable: ") + reentrySupportError);
        object location = Instance("LocationManager"), loading = Instance("LoadingScreen"), saves = Instance("SaveingManager");
        if (!Convert.ToBoolean(Read(saves, "WasLoaded"))) throw new InvalidOperationException(L("Poczekaj na zakończenie wczytywania gry.", "Wait for the game to finish loading."));
        if (Convert.ToBoolean(Read(loading, "bIsCurrentlyLoading")) || Read(loading, "cLoadAsyncScene") != null) throw new InvalidOperationException(L("Trwa wczytywanie lokacji.", "A location is loading."));
        int id = Convert.ToInt32(Call(location, "GetCurrentLocationID", Type.EmptyTypes));
        if (id <= 0 || SceneManager.sceneCount != 2) throw new InvalidOperationException(L("W domu użyj Unstuck. Ponowne wejście dotyczy osobnej lokacji.", "Use Unstuck at home. Reentry requires a separate location."));
        Scene scene = SceneManager.GetSceneAt(1);
        if (!scene.IsValid() || !scene.isLoaded || String.IsNullOrEmpty(scene.name)) throw new InvalidOperationException("Location scene unavailable");
        if (backupJob != null || pendingInventoryAction != null || giveRequest != null || manualSaveBusy || nativeSaveRoutines.Count > 0 || Convert.ToBoolean(ReadStatic("TimeControler", "inProgress")))
            throw new InvalidOperationException(L("Poczekaj na zakończenie operacji na przedmiotach lub pracy.", "Wait for the inventory operation or current job to finish."));
        return new Reentry {location = location, loading = loading, saves = saves, scene = scene.name, id = id};
    }
    static bool SameReentry(Reentry a, Reentry b)
    { return a != null && b != null && System.Object.ReferenceEquals(a.location,b.location) && System.Object.ReferenceEquals(a.loading,b.loading) && System.Object.ReferenceEquals(a.saves,b.saves) && a.id == b.id && a.scene == b.scene; }
    void ArmLocationReentry()
    { armedReentry = CurrentReentry(); armedReentry.expires = Time.realtimeSinceStartup + 20; }
    void ConfirmLocationReentry()
    {
        Reentry now = CurrentReentry();
        if (!SameReentry(armedReentry, now) || Time.realtimeSinceStartup > armedReentry.expires) throw new InvalidOperationException(L("Zmieniła się lokacja. Przygotuj ponowne wejście jeszcze raz.", "Location changed. Prepare reentry again."));
        if (pendingReentry != null) throw new InvalidOperationException("Reentry already pending");
        UnstuckDialogue(); now.at = Time.realtimeSinceStartup + .25f; pendingReentry = now; armedReentry = null; open = false;
        message = L("Przygotowanie ponownego wejścia z bieżącym postępem…", "Preparing reentry with current progress…");
    }
    void CancelPendingRecovery()
    { armedReentry = null; if (pendingReentry != null && !pendingReentry.loadingStarted) pendingReentry = null; }
    void PollRecovery()
    {
        if (armedReentry != null && Time.realtimeSinceStartup > armedReentry.expires) armedReentry = null;
        Reentry request = pendingReentry; if (request == null || Time.realtimeSinceStartup < request.at) return;
        try
        {
            if (!request.loadingStarted)
            {
                if (!SameReentry(request, CurrentReentry())) throw new InvalidOperationException("Location changed before reentry");
                object ui = Instance("Characters.DialogueUI");
                if (Live(Read(ui, "currentDialogue"))) throw new InvalidOperationException(L("Rozmowa ruszyła dalej — ponowne wejście anulowane.", "Dialogue resumed; reentry cancelled."));
                // Collect current state in memory; do not call SaveFile, LoadGame, QuickLoad or ReloadScene.
                Call(request.saves, "GatherSaveData", Type.EmptyTypes);
                if (!SameReentry(request, CurrentReentry())) throw new InvalidOperationException("Location changed during snapshot");
                Call(request.loading, "LoadLocation", new Type[] {typeof(string)}, request.scene);
                request.loadingStarted = true; request.at = Time.realtimeSinceStartup + .5f; request.expires = Time.realtimeSinceStartup + 120;
                locationReentries++; return;
            }
            if (Time.realtimeSinceStartup > request.expires) throw new InvalidOperationException("Reentry monitoring timed out; the game controls loading");
            if (!System.Object.ReferenceEquals(request.saves, Instance("SaveingManager")) || !System.Object.ReferenceEquals(request.location, Instance("LocationManager"))) throw new InvalidOperationException("Game context changed during loading");
            if (Convert.ToBoolean(Read(request.loading, "bIsCurrentlyLoading")) || Read(request.loading, "cLoadAsyncScene") != null) return;
            if (Convert.ToInt32(Call(request.location, "GetCurrentLocationID", Type.EmptyTypes)) != request.id || SceneManager.sceneCount != 2 || SceneManager.GetSceneAt(1).name != request.scene)
                throw new InvalidOperationException("Different location loaded; reentry monitoring stopped");
            pendingReentry = null;
            if (!Convert.ToBoolean(ReadStatic("TimeControler", "inProgress"))) RestoreRecoveryClock();
            message = L("Ponownie wszedłeś do lokacji z bieżącym postępem.", "Reentered the location with current progress.");
        }
        catch (Exception e) { pendingReentry = null; message = Error(e); Logger.LogWarning("Reentry: " + message); }
    }
    void DrawRecovery()
    {
        GUILayout.Label(L("Pomoc po zablokowanym dialogu", "Recovery after a stuck dialogue"));
        GUI.enabled = recoveryReady && pendingReentry == null;
        if (GUILayout.Button(L("UNSTUCK po dialogu — odblokuj sterowanie", "UNSTUCK after dialogue — restore controls"))) Safe(UnstuckDialogue);
        GUI.enabled = reentryReady && pendingReentry == null;
        if (armedReentry == null)
        {
            if (GUILayout.Button(L("Przygotuj ponowne wejście do bieżącej lokacji", "Prepare reentry into the current location"))) Safe(ArmLocationReentry);
        }
        else
        {
            GUILayout.Label(L("Bieżący postęp, pozycja przy wejściu. Lokacja: ", "Current progress, entrance position. Location: ") + armedReentry.scene, wrapStyle);
            if (GUILayout.Button(L("POTWIERDŹ ponowne wejście", "CONFIRM reentry"))) Safe(ConfirmLocationReentry);
            if (GUILayout.Button(L("Anuluj", "Cancel"))) armedReentry = null;
        }
        GUI.enabled = true;
        if (!recoveryReady) GUILayout.Label(recoverySupportError, wrapStyle);
        if (!reentryReady) GUILayout.Label(reentrySupportError, wrapStyle);
        if (recoveryLastReport.Length > 0) GUILayout.Label(recoveryLastReport, wrapStyle);
        GUILayout.Space(10);
    }
}
