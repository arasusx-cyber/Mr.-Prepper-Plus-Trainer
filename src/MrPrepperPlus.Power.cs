using System;
using System.Collections;
using System.Collections.Generic;

public partial class MrPrepperPlus
{
    [ThreadStatic] static List<object> fuelUseScopes;
    readonly HashSet<object> supplyingPower = new HashSet<object>();
    readonly List<object> powerManagersTouched = new List<object>();
    int nonfinitePowerLoads;
    void InstallPowerPatches()
    {
        PartCheck(18, "scoped native generator consumption", delegate
        {
            RequireKnownGame(); RequireFields("PowerSource", "item", "needsFuel"); RequireFields("ItemInstance", "points");
            Method("PowerSource", "UpdateFuelUse", Type.EmptyTypes, "FuelUsePre", null, "FuelUseFinal");
            Method("PowerSource", "Skip", new Type[] {typeof(int)}, "FuelUsePre", null, "FuelUseFinal");
            Method("PowerSource", "SetFuel", new Type[] {typeof(float)}, "PreserveGeneratorFuelPre", null, null);
        });
        PartCheck(31, "native receiver supply without generator objects", delegate
        {
            if (!available[18]) throw new InvalidOperationException("Generator consumption hooks unavailable");
            RequireKnownGame(); RequireFields("PowerManager", "powerReceivers", "powerOn", "power");
            RequireFields("PowerThing", "hasPower", "powerToggleOn");
            RequireMethod("PowerThing", "TurnOn", new Type[] {typeof(bool), typeof(bool)}, typeof(void));
            Method("PowerManager", "UpdatePower", Type.EmptyTypes, "GeneratorlessPowerPre", null, null);
            Method("PowerManager", "TurnOnEverything", new Type[] {typeof(bool)}, "GeneratorlessPowerPre", null, null);
        });
        try
        {
            RequireKnownGame();
            Method("PowerSource", "SetLoad", new Type[] {typeof(float)}, "FinitePowerLoadPre", null, null);
        }
        catch (Exception e) { Logger.LogWarning("Power load guard: " + Error(e)); }
    }
    void Method(string type, string name, Type[] args, string pre, string post, string final)
    { PatchMethod(RequireMethod(type, name, args, typeof(void)), pre, post, final); }
    static void FuelUsePre(object __instance, ref object __state)
    {
        __state = null;
        if (self == null || !self.knownGame || !((self.available[18] && On(18)) || (self.available[31] && On(31)))) return;
        if (fuelUseScopes == null) fuelUseScopes = new List<object>();
        fuelUseScopes.Add(__instance); __state = __instance;
    }
    static Exception FuelUseFinal(Exception __exception, object __state)
    {
        if (__state != null && fuelUseScopes != null)
            for (int i = fuelUseScopes.Count - 1; i >= 0; i--)
                if (System.Object.ReferenceEquals(fuelUseScopes[i], __state)) { fuelUseScopes.RemoveAt(i); break; }
        return __exception;
    }
    static void PreserveGeneratorFuelPre(object __instance, ref float __0)
    {
        if (self == null || !self.knownGame || !(On(18) || On(31)) || fuelUseScopes == null || !fuelUseScopes.Contains(__instance)) return;
        try
        {
            object item = Read(__instance, "item"); if (!Live(item)) return;
            float previous = Convert.ToSingle(Read(item, "points"));
            if (float.IsNaN(previous) || float.IsInfinity(previous) || previous <= 0) return;
            if (__0 < previous || float.IsNaN(__0) || float.IsInfinity(__0))
            { __0 = previous; self.Applied(On(18) ? 18 : 31); }
        }
        catch (Exception e) { self.Fail(18, e); }
    }
    static void FinitePowerLoadPre(ref float __0)
    {
        if (float.IsNaN(__0) || float.IsInfinity(__0))
        { __0 = 0; if (self != null) self.nonfinitePowerLoads++; }
    }
    static bool GeneratorlessPowerPre(object __instance)
    {
        if (self == null || !self.knownGame || !self.available[31] || !On(31)) return true;
        try { return !self.SupplyWithoutGenerators(__instance); }
        catch (Exception e) { self.Fail(31, e); return false; }
    }
    bool SupplyWithoutGenerators(object manager)
    {
        RequireKnownGame();
        if (!Live(manager)) return false;
        if (supplyingPower.Contains(manager)) return true;
        IEnumerable list = Read(manager, "powerReceivers") as IEnumerable;
        if (list == null) return false; // The manager has not completed its native Start yet.
        List<object> snapshot = new List<object>(); foreach (object receiver in list) if (Live(receiver)) snapshot.Add(receiver);
        supplyingPower.Add(manager);
        if (!powerManagersTouched.Contains(manager)) powerManagersTouched.Add(manager);
        try
        {
            ChangeField(31, manager, "powerOn", true);
            ChangeField(31, manager, "power", 0);
            foreach (object receiver in snapshot)
            {
                // Native TurnOn keeps the user's individual power toggle and sends the normal device callbacks.
                if (Live(receiver) && !Convert.ToBoolean(Read(receiver, "hasPower")))
                    Call(receiver, "TurnOn", new Type[] {typeof(bool), typeof(bool)}, true, false);
            }
            Applied(31); return true;
        }
        finally { supplyingPower.Remove(manager); }
    }
    void RestorePowerGrid()
    {
        for (int i = powerManagersTouched.Count - 1; i >= 0; i--)
        {
            object manager = powerManagersTouched[i];
            if (Live(manager)) Call(manager, "UpdatePower", Type.EmptyTypes);
            powerManagersTouched.RemoveAt(i);
        }
    }
}
