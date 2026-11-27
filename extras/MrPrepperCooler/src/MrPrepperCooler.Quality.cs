using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Object = System.Object;

public partial class MrPrepperCooler
{
    class Change { public object owner, original, applied; public MemberInfo member; }
    readonly List<Change> frameChanges = new List<Change>(), qualityChanges = new List<Change>();
    object qualityOwner;
    int appliedProfile = -1;
    static bool Live(object value)
    { return value != null && (!(value is UnityEngine.Object) || (UnityEngine.Object)value != null); }
    static object ReadMember(object owner, MemberInfo member)
    { return member is FieldInfo ? ((FieldInfo)member).GetValue(owner is Type ? null : owner) : ((PropertyInfo)member).GetValue(owner is Type ? null : owner, null); }
    static void WriteMember(object owner, MemberInfo member, object value)
    {
        if (member is FieldInfo) ((FieldInfo)member).SetValue(owner is Type ? null : owner, value);
        else ((PropertyInfo)member).SetValue(owner is Type ? null : owner, value, null);
    }
    static MemberInfo Member(object owner, string name)
    {
        Type type = owner as Type ?? owner.GetType();
        return (MemberInfo)type.GetField(name, F) ?? type.GetProperty(name, F);
    }
    static object Get(object owner, string name)
    { if (!Live(owner)) return null; MemberInfo member = Member(owner, name); return member == null ? null : ReadMember(owner, member); }
    static void Track(List<Change> changes, object owner, string name, object value)
    {
        if (!Live(owner)) return;
        MemberInfo member = Member(owner, name); if (member == null) return;
        object current = ReadMember(owner, member);
        Change change = changes.Find(delegate(Change c) { return Object.ReferenceEquals(c.owner, owner) && c.member.Equals(member); });
        if (change == null)
        { if (Object.Equals(current, value)) return; change = new Change {owner = owner, member = member, original = current, applied = current}; changes.Add(change); }
        else if (!Object.Equals(current, change.applied)) change.original = current;
        if (!Object.Equals(current, value)) WriteMember(owner, member, value);
        change.applied = value;
    }
    void Restore(List<Change> changes)
    {
        for (int i = changes.Count - 1; i >= 0; i--)
        {
            Change change = changes[i];
            try
            {
                if (Live(change.owner) && Object.Equals(ReadMember(change.owner, change.member), change.applied))
                    WriteMember(change.owner, change.member, change.original);
                changes.RemoveAt(i);
            }
            catch (Exception e) { Logger.LogWarning("Cooler restore: " + e.Message); }
        }
    }
    void RestoreAll()
    { Restore(qualityChanges); Restore(frameChanges); qualityOwner = null; appliedProfile = -1; }
    void Off(object owner) { Track(qualityChanges, owner, "enabled", false); }
    void ApplyQuality()
    {
        int level = Clamp(profile.Value, 0, 2);
        object owner = qualityMain == null ? null : qualityMain.GetValue(null);
        if (level != appliedProfile || !Object.ReferenceEquals(owner, qualityOwner))
        { Restore(qualityChanges); qualityOwner = owner; appliedProfile = level; }
        if (level == 0) return;
        float shadow = level == 1 ? 40f : 20f;
        Track(qualityChanges, typeof(QualitySettings), "shadowDistance", Math.Min(QualitySettings.shadowDistance, shadow));
        Track(qualityChanges, typeof(QualitySettings), "pixelLightCount", Math.Min(QualitySettings.pixelLightCount, level == 1 ? 2 : 1));
        ShadowResolution resolution = level == 1 ? ShadowResolution.Medium : ShadowResolution.Low;
        Track(qualityChanges, typeof(QualitySettings), "shadowResolution", (ShadowResolution)Math.Min((int)QualitySettings.shadowResolution, (int)resolution));
        Track(qualityChanges, typeof(QualitySettings), "realtimeReflectionProbes", false);
        if (!Live(owner)) return;
        Off(Get(owner, "hScreenSpaceAmbientObscurance"));
        object post = Get(owner, "hPostProcessingProfile") ?? Get(Get(owner, "hPostProcessingBehaviour"), "profile");
        foreach (string name in new string[] {"ambientOcclusion", "screenSpaceReflection", "motionBlur"}) Off(Get(post, name));
        if (level < 2) return;
        Off(Get(owner, "hDepthOfField")); Off(Get(owner, "hAntialiasing"));
        foreach (string name in new string[] {"depthOfField", "antialiasing", "grain", "bloom"}) Off(Get(post, name));
    }
}
