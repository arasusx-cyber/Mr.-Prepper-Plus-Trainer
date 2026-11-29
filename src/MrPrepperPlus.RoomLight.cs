using System;
using System.Collections;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

public partial class MrPrepperPlus
{
    class RoomLightMaterial { public Material material; public Color original, applied; }
    readonly List<RoomLightMaterial> roomLightMaterials = new List<RoomLightMaterial>();
    ConfigEntry<float> roomLightBrightness;
    object illuminatedRoom;
    bool roomLightDirty = true, applyingRoomLight;
    float appliedRoomBrightness = -1;
    void InitRoomLightSettings()
    {
        roomLightBrightness = Config.Bind("Lighting", "RoomBrightness", .4f);
        roomLightBrightness.Value = FiniteClamp(roomLightBrightness.Value, .1f, 1f, .4f);
    }
    void InstallRoomLightPatches()
    {
        PartCheck(32, "current room ambient light", delegate
        {
            RequireKnownGame(); RequireFields("MainPlayer", "hRooms");
            RequireFields("RoomManager", "bFakeTurnedOnLamps", "dItems", "iHeight");
            RequireFields("Item", "hMeshRenderers", "bDontModifyShader");
            RequireMethod("RoomManager", "RefreshLight", Type.EmptyTypes, typeof(void));
            PatchMethod(RequireMethod("RoomManager", "SetRoomAmbientLight", new Type[] {typeof(Color)}, typeof(void)), "RoomAmbientLightPre", null, null);
            PatchMethod(RequireMethod("RoomManager", "RefreshLight", Type.EmptyTypes, typeof(void)), null, "RoomLightChangedPost", null);
            foreach (string name in new string[] {"AddRoom", "RemoveRoom"})
                PatchMethod(RequireMethod("MainPlayer", name, new Type[] {TypeOf("RoomManager")}, typeof(void)), null, "PlayerRoomChangedPost", null);
        });
    }
    object CurrentPlayerRoom()
    {
        IList rooms = Read(Instance("MainPlayer"), "hRooms") as IList;
        if (rooms != null) for (int i = rooms.Count - 1; i >= 0; i--) if (Live(rooms[i])) return rooms[i];
        return null;
    }
    Color RoomLightColor()
    {
        float brightness = FiniteClamp(roomLightBrightness.Value, .1f, 1f, .4f);
        return new Color(brightness, brightness, brightness, 1);
    }
    void CaptureRoomRenderer(Renderer renderer)
    {
        if (!Live(renderer)) return;
        foreach (Material material in renderer.materials)
        {
            if (!Live(material) || !material.HasProperty("_RoomLight")) continue;
            Color current = material.GetColor("_RoomLight");
            RoomLightMaterial record = roomLightMaterials.Find(delegate(RoomLightMaterial r) { return System.Object.ReferenceEquals(r.material, material); });
            if (record == null) roomLightMaterials.Add(new RoomLightMaterial {material = material, original = current, applied = current});
            else if (current != record.applied) record.original = current;
        }
    }
    void CaptureRoomMaterials()
    {
        Transform transform = Read(illuminatedRoom, "transform") as Transform;
        if (transform == null) throw new InvalidOperationException("Room transform unavailable");
        foreach (MeshRenderer renderer in transform.GetComponentsInChildren<MeshRenderer>(true)) CaptureRoomRenderer(renderer);
        IDictionary items = Read(illuminatedRoom, "dItems") as IDictionary;
        if (items == null) return;
        float floor = transform.position.y + .1875f - (Convert.ToInt32(Read(illuminatedRoom, "iHeight")) - 1) * 2.75f;
        foreach (object key in items.Keys)
        {
            GameObject obj = key as GameObject; if (!Live(obj)) continue;
            object item = obj.GetComponent(TypeOf("Item")); if (!Live(item) || Convert.ToBoolean(Read(item, "bDontModifyShader"))) continue;
            IEnumerable renderers = Read(item, "hMeshRenderers") as IEnumerable; if (renderers == null) continue;
            foreach (object entry in renderers)
            {
                Renderer renderer = entry as Renderer;
                if (Live(renderer) && renderer.transform.position.y < 0 && renderer.bounds.center.y > floor) CaptureRoomRenderer(renderer);
            }
        }
    }
    void UpdateRoomLighting()
    {
        RequireKnownGame(); object room = CurrentPlayerRoom();
        if (!System.Object.ReferenceEquals(room, illuminatedRoom))
        {
            RestoreRoomLighting();
            if (roomLightMaterials.Count > 0) throw new InvalidOperationException("Previous room light restoration pending");
            illuminatedRoom = room; roomLightDirty = true;
        }
        if (!Live(illuminatedRoom)) return;
        Color color = RoomLightColor();
        if (!roomLightDirty && Math.Abs(appliedRoomBrightness - color.r) < .001f) return;
        CaptureRoomMaterials();
        ChangeField(32, illuminatedRoom, "bFakeTurnedOnLamps", true);
        applyingRoomLight = true;
        try
        {
            Call(illuminatedRoom, "SetRoomAmbientLight", new Type[] {typeof(Color)}, color);
            Call(illuminatedRoom, "RefreshLight", Type.EmptyTypes);
            appliedRoomBrightness = color.r; roomLightDirty = false; Applied(32);
        }
        finally
        {
            foreach (RoomLightMaterial record in roomLightMaterials) record.applied = color;
            applyingRoomLight = false;
        }
    }
    void RestoreRoomLighting()
    {
        object old = illuminatedRoom; illuminatedRoom = null; roomLightDirty = true; appliedRoomBrightness = -1;
        RestoreFields(32);
        for (int i = roomLightMaterials.Count - 1; i >= 0; i--)
        {
            RoomLightMaterial record = roomLightMaterials[i];
            try
            {
                if (Live(record.material) && record.material.GetColor("_RoomLight") == record.applied)
                    record.material.SetColor("_RoomLight", record.original);
                roomLightMaterials.RemoveAt(i);
            }
            catch (Exception e) { Fail(32, e); }
        }
        if (Live(old)) Call(old, "RefreshLight", Type.EmptyTypes);
    }
    static void RoomAmbientLightPre(object __instance, ref Color __0)
    {
        if (self == null || !On(32) || self.applyingRoomLight || !System.Object.ReferenceEquals(__instance, self.illuminatedRoom)) return;
        try
        {
            self.CaptureRoomMaterials();
            foreach (RoomLightMaterial record in self.roomLightMaterials) record.original = __0;
            __0 = self.RoomLightColor();
            foreach (RoomLightMaterial record in self.roomLightMaterials) record.applied = __0;
        }
        catch (Exception e) { self.Fail(32, e); }
    }
    static void RoomLightChangedPost(object __instance)
    { if (self != null && On(32) && !self.applyingRoomLight && System.Object.ReferenceEquals(__instance, self.illuminatedRoom)) self.roomLightDirty = true; }
    static void PlayerRoomChangedPost()
    { if (self != null && On(32)) try { self.UpdateRoomLighting(); } catch (Exception e) { self.Fail(32, e); } }
}
