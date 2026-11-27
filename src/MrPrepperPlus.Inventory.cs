using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;

public partial class MrPrepperPlus
{
    readonly List<string> items = new List<string>();
    readonly Dictionary<string, string> display = new Dictionary<string, string>();
    readonly Dictionary<string, int> itemCategories = new Dictionary<string, int>();
    readonly HashSet<string> favorites = new HashSet<string>();
    ConfigEntry<string> favoriteConfig, categoryConfig;
    string chosen = "", search = "", amount = "1";
    int itemFilter;
    GiveRequest giveRequest;
    float nextGivePoll, suppressStacksUntil;
    class GiveRequest
    {
        public string id;
        public object manager, info;
        public int requested, submitted, observed, limit, pending;
        public long before;
        public float waitStart;
    }
    class FillTarget { public object item; public int limit; }

    void InitInventorySettings()
    {
        favoriteConfig = Config.Bind("Items", "Favorites", "");
        categoryConfig = Config.Bind("Items", "Categories", "");
        foreach (string entry in favoriteConfig.Value.Split('|')) if (entry.Length > 0)
            try { favorites.Add(Uri.UnescapeDataString(entry)); } catch { }
        foreach (string entry in categoryConfig.Value.Split('|'))
        {
            int split = entry.LastIndexOf('=');
            int category;
            if (split > 0 && int.TryParse(entry.Substring(split + 1), out category) && category >= 1 && category <= 4)
                try { itemCategories[Uri.UnescapeDataString(entry.Substring(0, split))] = category; } catch { }
        }
    }
    void StoreItemPreferences()
    {
        List<string> values = new List<string>();
        foreach (string item in favorites) values.Add(Uri.EscapeDataString(item));
        values.Sort(StringComparer.Ordinal);
        favoriteConfig.Value = String.Join("|", values.ToArray());
        values.Clear();
        foreach (KeyValuePair<string, int> pair in itemCategories) values.Add(Uri.EscapeDataString(pair.Key) + "=" + pair.Value);
        values.Sort(StringComparer.Ordinal);
        categoryConfig.Value = String.Join("|", values.ToArray());
        SettingsChanged();
    }
    void ToggleFavorite()
    {
        if (!items.Contains(chosen)) return;
        if (!favorites.Remove(chosen)) favorites.Add(chosen);
        StoreItemPreferences();
    }
    int Category(string id) { int category; return itemCategories.TryGetValue(id, out category) ? category : 0; }
    void SetCategory(int category)
    {
        if (!items.Contains(chosen)) return;
        if (category == 0) itemCategories.Remove(chosen); else itemCategories[chosen] = category;
        StoreItemPreferences();
    }
    string[] CategoryNames()
    { return new string[] {L("Bez kategorii", "Uncategorized"), L("Materiały", "Materials"), L("Jedzenie", "Food"), L("Narzędzia", "Tools"), L("Wyposażenie", "Equipment")}; }
    string ItemName(string id) { string name; return display.TryGetValue(id, out name) ? name : id; }
    object GetItemInfo(string id)
    {
        object database = Instance("ItemsInfo");
        MethodInfo getter = database.GetType().GetMethod("GetItemInfo", F, null, new Type[] {typeof(string)}, null);
        if (getter == null) throw new MissingMethodException("ItemsInfo", "GetItemInfo");
        object info = getter.Invoke(database, new object[] {id});
        if (!Live(info)) throw new InvalidOperationException("Missing item info: " + id);
        if (!String.Equals(Convert.ToString(Read(info, "Name")), id, StringComparison.Ordinal)) throw new InvalidOperationException("Item database returned a different ID: " + id);
        return info;
    }
    void Refresh()
    {
        object database = Instance("ItemsInfo");
        IDictionary dictionary = Read(database, "itemsDictionary") as IDictionary;
        if (dictionary == null || dictionary.Count == 0) throw new InvalidOperationException(L("Baza przedmiotów niegotowa.", "Item database is not ready."));
        List<string> freshItems = new List<string>();
        Dictionary<string, string> freshDisplay = new Dictionary<string, string>();
        foreach (object key in dictionary.Keys)
        {
            string id = key as string;
            if (String.IsNullOrEmpty(id)) continue;
            string name = id;
            try
            {
                object info = GetItemInfo(id);
                try { string text = Read(info, "DisplayName") as string; if (!String.IsNullOrEmpty(text)) name = text; } catch { }
                if (name == id)
                {
                    MethodInfo translate = TypeOf("ItemsManager").GetMethod("GetTranslatin", F, null, new Type[] {typeof(string)}, null);
                    if (translate != null && translate.IsStatic)
                    { string text = translate.Invoke(null, new object[] {id}) as string; if (!String.IsNullOrEmpty(text)) name = text; }
                }
            }
            catch (Exception e) { Logger.LogWarning("Item " + id + ": " + Error(e)); }
            freshItems.Add(id); freshDisplay[id] = name;
        }
        freshItems.Sort(delegate(string a, string b)
        {
            int order = StringComparer.CurrentCultureIgnoreCase.Compare(freshDisplay[a], freshDisplay[b]);
            return order == 0 ? StringComparer.Ordinal.Compare(a, b) : order;
        });
        items.Clear(); items.AddRange(freshItems); display.Clear();
        foreach (KeyValuePair<string, string> pair in freshDisplay) display[pair.Key] = pair.Value;
        if (!items.Contains(chosen)) chosen = "";
        message = L("Wczytano przedmioty: ", "Loaded items: ") + items.Count;
    }
    IEnumerable Inventory(object manager)
    {
        IEnumerable inventory = Call(manager, "GetItemsFromEquipment", Type.EmptyTypes) as IEnumerable;
        if (inventory == null) throw new InvalidOperationException(L("Ekwipunek niegotowy — wczytaj zapis.", "Inventory is not ready; load a save."));
        return inventory;
    }
    int NativeLimit(object info)
    {
        if (!Convert.ToBoolean(Read(info, "stackable"))) return 1;
        int limit = Convert.ToInt32(Read(info, "maxStack"));
        if (limit == 0) return 999; // Confirmed default in InterfaceItem.StackItems.
        if (limit < 1) throw new InvalidOperationException("Invalid native stack limit");
        return limit;
    }
    long ItemTotal(object manager, object info, bool validateLimits)
    {
        long total = 0;
        foreach (object item in Inventory(manager))
        {
            if (!Live(item) || !Convert.ToBoolean(Read(item, "playerItem"))) continue;
            int quantity = Convert.ToInt32(Read(item, "Quantity"));
            if (quantity <= 0) continue;
            object currentInfo = Read(item, "Info");
            if (!Live(currentInfo)) throw new InvalidOperationException(L("Przedmiot w ekwipunku nie ma opisu.", "An inventory item has no metadata."));
            if (!String.Equals(Convert.ToString(Read(currentInfo, "Name")), Convert.ToString(Read(info, "Name")), StringComparison.Ordinal)) continue;
            if (validateLimits && quantity > NativeLimit(currentInfo))
                throw new InvalidOperationException(L("Wybrany przedmiot ma stos ponad zwykły limit. Najpierw rozdziel go w grze.", "The selected item has an oversized stack. Split it in the game first."));
            total = checked(total + quantity);
        }
        return total;
    }
    void Give()
    {
        int count;
        if (!int.TryParse(amount, out count) || count < 1 || count > 999)
            throw new ArgumentOutOfRangeException(L("Ilość: 1–999", "Quantity: 1–999"));
        QueueGive(count);
    }
    void QueueGive(int count)
    {
        if (count < 1 || count > 999) throw new ArgumentOutOfRangeException("count");
        if (!items.Contains(chosen)) throw new InvalidOperationException(L("Wybierz przedmiot z listy.", "Select an item from the list."));
        string id = chosen;
        QueueInventoryAction(delegate { StartGive(id, count); });
    }
    void StartGive(string id, int count)
    {
        if (giveRequest != null) throw new InvalidOperationException(L("Dodawanie już trwa.", "An item operation is already running."));
        object manager = Instance("ItemsManager");
        object info = GetItemInfo(id);
        int limit = NativeLimit(info);
        long before = ItemTotal(manager, info, true);
        giveRequest = new GiveRequest {id = id, manager = manager, info = info, requested = count, limit = limit, before = before};
        nextGivePoll = 0;
        message = L("Rozpoczęto dodawanie: ", "Adding: ") + count + " x " + ItemName(id);
    }
    void CancelGive()
    {
        if (giveRequest != null) suppressStacksUntil = Time.realtimeSinceStartup + 10f;
        giveRequest = null;
    }
    void StopGive(string reason)
    {
        GiveRequest request = giveRequest;
        if (request == null) return;
        message = reason + " " + L("Zlecono: ", "Submitted: ") + request.submitted + "/" + request.requested + "; " + L("zaobserwowano w plecaku: ", "observed in inventory: ") + request.observed + ".";
        CancelGive();
    }
    void TickGive()
    {
        GiveRequest request = giveRequest;
        if (request == null || Time.realtimeSinceStartup < nextGivePoll) return;
        if (Time.timeScale <= 0) { request.waitStart = Time.realtimeSinceStartup; return; }
        nextGivePoll = Time.realtimeSinceStartup + .1f;
        try
        {
            if (!Live(request.manager) || !System.Object.ReferenceEquals(Instance("ItemsManager"), request.manager))
            { StopGive(L("Przerwano po zmianie zapisu/sceny.", "Stopped after a save/scene change.")); return; }
            if (request.pending > 0)
            {
                long delta = ItemTotal(request.manager, request.info, true) - request.before;
                if (delta >= request.pending)
                {
                    request.observed += request.pending;
                    request.pending = 0;
                    Applied(6);
                }
                else
                {
                    if (Time.realtimeSinceStartup - request.waitStart >= 5f)
                    {
                        if (delta > 0) request.observed += (int)Math.Min(delta, request.pending);
                        StopGive(L("Brak potwierdzenia całej porcji. Pozostałych nie wysłano.", "The full batch was not observed. Remaining batches were not submitted."));
                    }
                    return;
                }
            }
            if (request.submitted >= request.requested)
            { StopGive(L("Zakończono.", "Finished.")); return; }
            int chunk = Math.Min(request.requested - request.submitted, request.limit);
            request.before = ItemTotal(request.manager, request.info, true);
            request.pending = chunk;
            request.waitStart = Time.realtimeSinceStartup;
            // Mark attempted submission before invoking: an exception may follow a partial game-side effect.
            request.submitted += chunk;
            Call(request.manager, "AddItemWithDelay", new Type[] {typeof(string), typeof(int)}, request.id, chunk);
            message = L("Dodawanie: ", "Adding: ") + request.observed + "/" + request.requested + " — " + ItemName(request.id);
        }
        catch (Exception e) { Fail(6, e); StopGive(L("Przerwano: ", "Stopped: ") + Error(e)); }
    }
    void FillStacksOnce()
    {
        object manager = Instance("ItemsManager");
        List<FillTarget> targets = new List<FillTarget>();
        int skipped = 0, oversized = 0, changed = 0, refreshErrors = 0;
        foreach (object item in Inventory(manager))
        {
            try
            {
                if (!Live(item) || !Convert.ToBoolean(Read(item, "playerItem"))) continue;
                object info = Read(item, "Info");
                int quantity = Convert.ToInt32(Read(item, "Quantity"));
                if (quantity <= 0 || !Convert.ToBoolean(Read(info, "stackable"))) continue;
                int limit = NativeLimit(info);
                if (quantity > limit) { oversized++; continue; }
                if (quantity < limit) targets.Add(new FillTarget {item = item, limit = limit});
            }
            catch (Exception e) { skipped++; Logger.LogWarning("Fill scan: " + Error(e)); }
        }
        try
        {
            foreach (FillTarget target in targets)
                try
                {
                    Write(target.item, "Quantity", target.limit); changed++;
                    if (knownGame)
                    {
                        object drag = Call(target.item, "GetComponent", new Type[] {typeof(Type)}, TypeOf("DraggableItem"));
                        if (Live(drag)) Call(drag, "RefreshItem", new Type[] {typeof(bool), typeof(bool)}, false, true);
                    }
                }
                catch (Exception e) { skipped++; Logger.LogWarning("Fill write: " + Error(e)); }
        }
        finally
        {
            // Keep both refresh attempts independent after any successful mutation.
            if (changed > 0)
            {
                try { Call(manager, "SetInventoryDirty", Type.EmptyTypes); } catch (Exception e) { refreshErrors++; Logger.LogWarning("Inventory refresh: " + Error(e)); }
                try { Call(manager, "UpdateMyCash", Type.EmptyTypes); } catch (Exception e) { refreshErrors++; Logger.LogWarning("Cash refresh: " + Error(e)); }
            }
        }
        if (refreshErrors == 0) Applied(16);
        else Fail(16, new InvalidOperationException("Inventory refresh failed: " + refreshErrors));
        message = L("Uzupełniono: ", "Filled: ") + changed + "; " + L("pominięto błędne: ", "invalid skipped: ") + skipped + "; " + L("ponad limit: ", "oversized: ") + oversized + "; " + L("błędy odświeżenia: ", "refresh errors: ") + refreshErrors + ".";
    }
}
