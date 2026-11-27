using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using UnityEngine;

public partial class MrPrepperPlus
{
    const string SupportedGameHash = "6518fce1cdc9d9c97d8ddfce4341da20e8c94ca6b2e11f0b99c0cbbb10b6bf15";
    bool knownGame, nightSuppressed;
    string gameHash = "";
    object nightOwner, trackedTimer;
    long timerGeneration;
    float nextSaveDiscovery;
    readonly List<BuilderJob> builderJobs = new List<BuilderJob>();
    readonly List<CraftSession> craftSessions = new List<CraftSession>();
    RoomJob roomJob;
    class BuilderJob { public object builder, timer; public long generation; }
    class RoomJob { public object room, timer; public long generation; }
    class CraftSession
    {
        public object manager, item, timer;
        public long generation;
        public bool suspended, disposed, fastConfigured;
    }
    void InspectGameBinary()
    {
        try
        {
            if (game == null || !File.Exists(game.Location)) return;
            using (FileStream stream = File.OpenRead(game.Location))
            using (SHA256 sha = SHA256.Create()) gameHash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
            knownGame = gameHash == SupportedGameHash;
        }
        catch (Exception e) { Logger.LogWarning("Game fingerprint: " + Error(e)); }
    }
    void RequireKnownGame()
    {
        if (!knownGame) throw new InvalidOperationException(L("Ta funkcja wymaga sprawdzonej rewizji Assembly-CSharp.dll. SHA-256: ", "This feature requires the inspected Assembly-CSharp.dll revision. SHA-256: ") + gameHash);
    }
    object ReadStatic(string type, string field)
    {
        FieldInfo f = FindField(TypeOf(type), field);
        if (f == null || !f.IsStatic) throw new MissingFieldException(type, field);
        return f.GetValue(null);
    }
    void WriteStatic(string type, string field, object value)
    {
        FieldInfo f = FindField(TypeOf(type), field);
        if (f == null || !f.IsStatic) throw new MissingFieldException(type, field);
        f.SetValue(null, TypedValue(value, f.FieldType));
    }
    void RequireFields(string type, params string[] fields)
    {
        Type t = TypeOf(type);
        foreach (string field in fields) if (FindField(t, field) == null) throw new MissingFieldException(type, field);
    }
    void InstallAdvancedPatches()
    {
        bool trackerReady = false, builderReady = false, roomReady = false, craftReady = false;
        PartCheck(29, "clock ownership", delegate
        {
            RequireKnownGame();
            RequireFields("TimeControler", "currentCountdownMinutes", "inProgress", "realTime", "minuteTime", "factor");
            RequireMethod("TimeControler", "Countdown", Type.EmptyTypes, typeof(void));
            PatchMethod(RequireMethod("TimeControler", "StartCountdown", new Type[] {typeof(int)}, typeof(void)), null, "CountdownStartedPost", null);
            trackerReady = true;
        });
        PartCheck(12, "running builder duration", delegate
        {
            RequireKnownGame();
            if (!trackerReady) throw new InvalidOperationException("Clock tracker unavailable");
            RequireFields("BuilderManager", "finishTime", "_remainingMinutes", "building");
            RequireMethod("BuilderManager", "StopBuilding", new Type[] {typeof(bool)}, typeof(void));
            RequireMethod("BuilderManager", "OnFinishBuilding", Type.EmptyTypes, typeof(void));
            PatchMethod(RequireMethod("BuilderManager", "FastForwardTime", new Type[] {typeof(int)}, typeof(void)), "BuilderClockPre", "BuilderClockPost", null);
            builderReady = true;
        });
        PartCheck(29, "builders / repairs / rocket stages", delegate
        { RequireKnownGame(); if (!builderReady) throw new InvalidOperationException("Builder timer hook unavailable"); });
        PartCheck(29, "rooms", delegate
        {
            RequireKnownGame();
            if (!trackerReady) throw new InvalidOperationException("Clock tracker unavailable");
            RequireFields("RoomManager", "fConstructionProgress", "bConstructed");
            RequireFields("MainPlayer", "hBuildingRoom");
            PatchMethod(RequireMethod("RoomManager", "AddProgress", Type.EmptyTypes, typeof(float)), "InstantRoomPre", "InstantRoomPost", null);
            roomReady = true;
        });
        available[29] = builderReady || roomReady;
        PartCheck(13, "workbench timing (minimum override)", delegate
        {
            RequireKnownGame();
            if (!trackerReady) throw new InvalidOperationException("Clock tracker unavailable");
            RequireFields("CraftingManager", "currentOrder", "craftingInProgress", "allMinutesForCraftAnim", "singleTiemMinutes");
            RequireFields("ItemControl", "quantity", "minutes", "startMinutes", "nextMinutesDone");
            RequireMethod("CraftingManager", "Continue", new Type[] {TypeOf("CraftingManager+Order")}, typeof(void));
            RequireMethod("CraftingManager", "Hold", Type.EmptyTypes, typeof(void));
            RequireMethod("TimeControler", "Stop", Type.EmptyTypes, typeof(void));
            PatchMethod(RequireMethod("CraftingManager", "UpdateProgress", Type.EmptyTypes, typeof(IEnumerator)), null, "CraftRoutinePost", null);
            craftReady = true;
        });
        PartCheck(30, "native workbench order completion", delegate
        { RequireKnownGame(); if (!craftReady) throw new InvalidOperationException("Craft coroutine hook unavailable"); });
        available[30] = craftReady;
        PartCheck(27, "normal faint/death", delegate
        {
            RequireKnownGame(); RequireFields("V1PlayerHealth", "agentTriggeredDeath"); RequireFields("MainPlayer", "ForceDie");
            PatchMethod(RequireMethod("V1PlayerHealth", "Dead", Type.EmptyTypes, typeof(void)), "NoFaintPre", null, null);
        });
        PartCheck(27, "night collapse", delegate
        {
            RequireKnownGame();
            PatchMethod(RequireMethod("V1PlayerHealth", "SoftDead", Type.EmptyTypes, typeof(void)), "SoftDeathPre", null, null);
        });
        PartCheck(28, "night controller", delegate
        {
            RequireKnownGame();
            RequireFields("SleepManager", "state", "sleepTime", "timeLoseSightValue", "clock");
            RequireMethod("SleepManager", "IsSleeping", Type.EmptyTypes, typeof(bool));
            RequireMethod("SleepManager", "TiredBlure", new Type[] {typeof(bool)}, typeof(void));
            RequireMethod("SleepManager", "ChangeState", new Type[] {TypeOf("SleepManager+State")}, typeof(void));
            RequireMethod("BuffsManager", "DeactivateBuff", new Type[] {TypeOf("BuffType")}, typeof(void));
            PatchMethod(RequireMethod("SleepManager", "SleepTime", Type.EmptyTypes, typeof(void)), "NightStartPre", null, null);
        });
        PartCheck(28, "already-running night coroutine", delegate
        {
            RequireKnownGame(); MethodInfo move = null;
            foreach (Type nested in TypeOf("SleepManager").GetNestedTypes(F))
                if (nested.Name.StartsWith("<SleepTimeControler>", StringComparison.Ordinal))
                {
                    MethodInfo candidate = nested.GetMethod("MoveNext", F);
                    if (candidate == null || candidate.ReturnType != typeof(bool) || FindField(nested, "<>4__this") == null) continue;
                    if (move != null) throw new AmbiguousMatchException("SleepTimeControler iterator");
                    move = candidate;
                }
            if (move == null) throw new MissingMethodException("SleepTimeControler.MoveNext");
            PatchMethod(move, "NightRoutinePre", null, null);
        });
    }
    bool OwnsTimer(object timer, long generation)
    {
        if (!Live(timer) || generation != timerGeneration || !System.Object.ReferenceEquals(timer, trackedTimer)) return false;
        try { return System.Object.ReferenceEquals(timer, Instance("TimeControler")); } catch { return false; }
    }
    static void CountdownStartedPost(object __instance)
    { if (self != null) { self.trackedTimer = __instance; self.timerGeneration++; } }
    static void BuilderClockPre(ref int __0)
    { if ((On(12) || On(29)) && __0 > 1) __0 = 1; }
    static void BuilderClockPost(object __instance)
    {
        if (self == null || !self.knownGame) return;
        try
        {
            self.builderJobs.RemoveAll(delegate(BuilderJob job) { return !Live(job.builder) || System.Object.ReferenceEquals(job.builder, __instance); });
            self.builderJobs.Add(new BuilderJob {builder = __instance, timer = self.trackedTimer, generation = self.timerGeneration});
            if (On(12)) Hit(12, "running builder duration");
        }
        catch (Exception e) { self.Fail(29, e); }
    }
    int NowMinutes()
    { return Convert.ToInt32(Call(ReadStatic("TimeControler", "realTime"), "ToMinutes", Type.EmptyTypes)); }
    void CompleteBuilder(BuilderJob job)
    {
        Write(job.builder, "finishTime", NowMinutes()); Write(job.builder, "_remainingMinutes", 0);
        // Native OnFFStop normally performs StopBuilding + OnFinishBuilding.
        if (Convert.ToBoolean(Read(job.timer, "inProgress"))) FinishNativeCountdown(job.timer);
        if (OwnsTimer(job.timer, job.generation) && Convert.ToBoolean(Read(job.builder, "building")))
        {
            Call(job.builder, "StopBuilding", new Type[] {typeof(bool)}, false);
            if (Convert.ToBoolean(Call(job.builder, "IsWorkDone", Type.EmptyTypes))) Call(job.builder, "OnFinishBuilding", Type.EmptyTypes);
        }
        Applied(29); Hit(29, "builders / repairs / rocket stages");
    }
    static void InstantRoomPre(object __instance, ref bool __state)
    {
        __state = false;
        if (!On(29)) return;
        try
        {
            object active = Read(self.Instance("MainPlayer"), "hBuildingRoom");
            if (!System.Object.ReferenceEquals(active, __instance) || Convert.ToBoolean(Read(__instance, "bConstructed"))) return;
            if (Convert.ToSingle(Read(__instance, "fConstructionProgress")) >= 1f) return;
            // Leave bConstructed false so the original reward/graph finalization runs.
            Write(__instance, "fConstructionProgress", 1f); __state = true;
        }
        catch (Exception e) { self.Fail(29, e); }
    }
    static void InstantRoomPost(object __instance, float __result, bool __state)
    {
        if (!__state || self == null || __result != 1f) return;
        self.roomJob = new RoomJob {room = __instance, timer = self.trackedTimer, generation = self.timerGeneration};
        Hit(29, "rooms");
    }
    object CurrentCraftItem() { return Read(ReadStatic("CraftingManager", "currentOrder"), "item"); }
    bool ActiveCraft(CraftSession session)
    {
        try
        {
            return Live(session.manager) && Convert.ToBoolean(ReadStatic("CraftingManager", "craftingInProgress")) &&
                System.Object.ReferenceEquals(Instance("CraftingManager"), session.manager) &&
                System.Object.ReferenceEquals(CurrentCraftItem(), session.item) && Convert.ToInt32(Read(session.item, "quantity")) > 0;
        }
        catch { return false; }
    }
    void CancelCountdown(object timer) { Call(timer, "CancelInvoke", new Type[] {typeof(string)}, "Countdown"); }
    void FinishNativeCountdown(object timer)
    {
        CancelCountdown(timer);
        Write(timer, "currentCountdownMinutes", 1);
        Call(timer, "Countdown", Type.EmptyTypes); // Native Stop, timer UI and onDone callbacks.
    }
    void ArmCountdown(CraftSession session, int minutes)
    {
        if (!OwnsTimer(session.timer, session.generation)) { session.suspended = false; return; }
        minutes = Math.Max(1, minutes);
        CancelCountdown(session.timer);
        Write(session.timer, "currentCountdownMinutes", minutes);
        Call(session.timer, "SetSlider", new Type[] {typeof(int)}, minutes);
        float delay = Convert.ToSingle(Read(session.timer, "minuteTime")) * Convert.ToSingle(Read(session.timer, "factor"));
        if (float.IsNaN(delay) || float.IsInfinity(delay) || delay <= 0) throw new InvalidOperationException("Invalid native countdown interval");
        Call(session.timer, "Invoke", new Type[] {typeof(string), typeof(float)}, "Countdown", delay);
        session.suspended = false;
    }
    void ConfigureFastCraft(CraftSession session)
    {
        session.fastConfigured = true;
        if (!On(13) || !ActiveCraft(session) || !OwnsTimer(session.timer, session.generation)) return;
        int quantity = Convert.ToInt32(Read(session.item, "quantity"));
        session.suspended = true; CancelCountdown(session.timer);
        Write(session.manager, "singleTiemMinutes", 1); Write(session.manager, "allMinutesForCraftAnim", quantity);
        Write(session.item, "minutes", quantity); Write(session.item, "startMinutes", quantity); Write(session.item, "nextMinutesDone", quantity - 1);
        object order = ReadStatic("CraftingManager", "currentOrder");
        Write(order, "minutes", quantity); Write(order, "quantity", quantity); WriteStatic("CraftingManager", "currentOrder", order);
        Call(session.timer, "SetMaxMinutes", new Type[] {typeof(int)}, quantity);
        ArmCountdown(session, quantity); Hit(13, "workbench timing (minimum override)");
    }
    static void CraftRoutinePost(object __instance, ref IEnumerator __result)
    {
        if (self == null || __result == null) return;
        try
        {
            CraftSession session = new CraftSession {manager = __instance, item = self.CurrentCraftItem(), timer = self.trackedTimer, generation = self.timerGeneration};
            self.craftSessions.Add(session);
            __result = self.CraftRoutine(session, __result);
        }
        catch (Exception e) { self.Fail(30, e); }
    }
    bool PrepareInstantCraft(CraftSession session)
    {
        if (!On(30) || Time.timeScale <= 0 || !ActiveCraft(session) || !OwnsTimer(session.timer, session.generation)) return false;
        int threshold = Convert.ToInt32(Read(session.item, "nextMinutesDone"));
        int quantity = Convert.ToInt32(Read(session.item, "quantity"));
        if (threshold < 0 || (threshold == 0 && quantity > 1)) throw new InvalidOperationException("Inconsistent native craft progress; finish/resume the order normally first.");
        session.suspended = true; CancelCountdown(session.timer);
        Write(session.timer, "currentCountdownMinutes", threshold);
        return true;
    }
    IEnumerator CraftRoutine(CraftSession session, IEnumerator original)
    {
        try
        {
            while (true)
            {
                if (On(13) && !session.fastConfigured)
                    try { ConfigureFastCraft(session); }
                    catch (Exception e) { Fail(13, e); if (session.suspended) try { ResumeCraftClock(session); } catch (Exception resume) { Fail(13, resume); } }
                int burst = 0;
                while (true)
                {
                    bool instant = false;
                    try { instant = PrepareInstantCraft(session); }
                    catch (Exception e)
                    {
                        Fail(30, e); cheatEnabled[30] = false;
                        if (session.suspended) try { ResumeCraftClock(session); } catch (Exception resume) { Fail(30, resume); }
                    }
                    if (!instant && session.suspended && !On(30)) ResumeCraftClock(session);
                    bool moved = original.MoveNext();
                    if (instant) Hit(30, "native workbench order completion");
                    if (!moved) yield break;
                    burst++;
                    if (!instant || !ActiveCraft(session) || session.disposed || burst >= 25) break;
                }
                yield return original.Current;
            }
        }
        finally
        {
            session.disposed = true;
            IDisposable disposable = original as IDisposable;
            if (disposable != null) disposable.Dispose();
        }
    }
    void ResumeCraftClock(CraftSession session)
    {
        int remaining = checked(Convert.ToInt32(Read(session.item, "nextMinutesDone")) + Convert.ToInt32(Read(session.manager, "singleTiemMinutes")));
        ArmCountdown(session, remaining);
    }
    void UpdateCraftSessions()
    {
        for (int i = craftSessions.Count - 1; i >= 0; i--)
        {
            CraftSession session = craftSessions[i];
            try
            {
                bool active = ActiveCraft(session), owns = OwnsTimer(session.timer, session.generation);
                if (session.suspended && owns)
                {
                    if (session.disposed && active) { Call(session.manager, "Hold", Type.EmptyTypes); active = false; }
                    if (!active)
                    {
                        session.suspended = false;
                        if (Convert.ToBoolean(Read(session.timer, "inProgress")))
                        {
                            if (Convert.ToInt32(Read(session.item, "quantity")) <= 0) FinishNativeCountdown(session.timer);
                            else Call(session.timer, "Stop", Type.EmptyTypes);
                        }
                    }
                    else if (!On(30)) ResumeCraftClock(session);
                }
                if (session.disposed || !Live(session.manager) || !owns) craftSessions.RemoveAt(i);
            }
            catch (Exception e) { Fail(30, e); }
        }
    }
    bool ForcedDeath(object health)
    { return Convert.ToBoolean(Read(health, "agentTriggeredDeath")) || Convert.ToBoolean(Read(Instance("MainPlayer"), "ForceDie")); }
    static bool NoFaintPre(object __instance)
    {
        if (!On(27)) return true;
        try { if (self.ForcedDeath(__instance)) return true; Hit(27, "normal faint/death"); return false; }
        catch (Exception e) { self.Fail(27, e); return true; }
    }
    static bool SoftDeathPre(object __instance)
    {
        if (!On(27) && !On(28)) return true;
        try
        {
            if (self.ForcedDeath(__instance)) return true;
            self.ClearNightEffects(self.Instance("SleepManager"));
            Hit(On(27) ? 27 : 28, On(27) ? "night collapse" : "night controller"); return false;
        }
        catch (Exception e) { self.Fail(On(27) ? 27 : 28, e); return true; }
    }
    void ClearNightEffects(object owner)
    {
        if (Convert.ToBoolean(Call(owner, "IsSleeping", Type.EmptyTypes))) return;
        Write(owner, "sleepTime", false); Write(owner, "timeLoseSightValue", 0f);
        Call(owner, "TiredBlure", new Type[] {typeof(bool)}, false);
        object clock = Read(owner, "clock"); if (Live(clock)) Call(clock, "SetActive", new Type[] {typeof(bool)}, false);
        object realTime = ReadStatic("TimeControler", "realTime");
        int hour = Convert.ToInt32(Read(realTime, "hours"));
        Type state = TypeOf("SleepManager+State");
        Call(owner, "ChangeState", new Type[] {state}, Enum.Parse(state, hour > 4 && hour <= 18 ? "sleepNotPossible" : "sleepPossible"));
        object buffs = Instance("BuffsManager"); Type buff = TypeOf("BuffType");
        foreach (string name in new string[] {"NightTime", "Sleepy"}) Call(buffs, "DeactivateBuff", new Type[] {buff}, Enum.Parse(buff, name));
    }
    void MaintainNightBypass()
    {
        object owner = Instance("SleepManager");
        if (!System.Object.ReferenceEquals(owner, nightOwner) || !nightSuppressed)
        { ClearNightEffects(owner); nightOwner = owner; nightSuppressed = true; }
    }
    static bool NightStartPre(object __instance)
    {
        if (!On(28)) return true;
        try { self.ClearNightEffects(__instance); self.nightOwner = __instance; self.nightSuppressed = true; Hit(28, "night controller"); }
        catch (Exception e) { self.Fail(28, e); }
        return false;
    }
    static bool NightRoutinePre(object __instance, ref bool __result)
    {
        if (!On(28)) return true;
        try
        {
            object owner = Read(__instance, "<>4__this"); self.ClearNightEffects(owner);
            self.nightOwner = owner; self.nightSuppressed = true; Hit(28, "already-running night coroutine");
        }
        catch (Exception e) { self.Fail(28, e); }
        __result = false; return false;
    }
    void RestoreNightController()
    {
        if (!nightSuppressed) return;
        object owner = Instance("SleepManager");
        if (!Convert.ToBoolean(Call(owner, "IsSleeping", Type.EmptyTypes))) Call(owner, "SleepTime", Type.EmptyTypes);
        nightSuppressed = false; nightOwner = null;
    }
    void DiscoverSaveDirectory()
    {
        RequireKnownGame();
        string path = Call(Instance("SaveingManager"), "GetSavePath", Type.EmptyTypes) as string;
        if (String.IsNullOrEmpty(path)) throw new InvalidOperationException("Game returned an empty save directory");
        saveDirectory.Value = Path.GetFullPath(path); SettingsChanged();
        backupStatus = L("Folder zapisów odczytany z gry.", "Save folder read from the game.");
    }
    void UpdateAdvanced()
    {
        UpdateCraftSessions();
        if (!On(28) && nightSuppressed) try { RestoreNightController(); } catch (Exception e) { Fail(28, e); }
        if (knownGame && String.IsNullOrEmpty(saveDirectory.Value) && Time.realtimeSinceStartup >= nextSaveDiscovery)
        { nextSaveDiscovery = Time.realtimeSinceStartup + 2; try { DiscoverSaveDirectory(); } catch { } }
        for (int i = builderJobs.Count - 1; i >= 0; i--)
        {
            BuilderJob job = builderJobs[i];
            try
            {
                if (!Live(job.builder) || !Convert.ToBoolean(Read(job.builder, "building")) || !OwnsTimer(job.timer, job.generation))
                { builderJobs.RemoveAt(i); continue; }
                if (On(29) && Time.timeScale > 0) { builderJobs.RemoveAt(i); CompleteBuilder(job); }
            }
            catch (Exception e) { Fail(29, e); builderJobs.Remove(job); }
        }
        if (roomJob != null)
        {
            RoomJob job = roomJob;
            try
            {
                if (!OwnsTimer(job.timer, job.generation)) roomJob = null;
                else if (!System.Object.ReferenceEquals(Read(Instance("MainPlayer"), "hBuildingRoom"), job.room))
                {
                    roomJob = null;
                    if (Convert.ToBoolean(Read(job.timer, "inProgress"))) FinishNativeCountdown(job.timer);
                }
            }
            catch (Exception e) { Fail(29, e); roomJob = null; }
        }
    }
}
