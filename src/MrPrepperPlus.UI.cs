using System;
using BepInEx.Configuration;
using UnityEngine;

public partial class MrPrepperPlus
{
    ConfigEntry<string> language;
    ConfigEntry<bool> blockClicksThroughWindow;
    ConfigEntry<float> windowX, windowY, windowWidth, windowHeight, backgroundR, backgroundG, backgroundB, backgroundAlpha;
    Rect window = new Rect(40, 60, 720, 700);
    Texture2D windowTexture;
    GUIStyle windowStyle, wrapStyle;
    Color textureColor;
    bool minimized;
    Vector2 itemScroll, trainerScroll, settingsScroll, diagnosticScroll, messageScroll;
    int tab;
    void InitUISettings()
    {
        language = Config.Bind("UI", "Language", "PL");
        blockClicksThroughWindow = Config.Bind("UI", "BlockClicksThroughWindow", true);
        if (language.Value != "PL" && language.Value != "EN") language.Value = "PL";
        windowX = Config.Bind("UI", "X", 40f);
        windowY = Config.Bind("UI", "Y", 60f);
        windowWidth = Config.Bind("UI", "Width", 720f);
        windowHeight = Config.Bind("UI", "Height", 700f);
        backgroundR = Config.Bind("UI", "BackgroundR", .10f);
        backgroundG = Config.Bind("UI", "BackgroundG", .14f);
        backgroundB = Config.Bind("UI", "BackgroundB", .18f);
        backgroundAlpha = Config.Bind("UI", "BackgroundAlpha", .94f);
        backgroundR.Value = FiniteClamp(backgroundR.Value, 0, 1, .10f);
        backgroundG.Value = FiniteClamp(backgroundG.Value, 0, 1, .14f);
        backgroundB.Value = FiniteClamp(backgroundB.Value, 0, 1, .18f);
        backgroundAlpha.Value = FiniteClamp(backgroundAlpha.Value, .2f, 1, .94f);
        window = new Rect(FiniteClamp(windowX.Value, 0, 100000, 40), FiniteClamp(windowY.Value, 0, 100000, 60), FiniteClamp(windowWidth.Value, 360, 1600, 720), FiniteClamp(windowHeight.Value, 280, 1200, 700));
    }
    static Rect FitWindow(Rect rect, int screenWidth, int screenHeight, bool small)
    {
        float maxWidth = Math.Max(1, screenWidth - 12);
        float maxHeight = Math.Max(1, screenHeight - 12);
        float minWidth = Math.Min(500, maxWidth);
        float minHeight = Math.Min(small ? 88 : 340, maxHeight);
        rect.width = FiniteClamp(rect.width, minWidth, maxWidth, Math.Min(720, maxWidth));
        rect.height = FiniteClamp(rect.height, minHeight, maxHeight, Math.Min(small ? 88 : 700, maxHeight));
        rect.x = FiniteClamp(rect.x, 6, Math.Max(6, screenWidth - rect.width - 6), 6);
        rect.y = FiniteClamp(rect.y, 6, Math.Max(6, screenHeight - rect.height - 6), 6);
        return rect;
    }
    void EnsureStyles()
    {
        if (wrapStyle == null) { wrapStyle = new GUIStyle(GUI.skin.label); wrapStyle.wordWrap = true; }
        Color color = new Color(backgroundR.Value, backgroundG.Value, backgroundB.Value, backgroundAlpha.Value);
        if (windowTexture == null)
        {
            windowTexture = new Texture2D(1, 1);
            windowStyle = new GUIStyle(GUI.skin.window);
            foreach (GUIStyleState state in new GUIStyleState[] {windowStyle.normal, windowStyle.hover, windowStyle.active, windowStyle.focused, windowStyle.onNormal, windowStyle.onHover, windowStyle.onActive, windowStyle.onFocused})
            { state.background = windowTexture; state.textColor = Color.white; }
            windowTexture.hideFlags = HideFlags.HideAndDontSave;
            textureColor = new Color(-1, -1, -1, -1);
        }
        if (color != textureColor) { windowTexture.SetPixel(0, 0, color); windowTexture.Apply(); textureColor = color; }
    }
    void OnGUI()
    {
        if (!open)
        {
            int active = protect || turbo || paused ? 1 : 0;
            for (int i = 8; i < FeatureCount; i++) if (i != 26 && cheatEnabled[i]) active++;
            if (active > 0 || giveRequest != null || backupJob != null)
                GUI.Label(new Rect(10, 10, Math.Max(100, Screen.width - 20), 28), "MrPrepperPlus " + Version + " | " + L("aktywne opcje: ", "active options: ") + active + " | " + KeyLabel(0) + " menu | " + KeyLabel(26) + " OFF");
            return;
        }
        EnsureStyles();
        window.width = windowWidth.Value;
        window.height = minimized ? 88 : windowHeight.Value;
        window = FitWindow(window, Screen.width, Screen.height, minimized);
        CaptureGUIEvent(Event.current);
        window = GUI.Window(782415, window, Draw, "Mr Prepper Plus " + Version, windowStyle);
        window = FitWindow(window, Screen.width, Screen.height, minimized);
        if (Math.Abs(windowX.Value - window.x) > .5f || Math.Abs(windowY.Value - window.y) > .5f)
        { windowX.Value = window.x; windowY.Value = window.y; SettingsChanged(); }
    }
    void HandleCapture()
    {
        Event e = Event.current;
        if (capture < 0 || e.type != EventType.KeyDown || e.keyCode == KeyCode.None) return;
        if (e.keyCode == KeyCode.LeftControl || e.keyCode == KeyCode.RightControl) { e.Use(); return; }
        int target = capture;
        capture = -1;
        if (e.keyCode != KeyCode.Escape)
        {
            bool withCtrl = e.control || CtrlDown();
            bool duplicate = false;
            for (int j = 0; j < keys.Length; j++) if (j != target && keys[j].Value == e.keyCode && ctrl[j].Value == withCtrl) duplicate = true;
            if (duplicate) message = L("Ten skrót jest już zajęty.", "This shortcut is already assigned.");
            else { keys[target].Value = e.keyCode; ctrl[target].Value = withCtrl; SettingsChanged(); message = L("Zapisano skrót.", "Shortcut saved."); }
        }
        e.Use();
    }
    void Draw(int id)
    {
        HandleCapture();
        GUILayout.BeginHorizontal();
        GUILayout.Label(KeyLabel(0) + " menu | " + KeyLabel(26) + " OFF");
        if (GUILayout.Button(minimized ? "+" : "—", GUILayout.Width(35))) { minimized = !minimized; capture = -1; }
        if (GUILayout.Button("X", GUILayout.Width(35))) { open = false; capture = -1; GUIUtility.keyboardControl = 0; SaveSettings(); }
        GUILayout.EndHorizontal();
        if (minimized) { GUI.DragWindow(new Rect(0, 0, window.width, 20)); return; }
        tab = GUILayout.SelectionGrid(tab, new string[] {L("Przedmioty", "Items"), L("Czas / profile", "Time / profiles"), "Trainer", L("Ustawienia", "Settings"), L("Diagnostyka", "Diagnostics"), L("Skok do dnia", "Jump to day")}, 3);
        float bodyHeight = Math.Max(110, window.height - 197);
        if (tab == 0) DrawItems(bodyHeight);
        else if (tab == 1) DrawTime(bodyHeight);
        else if (tab == 2) DrawTrainer(bodyHeight);
        else if (tab == 3) DrawSettings(bodyHeight);
        else if (tab == 4) DrawDiagnostics(bodyHeight);
        else DrawDayJump(bodyHeight);
        GUILayout.FlexibleSpace();
        messageScroll = GUILayout.BeginScrollView(messageScroll, GUILayout.Height(65));
        GUILayout.Label(message, wrapStyle);
        GUILayout.EndScrollView();
        GUI.DragWindow(new Rect(0, 0, window.width, 20));
    }
    void DrawItems(float height)
    {
        itemsView = GUILayout.Toolbar(itemsView, new string[] {L("Dodawanie", "Give"), L("Usuwanie z plecaka", "Remove from backpack")});
        if (itemsView == 1) { DrawBackpack(height - 25); return; }
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(L("Odśwież listę", "Refresh list"))) Safe(Refresh);
        GUI.enabled = giveRequest != null;
        if (GUILayout.Button(L("Przerwij dodawanie", "Stop adding"))) StopGive(L("Przerwano przez użytkownika.", "Stopped by user."));
        GUI.enabled = true;
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        GUILayout.Label(L("Szukaj", "Search"), GUILayout.Width(55)); search = GUILayout.TextField(search);
        GUILayout.EndHorizontal();
        itemFilter = GUILayout.SelectionGrid(itemFilter, new string[] {L("Wszystkie", "All"), L("Ulubione", "Favorites"), L("Materiały", "Materials"), L("Jedzenie", "Food"), L("Narzędzia", "Tools"), L("Wyposażenie", "Equipment"), L("Bez kategorii", "Uncategorized")}, 4);
        itemScroll = GUILayout.BeginScrollView(itemScroll, GUILayout.Height(Math.Max(55, height - 205)));
        foreach (string item in items)
        {
            if (itemFilter == 1 && !favorites.Contains(item)) continue;
            if (itemFilter >= 2 && itemFilter <= 5 && Category(item) != itemFilter - 1) continue;
            if (itemFilter == 6 && Category(item) != 0) continue;
            if (item.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0 && ItemName(item).IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;
            if (GUILayout.Toggle(chosen == item, (favorites.Contains(item) ? "* " : "") + ItemName(item) + " [" + item + "]", "Button")) chosen = item;
        }
        GUILayout.EndScrollView();
        GUILayout.BeginHorizontal(); GUILayout.Label(L("Wybrano: ", "Selected: ") + ItemName(chosen), wrapStyle);
        GUI.enabled = items.Contains(chosen);
        if (GUILayout.Button(favorites.Contains(chosen) ? "- *" : "+ *", GUILayout.Width(45))) ToggleFavorite();
        GUILayout.EndHorizontal();
        int category = GUILayout.SelectionGrid(Category(chosen), CategoryNames(), 5);
        if (category != Category(chosen)) SetCategory(category);
        GUILayout.BeginHorizontal();
        foreach (int count in new int[] {1, 10, 50})
        { int n = count; if (GUILayout.Button("+" + n)) Safe(delegate { QueueGive(n); }); }
        amount = GUILayout.TextField(amount, GUILayout.Width(65));
        if (GUILayout.Button(L("Dodaj", "Give"))) Act(6);
        GUI.enabled = true; GUILayout.EndHorizontal();
    }
    void DrawTime(float height)
    {
        settingsScroll = GUILayout.BeginScrollView(settingsScroll, GUILayout.Height(height));
        GUILayout.Label(L("Mnożnik turbo: ", "Turbo multiplier: ") + speed.Value.ToString("0.0") + "x");
        float value = GUILayout.HorizontalSlider(speed.Value, 1, 8);
        if (Math.Abs(value - speed.Value) > .01f) { speed.Value = value; SettingsChanged(); if (turbo) Safe(delegate { SetScale(value); }); }
        if (GUILayout.Button(turbo ? L("Wyłącz turbo — poprzednie tempo", "Disable turbo — previous speed") : L("Włącz turbo", "Enable turbo"))) Act(1);
        if (GUILayout.Button(paused ? L("Wznów poprzednie tempo", "Resume previous speed") : L("Pauza", "Pause"))) Act(7);
        DrawManualSave();
        if (GUILayout.Button(L("Normalna szybkość 1x", "Normal speed 1x"))) Act(4);
        if (GUILayout.Button(protect ? L("Wyłącz ochronę parametrów", "Disable status protection") : L("Włącz ochronę parametrów", "Enable status protection"))) Act(5);
        GUILayout.Label(L("Ochrona parametrów nie jest osobną blokadą omdleń lub wymuszonego snu.", "Status protection is not a separate anti-faint or forced-sleep bypass."), wrapStyle);
        GUILayout.Space(12);
        GUILayout.Label(L("Profile — zastępują aktualnie włączone opcje:", "Profiles — replace currently enabled options:"));
        if (GUILayout.Button(L("Normalna gra — wszystko wyłączone", "Normal game — all options off"))) Safe(delegate { ApplyProfile(0); });
        if (GUILayout.Button(L("Budowanie — stamina, plecak, szybkie prace", "Building — stamina, capacity, fast jobs"))) Safe(delegate { ApplyProfile(1); });
        if (GUILayout.Button(L("Eksploracja — parametry i szybszy ruch", "Exploration — status points and faster movement"))) Safe(delegate { ApplyProfile(2); });
        if (GUILayout.Button(L("WYŁĄCZ WSZYSTKIE OPCJE", "DISABLE ALL OPTIONS"))) Act(26);
        GUILayout.Label(L("Profile nie włączają zwiększonych stosów, darmowego craftingu ani zmian kontroli agenta.", "Profiles leave enlarged stacks, free crafting and inspection changes off."), wrapStyle);
        GUILayout.EndScrollView();
    }
    void DrawTrainer(float height)
    {
        trainerScroll = GUILayout.BeginScrollView(trainerScroll, GUILayout.Height(height));
        DrawRecovery();
        GUILayout.Label(L("Omdlenia, noc i natychmiastowe prace", "Fainting, night and instant jobs"));
        for (int i = 27; i <= 30; i++) DrawCheatRow(i);
        GUILayout.Space(8);
        for (int i = 8; i <= 25; i++) { if (i == 18) { DrawCheatRow(31); DrawCheatRow(32); if (cheatEnabled[32]) SliderFloat(roomLightBrightness, L("Jasność pokoju", "Room brightness"), .1f, 1f); } DrawCheatRow(i); }
        SliderInt(capacity, L("Pojemność plecaka", "Inventory capacity"), 100, 10000);
        SliderFloat(moveMultiplier, L("Mnożnik chodzenia", "Movement multiplier"), 1, 5);
        if (experimentalStacks.Value) SliderInt(stackLimit, L("Eksperymentalny limit stosu", "Experimental stack limit"), 100, 999);
        GUILayout.EndScrollView();
    }
    void DrawCheatRow(int i)
    {
        GUILayout.BeginHorizontal();
        GUI.enabled = available[i] || cheatEnabled[i];
        if (GUILayout.Button((i == 16 ? "[1x] " : cheatEnabled[i] ? "[ON] " : "[OFF] ") + Name(i))) Act(i);
        GUI.enabled = true; GUILayout.Label(KeyLabel(i), GUILayout.Width(110)); GUILayout.EndHorizontal();
        GUILayout.Label(FeatureStatus(i), wrapStyle);
        if (failures[i] != null) GUILayout.Label(failures[i], wrapStyle);
    }
    void SliderFloat(ConfigEntry<float> entry, string caption, float min, float max)
    {
        GUILayout.Label(caption + ": " + entry.Value.ToString("0.00"));
        float value = GUILayout.HorizontalSlider(entry.Value, min, max);
        if (Math.Abs(value - entry.Value) > .005f) { entry.Value = value; SettingsChanged(); }
    }
    void SliderInt(ConfigEntry<int> entry, string caption, int min, int max)
    {
        GUILayout.Label(caption + ": " + entry.Value);
        int value = (int)GUILayout.HorizontalSlider(entry.Value, min, max);
        if (value != entry.Value) { entry.Value = value; SettingsChanged(); }
    }
    void Resize(float width, float height)
    {
        windowWidth.Value = width; windowHeight.Value = height; SettingsChanged();
    }
    void Theme(float red, float green, float blue)
    { backgroundR.Value = red; backgroundG.Value = green; backgroundB.Value = blue; SettingsChanged(); }
    void DrawSettings(float height)
    {
        settingsScroll = GUILayout.BeginScrollView(settingsScroll, GUILayout.Height(height));
        int current = language.Value == "EN" ? 1 : 0;
        int selected = GUILayout.Toolbar(current, new string[] {"Polski", "English"});
        if (selected != current) { language.Value = selected == 0 ? "PL" : "EN"; SettingsChanged(); }
        bool remember = GUILayout.Toggle(rememberEnabledOptions.Value, L("Zapamiętuj włączone opcje i przywracaj po wczytaniu zapisu", "Remember enabled options and restore after loading a save"));
        if (remember != rememberEnabledOptions.Value) SetRememberEnabledOptions(remember);
        GUILayout.Space(8);
        GUILayout.Label(L("Okno i tło", "Window and background"));
        bool block = GUILayout.Toggle(blockClicksThroughWindow.Value, L("Blokuj kliknięcia przez okno trainera", "Block clicks through the trainer window"));
        if (block != blockClicksThroughWindow.Value) { blockClicksThroughWindow.Value = block; SettingsChanged(); }
        if (!String.IsNullOrEmpty(inputPatchError)) GUILayout.Label(inputPatchError, wrapStyle);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(L("Małe", "Small"))) Resize(540, 480);
        if (GUILayout.Button(L("Średnie", "Medium"))) Resize(720, 700);
        if (GUILayout.Button(L("Duże", "Large"))) Resize(980, 820);
        GUILayout.EndHorizontal();
        SliderFloat(windowWidth, L("Szerokość", "Width"), 500, Math.Max(500, Screen.width - 12));
        SliderFloat(windowHeight, L("Wysokość", "Height"), 340, Math.Max(340, Screen.height - 12));
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(L("Ciemne", "Dark"))) Theme(.10f, .14f, .18f);
        if (GUILayout.Button(L("Zielone", "Green"))) Theme(.08f, .25f, .13f);
        if (GUILayout.Button(L("Niebieskie", "Blue"))) Theme(.08f, .16f, .32f);
        if (GUILayout.Button(L("Szare", "Gray"))) Theme(.25f, .25f, .25f);
        GUILayout.EndHorizontal();
        SliderFloat(backgroundR, "R", 0, 1); SliderFloat(backgroundG, "G", 0, 1); SliderFloat(backgroundB, "B", 0, 1);
        SliderFloat(backgroundAlpha, L("Krycie tła (1 = pełne)", "Background opacity (1 = opaque)"), .2f, 1);
        GUILayout.Space(12);
        GUILayout.Label(L("Kopie zapisów", "Save backups"));
        GUILayout.Label(L("Wskaż rzeczywisty folder zapisów. Kopia obejmuje pliki zapisane na dysku; nie wymusza zapisu gry.", "Select the actual save folder. Backups copy disk files; they do not trigger a game save."), wrapStyle);
        string folder = GUILayout.TextField(saveDirectory.Value);
        if (folder != saveDirectory.Value) { saveDirectory.Value = folder; SettingsChanged(); }
        if (GUILayout.Button(L("Odczytaj folder zapisów z gry", "Read the save folder from the game"))) Safe(DiscoverSaveDirectory);
        bool automatic = GUILayout.Toggle(autoBackup.Value, L("Kopia przed dodawaniem, uzupełnianiem i usuwaniem przedmiotów", "Backup before giving, filling and removing items"));
        if (automatic != autoBackup.Value) { autoBackup.Value = automatic; SettingsChanged(); }
        GUI.enabled = backupJob == null;
        if (GUILayout.Button(L("Zrób kopię teraz", "Back up now"))) Safe(delegate { StartBackup(null); });
        GUI.enabled = true;
        GUILayout.Label(backupStatus, wrapStyle);
        if (lastBackupPath.Length > 0) GUILayout.Label(lastBackupPath, wrapStyle);
        GUILayout.Space(12);
        bool experimental = GUILayout.Toggle(experimentalStacks.Value, L("Udostępnij eksperymentalne powiększanie stosów", "Allow experimental enlarged stacks"));
        if (experimental != experimentalStacks.Value)
        { experimentalStacks.Value = experimental; if (!experimental) { cheatEnabled[25] = false; RestoreFields(25); } SettingsChanged(); }
        GUILayout.Label(L("Uzupełnianie i dodawanie używa zwykłych limitów. Wyłączenie eksperymentu nie rozdziela istniejących nadmiernych stosów.", "Fill and Give use normal limits. Disabling the experiment does not split existing oversized stacks."), wrapStyle);
        GUILayout.Space(12);
        GUILayout.Label(L("Skróty klawiszowe — Esc anuluje przypisywanie", "Shortcuts — Esc cancels assignment"));
        for (int i = 0; i < FeatureCount; i++)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(Name(i), GUILayout.Width(Math.Max(150, window.width * .40f)));
            if (GUILayout.Button(capture == i ? L("Naciśnij klawisz…", "Press a key…") : KeyLabel(i))) capture = i;
            if (i != 0 && i != 26 && GUILayout.Button("X", GUILayout.Width(28))) { keys[i].Value = KeyCode.None; capture = -1; SettingsChanged(); }
            GUILayout.EndHorizontal();
        }
        if (GUILayout.Button(L("Zapisz ustawienia", "Save settings"))) SaveSettings();
        GUILayout.EndScrollView();
    }
    void DrawDiagnostics(float height)
    {
        diagnosticScroll = GUILayout.BeginScrollView(diagnosticScroll, GUILayout.Height(height));
        if (GUILayout.Button(L("Eksportuj raport diagnostyczny", "Export diagnostics"))) Safe(ExportDiagnostics);
        GUILayout.Label(L("GOTOWE = znaleziono metodę/pole; UŻYTO = kod opcji wykonał się. To nie jest potwierdzenie pełnej zgodności rozgrywki.", "READY = method/field found; USED = option code ran. This does not certify full gameplay compatibility."), wrapStyle);
        GUILayout.Label(L("Rewizja gry rozpoznana: ", "Game revision recognized: ") + knownGame, wrapStyle);
        GUILayout.Label(L("Ochrona przed omdleniem zachowuje jawne zdarzenia fabularne ForceDie i aresztowanie. Włącz ją przed omdleniem.", "Anti-faint preserves explicit ForceDie events and arrest. Enable it before collapsing."), wrapStyle);
        for (int i = 1; i < FeatureCount; i++)
        {
            if (i == 26) continue;
            GUILayout.Space(6); GUILayout.Label(Name(i) + ": " + FeatureStatus(i), wrapStyle);
            foreach (Part part in parts) if (part.feature == i)
            {
                GUILayout.Label("  " + part.name + " — " + (part.ready ? "OK" : L("BRAK", "MISSING")) + "; " + L("wywołania: ", "callbacks: ") + part.hits, wrapStyle);
                if (part.error != null) GUILayout.Label("  " + part.error, wrapStyle);
            }
            if (failures[i] != null) GUILayout.Label(failures[i], wrapStyle);
        }
        GUILayout.EndScrollView();
    }
}
