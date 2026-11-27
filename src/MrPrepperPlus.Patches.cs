using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

public partial class MrPrepperPlus
{
    [ThreadStatic] static int craftDepth;
    class BuildState { public object target, old, applied; public FieldInfo field; }
    class StackState { public object item, info; public int original, applied; }

    void PartCheck(int id, string name, Action install)
    {
        Part part = new Part {feature = id, name = name};
        parts.Add(part);
        try { install(); part.ready = true; available[id] = true; }
        catch (Exception e) { part.error = Error(e); Logger.LogWarning(ids[id] + "/" + name + ": " + part.error); }
    }
    MethodInfo RequireMethod(string type, string method, Type[] args, Type result)
    {
        MethodInfo m = TypeOf(type).GetMethod(method, F, null, args, null);
        if (m == null || (result != null && m.ReturnType != result)) throw new MissingMethodException(type, method);
        return m;
    }
    void PatchMethod(MethodInfo method, string prefix, string postfix, string finalizer)
    {
        HarmonyMethod pre = prefix == null ? null : new HarmonyMethod(typeof(MrPrepperPlus).GetMethod(prefix, F));
        HarmonyMethod post = postfix == null ? null : new HarmonyMethod(typeof(MrPrepperPlus).GetMethod(postfix, F));
        HarmonyMethod final = finalizer == null ? null : new HarmonyMethod(typeof(MrPrepperPlus).GetMethod(finalizer, F));
        var processor = harmony.CreateProcessor(method);
        if (pre != null) processor.AddPrefix(pre);
        if (post != null) processor.AddPostfix(post);
        if (final != null) processor.AddFinalizer(final);
        processor.Patch();
    }
    void PatchPart(int id, string name, string type, string method, Type[] args, Type result, string prefix, string postfix, string finalizer)
    { PartCheck(id, name, delegate { PatchMethod(RequireMethod(type, method, args, result), prefix, postfix, finalizer); }); }
    void RuntimePart(int id, string type, params string[] fields)
    {
        PartCheck(id, type, delegate
        {
            Type t = TypeOf(type);
            foreach (string field in fields)
                if (FindField(t, field) == null && t.GetProperty(field, F) == null) throw new MissingMemberException(type, field);
        });
    }
    static void Hit(int id, string name)
    {
        if (self == null) return;
        self.Applied(id);
        foreach (Part p in self.parts) if (p.feature == id && p.name == name) { p.hits++; break; }
    }
    void InstallPatches()
    {
        available[0] = available[26] = true;
        foreach (int id in new int[] {1, 2, 3, 4, 7})
        { int feature = id; PartCheck(feature, "TimeControler", delegate { RequireMethod("TimeControler", "SetTimeScale", new Type[] {typeof(float)}, null); }); }
        PartCheck(5, "PrepperStatus", delegate { RequireMethod("PrepperStatus", "SetBlockPointsLoss", new Type[] {typeof(bool)}, null); });
        PartCheck(6, "Item database / native giver", delegate
        {
            RequireMethod("ItemsInfo", "GetItemInfo", new Type[] {typeof(string)}, null);
            RequireMethod("ItemsManager", "AddItemWithDelay", new Type[] {typeof(string), typeof(int)}, null);
            RequireMethod("ItemsManager", "GetItemsFromEquipment", Type.EmptyTypes, null);
            TypeOf("InterfaceItem");
        });
        foreach (int id in new int[] {8, 9, 10, 11}) RuntimePart(id, "PrepperStatus", "statusesDictionary");
        RuntimePart(15, "MainPlayer", "fWalkingSpeed", "fRunningSpeed");
        RuntimePart(16, "ItemsManager", "inventoryItems");
        RuntimePart(18, "PowerManager", "powerSources");
        RuntimePart(19, "Cars.AutonomusCarController", "goodMode");
        RuntimePart(20, "Cars.AutonomusCarController", "boostUsage");

        PartCheck(12, "rocket", delegate
        {
            Type grid = TypeOf("RocketBuilderGrid");
            if (FindField(grid, "timeNeeded") == null) throw new MissingFieldException(grid.FullName, "timeNeeded");
            PatchMethod(RequireMethod("BuilderManager", "BuildNextPhase", new Type[] {grid}, null), "BuildPre", null, "BuildFinal");
        });
        PartCheck(12, "commands", delegate
        {
            RequireKnownGame();
            Type command = TypeOf("BuilderCommand");
            if (FindField(command, "timeNeeded") == null) throw new MissingFieldException(command.FullName, "timeNeeded");
            PatchMethod(RequireMethod("GeneralizedBuilderManager", "Open", new Type[] {command}, null), "GeneralBuildPre", null, null);
        });
        PatchPart(12, "rooms", "RoomManager", "GetBuildingTime", Type.EmptyTypes, typeof(int), null, "RoomBuildPost", null);
        PatchPart(13, "craft duration", "ItemInfo", "GetCraftMinutes", new Type[] {typeof(int)}, typeof(int), null, "CraftPost", null);
        PartCheck(14, "synchronous crafting scope", delegate
        {
            MethodInfo craft = RequireMethod("ItemControl", "Craft", new Type[] {typeof(int)}, null);
            MethodInfo remove = RequireMethod("ItemsManager", "RemoveItem", new Type[] {typeof(string), typeof(int), typeof(int).MakeByRefType()}, typeof(bool));
            MethodInfo count = RequireMethod("ItemsManager", "GetItemCount", new Type[] {typeof(string), typeof(bool)}, typeof(int));
            PatchMethod(craft, "CraftScopePre", null, "CraftScopeFinal");
            PatchMethod(remove, "FreeRemovePre", null, null);
            PatchMethod(count, null, "FreeCraftCountPost", null);
        });
        PartCheck(25, "stack merge", delegate
        {
            Type item = TypeOf("InterfaceItem");
            MethodInfo merge = RequireMethod("InterfaceItem", "StackItems", new Type[] {item.MakeByRefType(), item.MakeByRefType(), typeof(int)}, null);
            PatchMethod(merge, "StackPre", null, "StackFinal");
        });
        PartCheck(23, "inspection report", delegate
        {
            Type report = null;
            Type[] types;
            if (game == null) throw new InvalidOperationException("No game assembly");
            try { types = game.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types; }
            foreach (Type type in types)
            {
                if (type == null || type.Name != "Report") continue;
                MethodInfo method = type.GetMethod("Calculate", F, null, new Type[] {typeof(int)}, null);
                if (method == null || method.IsStatic || method.ReturnType != typeof(int)) continue;
                if (FindField(type, "grade") == null || FindField(type, "suspiciousness") == null) continue;
                if (report != null) throw new AmbiguousMatchException("Report");
                report = type;
            }
            if (report == null) throw new MissingMemberException("Report.Calculate(int)");
            PatchMethod(RequireMethod(report.FullName, "Calculate", new Type[] {typeof(int)}, typeof(int)), "ReportPre", "ReportPost", null);
        });
        PatchPart(24, "suspicion setter", "AgentInvestigating", "set_Suspiciousness", new Type[] {typeof(int)}, null, "SuspicionPre", null, null);
        PatchPart(17, "expiry update", "InterfaceItem", "UpdateExpire", Type.EmptyTypes, null, "SpoilPre", null, null);
        PatchPart(21, "travel fuel", "Cars.FuelSystem", "BurnTraveledFuel", Type.EmptyTypes, null, "FuelPre", null, null);
        PatchPart(21, "fuel data", "Cars.FuelSystem", "BurnFuelOnlyData", Type.EmptyTypes, null, "FuelPre", null, null);
        PartCheck(22, "damage methods", delegate
        {
            int count = 0;
            foreach (MethodInfo method in TypeOf("Cars.CarDamageSystem").GetMethods(F)) if (method.Name == "SetDamage")
            { PatchMethod(method, "VisualPre", null, null); count++; }
            if (count == 0) throw new MissingMethodException("Cars.CarDamageSystem", "SetDamage");
        });
        PatchPart(22, "shatter", "Cars.CarShatterablePart", "Shatter", Type.EmptyTypes, null, "VisualPre", null, null);
        PatchPart(22, "detach by index", "Cars.CarDetachablePart", "Detach", new Type[] {typeof(int), typeof(bool)}, null, "VisualPre", null, null);
        PatchPart(22, "detach by vector", "Cars.CarDetachablePart", "Detach", new Type[] {typeof(Vector3)}, null, "VisualPre", null, null);
    }
    static void GeneralBuildPre(object __0)
    {
        if (!On(12) || !Live(__0)) return;
        try { self.RequireKnownGame(); Hit(12, "commands"); }
        catch (Exception e) { self.Fail(12, e); }
    }
    static void BuildPre(object __0, ref BuildState __state)
    {
        __state = null;
        if (!On(12) || !Live(__0)) return;
        try
        {
            FieldInfo field = Field(__0, "timeNeeded");
            object original = field.GetValue(__0);
            if (Convert.ToDouble(original) <= 1) { Hit(12, "rocket"); return; }
            object value = TypedValue(1, field.FieldType);
            __state = new BuildState {target = __0, field = field, old = original, applied = value};
            field.SetValue(__0, value);
            Hit(12, "rocket");
        }
        catch (Exception e) { self.Fail(12, e); }
    }
    static Exception BuildFinal(Exception __exception, BuildState __state)
    {
        if (__state != null && Live(__state.target)) try
        {
            if (System.Object.Equals(__state.field.GetValue(__state.target), __state.applied)) __state.field.SetValue(__state.target, __state.old);
        }
        catch (Exception e) { if (self != null) self.Fail(12, e); }
        return __exception;
    }
    static void RoomBuildPost(ref int __result)
    { if (On(12) || On(29)) { if (__result > 1) __result = 1; Hit(On(29) ? 29 : 12, "rooms"); } }
    static void CraftPost(int __0, ref int __result)
    { if (On(13)) { if (__result > 1) __result = Math.Min(__result, Math.Max(1, __0)); Hit(13, "craft duration"); } }
    static void CraftScopePre(ref bool __state)
    { __state = On(14); if (__state) { craftDepth++; Hit(14, "synchronous crafting scope"); } }
    static Exception CraftScopeFinal(Exception __exception, bool __state)
    { if (__state) craftDepth = Math.Max(0, craftDepth - 1); return __exception; }
    static bool FreeRemovePre(int __1, ref int __2, ref bool __result)
    {
        if (craftDepth <= 0 || !On(14)) return true;
        __2 = __1; __result = true; Hit(14, "synchronous crafting scope"); return false;
    }
    static void FreeCraftCountPost(ref int __result)
    {
        // Route missing-inventory components through scoped RemoveItem; otherwise Craft consumes the workbench Box.
        if (craftDepth > 0 && On(14) && __result < 1) __result = 1;
    }
    static void StackPre(object[] __args, ref StackState __state)
    {
        __state = null;
        if (!On(25) || !self.experimentalStacks.Value || self.giveRequest != null || Time.realtimeSinceStartup < self.suppressStacksUntil) return;
        try
        {
            object item = __args[0];
            if (!Live(item)) return;
            object info = Read(item, "Info");
            if (!Convert.ToBoolean(Read(info, "stackable"))) return;
            int normal = Convert.ToInt32(Read(info, "maxStack"));
            if (normal < 0) throw new InvalidOperationException("Invalid native stack limit");
            int limit = Math.Max(normal == 0 ? 999 : normal, Math.Max(100, Math.Min(999, self.stackLimit.Value)));
            __state = new StackState {item = item, info = info, original = normal, applied = limit};
            Write(info, "maxStack", limit); Write(item, "Info", info);
            Hit(25, "stack merge");
        }
        catch (Exception e) { self.Fail(25, e); }
    }
    static Exception StackFinal(Exception __exception, StackState __state)
    {
        if (__state != null && Live(__state.info)) try
        {
            bool valueType = __state.info.GetType().IsValueType;
            object current = Live(__state.item) ? Read(__state.item, "Info") : null;
            object restore = valueType && Live(current) ? current : __state.info;
            if (Convert.ToInt32(Read(restore, "maxStack")) == __state.applied)
            {
                Write(restore, "maxStack", __state.original);
                if (Live(__state.item) && (valueType || System.Object.ReferenceEquals(current, __state.info))) Write(__state.item, "Info", restore);
            }
        }
        catch (Exception e) { if (self != null) self.Fail(25, e); }
        return __exception;
    }
    static void ReportPre(ref int __0) { if (On(23)) __0 = 0; }
    static void ReportPost(object __instance, ref int __result)
    {
        if (!On(23)) return;
        try
        {
            foreach (string name in new string[] {"defaultValue", "importantItemsValue", "prohibitedItemsValue", "clampedValue", "value", "suspiciousness"}) Write(__instance, name, 0);
            foreach (string name in new string[] {"missingItemsList", "redundantItemsList", "missingItems", "redundantItems"})
            { IList list = Read(__instance, name) as IList; if (list != null) list.Clear(); }
            object settings = Read(__instance, "settings");
            Write(__instance, "grade", 5f); Write(__instance, "notOpen", false);
            Write(__instance, "electricityConsumption", Mathf.Min(Convert.ToSingle(Read(__instance, "electricityConsumption")), Convert.ToSingle(Read(settings, "maxElectricityConsumption"))));
            Write(__instance, "waterConsumptionAvg", Mathf.Min(Convert.ToSingle(Read(__instance, "waterConsumptionAvg")), Convert.ToSingle(Read(settings, "maxWaterConsumption"))));
            __result = 0; Hit(23, "inspection report");
        }
        catch (Exception e) { self.Fail(23, e); }
    }
    static void SuspicionPre(ref int __0) { if (On(24)) { __0 = 0; Hit(24, "suspicion setter"); } }
    static bool SpoilPre() { if (!On(17)) return true; Hit(17, "expiry update"); return false; }
    static bool FuelPre(MethodBase __originalMethod)
    { if (!On(21)) return true; Hit(21, __originalMethod.Name == "BurnFuelOnlyData" ? "fuel data" : "travel fuel"); return false; }
    static bool VisualPre(MethodBase __originalMethod)
    {
        if (!On(22)) return true;
        string part = "damage methods";
        if (__originalMethod.Name == "Shatter") part = "shatter";
        else if (__originalMethod.Name == "Detach") part = __originalMethod.GetParameters().Length == 1 ? "detach by vector" : "detach by index";
        Hit(22, part); return false;
    }
}
