using System;
using System.Collections.Generic;
using UnityEngine;

public partial class MrPrepperPlus
{
    class BackpackRow { public object item; public string id, name; public int quantity; }
    readonly List<BackpackRow> backpackRows = new List<BackpackRow>();
    object selectedBackpackItem;
    int itemsView;
    float nextBackpackRefresh;
    string deleteAmount = "1", backpackSearch = "", backpackStatus = "";
    Vector2 backpackScroll;
    bool HandleBackpackDeleteKey()
    {
        if (!open || tab != 0 || itemsView != 1 || capture >= 0 || !PointerInsideTrainerWindow() || !Input.GetKeyDown(KeyCode.Delete)) return false;
        string focus = GUI.GetNameOfFocusedControl();
        if (focus == "MrPrepperPlus.BackpackSearch" || focus == "MrPrepperPlus.BackpackAmount") return false;
        Safe(delegate { QueueDeleteBackpack(0, true); }); return true;
    }
    void RefreshBackpack(bool verbose)
    {
        List<BackpackRow> fresh = new List<BackpackRow>();
        foreach (object item in Inventory(Instance("ItemsManager")))
        {
            if (!Live(item) || !Convert.ToBoolean(Read(item, "playerItem"))) continue;
            int quantity = Convert.ToInt32(Read(item, "Quantity")); if (quantity <= 0) continue;
            object info = Read(item, "Info"); string id = Convert.ToString(Read(info, "Name"));
            string name = ItemName(id);
            if (name == id) { string native = Convert.ToString(Read(info, "DisplayName")); if (!String.IsNullOrEmpty(native)) name = native; }
            fresh.Add(new BackpackRow {item = item, id = id, name = name, quantity = quantity});
        }
        backpackRows.Clear(); backpackRows.AddRange(fresh);
        if (!backpackRows.Exists(delegate(BackpackRow row) { return System.Object.ReferenceEquals(row.item, selectedBackpackItem); })) selectedBackpackItem = null;
        backpackStatus = L("Stosy w plecaku: ", "Backpack stacks: ") + backpackRows.Count;
        nextBackpackRefresh = Time.realtimeSinceStartup + .5f;
        if (verbose) message = backpackStatus;
    }
    void TickBackpack()
    {
        if (!open || tab != 0 || itemsView != 1 || Time.realtimeSinceStartup < nextBackpackRefresh) return;
        nextBackpackRefresh = Time.realtimeSinceStartup + .5f;
        try { RefreshBackpack(false); } catch (Exception e) { backpackStatus = Error(e); }
    }
    void QueueDeleteBackpack(int amountToRemove, bool wholeStack)
    {
        RequireKnownGame();
        object item = selectedBackpackItem;
        if (!Live(item)) throw new InvalidOperationException(L("Zaznacz stos w plecaku.", "Select a backpack stack."));
        object manager = Instance("ItemsManager");
        int quantity = Convert.ToInt32(Read(item, "Quantity"));
        string id = Convert.ToString(Read(Read(item, "Info"), "Name"));
        int count = wholeStack ? quantity : amountToRemove;
        if (count < 1 || count > quantity) throw new ArgumentOutOfRangeException("count", L("Ilość przekracza wybrany stos.", "Quantity exceeds the selected stack."));
        QueueInventoryAction(delegate { DeleteBackpack(manager, item, id, quantity, count, wholeStack); });
    }
    void DeleteBackpack(object manager, object item, string id, int expectedQuantity, int count, bool wholeStack)
    {
        if (!Live(manager) || !System.Object.ReferenceEquals(manager, Instance("ItemsManager")))
            throw new InvalidOperationException(L("Zmienił się zapis/scena. Operację anulowano.", "The save/scene changed. Operation cancelled."));
        bool present = false;
        foreach (object entry in Inventory(manager)) if (System.Object.ReferenceEquals(entry, item)) { present = true; break; }
        if (!present || !Live(item) || !Convert.ToBoolean(Read(item, "playerItem")) || !String.Equals(Convert.ToString(Read(Read(item, "Info"), "Name")), id, StringComparison.Ordinal))
            throw new InvalidOperationException(L("Wybrany stos nie jest już w plecaku.", "The selected stack is no longer in the backpack."));
        int before = Convert.ToInt32(Read(item, "Quantity"));
        if (before < count || (wholeStack && before != expectedQuantity))
            throw new InvalidOperationException(L("Ilość w stosie się zmieniła. Odśwież i wybierz ponownie.", "The stack quantity changed. Refresh and select it again."));
        // Use the exact instance overload. The native bool reports a remaining stack, not removal success.
        try { Call(manager, "RemoveItem", new Type[] {TypeOf("InterfaceItem"), typeof(int)}, item, count); }
        finally
        {
            int after = Live(item) ? Math.Max(0, Convert.ToInt32(Read(item, "Quantity"))) : 0;
            if (after < before)
            {
                try { Call(manager, "SetInventoryDirty", Type.EmptyTypes); } catch (Exception e) { Logger.LogWarning("Delete inventory refresh: " + Error(e)); }
                try { Call(manager, "UpdateMyCash", Type.EmptyTypes); } catch (Exception e) { Logger.LogWarning("Delete cash refresh: " + Error(e)); }
            }
            try { RefreshBackpack(false); } catch (Exception e) { backpackStatus = Error(e); }
        }
        int remaining = Live(item) ? Math.Max(0, Convert.ToInt32(Read(item, "Quantity"))) : 0;
        int removed = Math.Max(0, before - remaining);
        message = L("Usunięto z wybranego stosu: ", "Removed from selected stack: ") + removed + " x " + ItemName(id) + ".";
    }
    void DrawBackpack(float height)
    {
        if (GUILayout.Button(L("Odśwież plecak", "Refresh backpack"))) Safe(delegate { RefreshBackpack(true); });
        GUILayout.Label(backpackStatus, wrapStyle);
        GUI.SetNextControlName("MrPrepperPlus.BackpackSearch");
        backpackSearch = GUILayout.TextField(backpackSearch);
        backpackScroll = GUILayout.BeginScrollView(backpackScroll, GUILayout.Height(Math.Max(55, height - 205)));
        foreach (BackpackRow row in backpackRows)
        {
            if (row.name.IndexOf(backpackSearch, StringComparison.OrdinalIgnoreCase) < 0 && row.id.IndexOf(backpackSearch, StringComparison.OrdinalIgnoreCase) < 0) continue;
            if (GUILayout.Toggle(System.Object.ReferenceEquals(selectedBackpackItem, row.item), row.name + " [" + row.id + "] x" + row.quantity, "Button")) selectedBackpackItem = row.item;
        }
        GUILayout.EndScrollView();
        BackpackRow selected = backpackRows.Find(delegate(BackpackRow row) { return System.Object.ReferenceEquals(row.item, selectedBackpackItem); });
        GUILayout.Label(L("Zaznaczono: ", "Selected: ") + (selected == null ? "—" : selected.name + " x" + selected.quantity), wrapStyle);
        GUI.enabled = selected != null;
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(L("Usuń 1", "Remove 1"))) Safe(delegate { QueueDeleteBackpack(1, false); });
        if (GUILayout.Button(L("Usuń 10", "Remove 10"))) Safe(delegate { QueueDeleteBackpack(10, false); });
        GUI.SetNextControlName("MrPrepperPlus.BackpackAmount");
        deleteAmount = GUILayout.TextField(deleteAmount, GUILayout.Width(65));
        if (GUILayout.Button(L("Usuń ilość", "Remove quantity"))) Safe(delegate
        {
            int count; if (!int.TryParse(deleteAmount, out count)) throw new FormatException(L("Podaj całkowitą ilość.", "Enter a whole quantity."));
            QueueDeleteBackpack(count, false);
        });
        GUILayout.EndHorizontal();
        if (GUILayout.Button(L("Usuń cały zaznaczony stos", "Remove the entire selected stack"))) Safe(delegate { QueueDeleteBackpack(0, true); });
        GUI.enabled = true;
        GUILayout.Label(L("Delete usuwa zaznaczony stos (kursor nad oknem, poza polem tekstowym).", "Delete removes the selected stack (pointer over window, no text field focused)."), wrapStyle);
    }
}
