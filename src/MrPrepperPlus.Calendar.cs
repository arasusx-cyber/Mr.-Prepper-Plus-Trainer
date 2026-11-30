using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = System.Object;

public partial class MrPrepperPlus
{
    const int CalendarMonthDays = 30, MaxCalendarDay = 30000;
    bool calendarReady, calendarFieldsInitialized;
    string calendarSupportError = "", lastDayJumpReport = "";
    string jumpMonth = "1", jumpDay = "1", jumpHour = "6", jumpMinute = "0";
    int calendarJumps;
    Vector2 calendarScroll;
    DayJump armedDayJump;
    class CalendarStamp
    {
        public int days, hours, minutes;
        public int CalendarDay { get { return days - (hours < 3 ? 1 : 0); } }
        public long TotalMinutes { get { return (long)days * 1440 + hours * 60 + minutes; } }
    }
    class DayContext
    {
        public object saves, data, clock, player, loading;
        public string scene; public int location;
    }
    class DayJump { public DayContext context; public CalendarStamp target; public float expires; }

    void RequireCalendarContextAPI()
    {
        RequireKnownGame();
        RequireMethod("SaveingManager", "get_WasLoaded", Type.EmptyTypes, typeof(bool));
        RequireFields("SaveingManager", "fakeTimeMode", "data");
        RequireFields("LoadingScreen", "bIsCurrentlyLoading", "cLoadAsyncScene");
        RequireFields("MainPlayer", "ForceDie");
        RequireMethod("MainPlayer", "IsInputBlocked", Type.EmptyTypes, typeof(bool));
        RequireMethod("SleepManager", "IsSleeping", Type.EmptyTypes, typeof(bool));
        RequireFields("PrepperStatus", "noInteruptionsMode");
        RequireFields("TimeControler", "inProgress");
        RequireMethod("LocationManager", "GetCurrentLocationID", Type.EmptyTypes, typeof(int));
        RequireMethod("AgentInvestigating", "get_Investigating", Type.EmptyTypes, typeof(bool));
        RequireMethod("InventoryManager", "IsSomethingInScreenCenter", Type.EmptyTypes, typeof(bool));
        RequireMethod("Characters.DialogueUI", "get_Shown", Type.EmptyTypes, typeof(bool));
    }
    void InstallCalendarSupport()
    {
        try
        {
            RequireCalendarContextAPI();
            RequireFields("TimeControler", "realTime", "toGoToTime", "lastTickRealTime", "lastDayTimeValue", "realTimeText", "toGoToTimeText");
            RequireFields("TimeControler+DayTime", "days", "hours", "minutes");
            RequireMethod("TimeControler", "ForceDayTimeUpdate", Type.EmptyTypes, typeof(void));
            RequireMethod("TimeControler", "OnDayChange", Type.EmptyTypes, typeof(void));
            RequireMethod("GridedText", "Display", new Type[] {typeof(string)}, typeof(void));
            RequireFields("CalendarManager", "daysInMonth", "monthMod");
            RequireMethod("CalendarManager", "UpdatePlaceholders", Type.EmptyTypes, typeof(void));
            RequireMethod("CalendarManager", "UpdateChecks", Type.EmptyTypes, typeof(void));
            calendarReady = true; calendarSupportError = "";
        }
        catch (Exception e) { calendarSupportError = Error(e); Logger.LogWarning("Calendar: " + calendarSupportError); }
    }
    CalendarStamp ReadCalendarStamp()
    {
        object value = ReadStatic("TimeControler", "realTime");
        return new CalendarStamp {days = Convert.ToInt32(Read(value, "days")), hours = Convert.ToInt32(Read(value, "hours")), minutes = Convert.ToInt32(Read(value, "minutes"))};
    }
    static int CalendarNumber(string text, int min, int max, string caption)
    {
        int n;
        if (!Int32.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < min || n > max)
            throw new ArgumentException(caption + ": " + min + "–" + max);
        return n;
    }
    CalendarStamp ParseDayJump()
    {
        int month = CalendarNumber(jumpMonth, 1, MaxCalendarDay / CalendarMonthDays, L("Miesiąc", "Month"));
        int day = CalendarNumber(jumpDay, 1, CalendarMonthDays, L("Dzień", "Day"));
        int hour = CalendarNumber(jumpHour, 0, 23, L("Godzina", "Hour"));
        int minute = CalendarNumber(jumpMinute, 0, 59, L("Minuta", "Minute"));
        return new CalendarStamp {days = (month - 1) * CalendarMonthDays + day - 1 + (hour < 3 ? 1 : 0), hours = hour, minutes = minute};
    }
    string CalendarCaption(CalendarStamp stamp)
    {
        int day = stamp.CalendarDay;
        return L("miesiąc ", "month ") + (day / CalendarMonthDays + 1) + L(", dzień ", ", day ") + (day % CalendarMonthDays + 1)
            + " | " + stamp.hours.ToString("00") + ":" + stamp.minutes.ToString("00") + L(" | dzień gry ", " | game day ") + (day + 1);
    }
    void UseCalendarStamp(CalendarStamp stamp)
    {
        int day = Math.Max(0, Math.Min(MaxCalendarDay - 1, stamp.CalendarDay));
        jumpMonth = (day / CalendarMonthDays + 1).ToString(CultureInfo.InvariantCulture);
        jumpDay = (day % CalendarMonthDays + 1).ToString(CultureInfo.InvariantCulture);
        jumpHour = stamp.hours.ToString(CultureInfo.InvariantCulture); jumpMinute = stamp.minutes.ToString(CultureInfo.InvariantCulture);
        calendarFieldsInitialized = true; armedDayJump = null;
    }
    DayContext CurrentDayContext()
    {
        RequireKnownGame();
        object saves = Instance("SaveingManager"), loading = Instance("LoadingScreen"), clock = Instance("TimeControler"), player = Instance("MainPlayer");
        if (!Convert.ToBoolean(Read(saves, "WasLoaded")) || !Live(Read(saves, "data")))
            throw new InvalidOperationException(L("Najpierw wczytaj zapis gry.", "Load a save first."));
        if (Convert.ToBoolean(Read(saves, "fakeTimeMode")))
            throw new InvalidOperationException(L("Ta sekwencja używa osobnego czasu fabularnego. Wróć do zwykłej rozgrywki.", "This sequence uses a separate story clock. Return to normal gameplay."));
        if (Convert.ToBoolean(Read(loading, "bIsCurrentlyLoading")) || Read(loading, "cLoadAsyncScene") != null)
            throw new InvalidOperationException(L("Poczekaj na koniec ładowania.", "Wait for loading to finish."));
        if (Convert.ToBoolean(ReadStatic("TimeControler", "inProgress")) || Convert.ToBoolean(ReadStatic("CraftingManager", "craftingInProgress"))
            || backupJob != null || pendingInventoryAction != null || giveRequest != null || pendingReentry != null || manualSaveBusy || nativeSaveRoutines.Count > 0)
            throw new InvalidOperationException(L("Poczekaj na zakończenie pracy, zapisu lub innej operacji.", "Wait for work, saving or the current operation to finish."));
        object ui = Instance("Characters.DialogueUI");
        if (Convert.ToBoolean(Read(player, "ForceDie")) || Convert.ToBoolean(Call(player, "IsInputBlocked", Type.EmptyTypes))
            || Convert.ToBoolean(Read(Instance("PrepperStatus"), "noInteruptionsMode")) || Convert.ToBoolean(Call(Instance("SleepManager"), "IsSleeping", Type.EmptyTypes))
            || Convert.ToBoolean(Read(ui, "Shown")) || Live(Read(ui, "currentDialogue")) || Convert.ToBoolean(Read(Instance("AgentInvestigating"), "Investigating"))
            || Convert.ToBoolean(Call(Instance("InventoryManager"), "IsSomethingInScreenCenter", Type.EmptyTypes)))
            throw new InvalidOperationException(L("Zakończ dialog, sen, kontrolę lub otwarte okno gry. Postać musi mieć sterowanie.", "Finish the dialogue, sleep, inspection or open game panel. Player controls must be available."));
        int count = SceneManager.sceneCount;
        if (count < 1 || count > 2) throw new InvalidOperationException(L("Poczekaj na ustabilizowanie lokacji.", "Wait for the location to settle."));
        Scene scene = SceneManager.GetSceneAt(count - 1);
        if (!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("Location scene unavailable");
        return new DayContext {saves = saves, data = Read(saves, "data"), clock = clock, player = player, loading = loading, scene = scene.name, location = Convert.ToInt32(Call(Instance("LocationManager"), "GetCurrentLocationID", Type.EmptyTypes))};
    }
    static bool SameDayContext(DayContext a, DayContext b)
    {
        return a != null && b != null && Object.ReferenceEquals(a.saves,b.saves) && Object.ReferenceEquals(a.data,b.data)
            && Object.ReferenceEquals(a.clock,b.clock) && Object.ReferenceEquals(a.player,b.player) && Object.ReferenceEquals(a.loading,b.loading) && a.scene == b.scene && a.location == b.location;
    }
    void ArmDayJump()
    {
        if (!calendarReady) throw new InvalidOperationException(L("Skok niedostępny: ", "Jump unavailable: ") + calendarSupportError);
        CalendarStamp target = ParseDayJump(); DayContext context = CurrentDayContext();
        if (Convert.ToInt32(Read(Instance("CalendarManager"), "daysInMonth")) != CalendarMonthDays) throw new InvalidOperationException("Unsupported calendar month length");
        armedDayJump = new DayJump {context = context, target = target, expires = Time.realtimeSinceStartup + 20};
    }
    object BoxCalendarStamp(CalendarStamp stamp)
    {
        object value = Activator.CreateInstance(TypeOf("TimeControler+DayTime"));
        Write(value, "days", stamp.days); Write(value, "hours", stamp.hours); Write(value, "minutes", stamp.minutes); return value;
    }
    void RefreshCalendarClock(object clock, CalendarStamp stamp)
    {
        string text = stamp.hours.ToString("00") + stamp.minutes.ToString("00");
        Call(Read(clock, "realTimeText"), "Display", new Type[] {typeof(string)}, text);
        Call(Read(clock, "toGoToTimeText"), "Display", new Type[] {typeof(string)}, text);
        Call(clock, "ForceDayTimeUpdate", Type.EmptyTypes);
    }
    void ConfirmDayJump()
    {
        DayJump request = armedDayJump; armedDayJump = null;
        if (!calendarReady || request == null || Time.realtimeSinceStartup > request.expires) throw new InvalidOperationException(L("Przygotuj skok ponownie.", "Prepare the jump again."));
        DayContext context = CurrentDayContext(); CalendarStamp target = ParseDayJump();
        if (!SameDayContext(request.context, context) || request.target.TotalMinutes != target.TotalMinutes) throw new InvalidOperationException(L("Zmienił się cel lub wczytana gra. Przygotuj skok ponownie.", "The target or loaded game changed. Prepare the jump again."));
        object calendar = Instance("CalendarManager");
        if (Convert.ToInt32(Read(calendar, "daysInMonth")) != CalendarMonthDays) throw new InvalidOperationException("Unsupported calendar month length");
        CalendarStamp before = ReadCalendarStamp(); object oldTime = ReadStatic("TimeControler", "realTime"), oldTarget = Read(context.clock, "toGoToTime");
        object oldTick = Read(context.clock, "lastTickRealTime"), oldLight = Read(context.clock, "lastDayTimeValue");
        try
        {
            object value = BoxCalendarStamp(target);
            FindField(TypeOf("TimeControler"), "realTime").SetValue(null, value);
            Write(context.clock, "toGoToTime", value); Write(context.clock, "lastTickRealTime", Time.time);
            RefreshCalendarClock(context.clock, target);
        }
        catch
        {
            FindField(TypeOf("TimeControler"), "realTime").SetValue(null, oldTime);
            Write(context.clock, "toGoToTime", oldTarget); Write(context.clock, "lastTickRealTime", oldTick); Write(context.clock, "lastDayTimeValue", oldLight);
            try { RefreshCalendarClock(context.clock, before); } catch { }
            throw;
        }
        List<string> errors = new List<string>();
        if (before.days != target.days) RecoveryStep(errors, "calendar day change", delegate { Call(context.clock, "OnDayChange", Type.EmptyTypes); });
        RecoveryStep(errors, "calendar page", delegate { Write(calendar, "monthMod", 0); Call(calendar, "UpdatePlaceholders", Type.EmptyTypes); Call(calendar, "UpdateChecks", Type.EmptyTypes); });
        calendarJumps++; lastDayJumpReport = L("Zmieniono datę: ", "Date changed: ") + CalendarCaption(before) + " → " + CalendarCaption(target);
        if (errors.Count > 0) lastDayJumpReport += L(". Odświeżenie kalendarza: ", ". Calendar refresh: ") + String.Join("; ", errors.ToArray());
        message = lastDayJumpReport; Logger.LogInfo(lastDayJumpReport);
    }
    void PollDayJump()
    {
        if (armedDayJump == null) return;
        if (Time.realtimeSinceStartup > armedDayJump.expires) { armedDayJump = null; return; }
        try { if (!SameDayContext(armedDayJump.context, CurrentDayContext())) armedDayJump = null; }
        catch { armedDayJump = null; }
    }
    void ShiftCalendarDay(int delta)
    {
        CalendarStamp target = ParseDayJump(); int day = Math.Max(0, Math.Min(MaxCalendarDay - 1, target.CalendarDay + delta));
        target.days = day + (target.hours < 3 ? 1 : 0); UseCalendarStamp(target);
    }
    void DrawDayJump(float height)
    {
        calendarScroll = GUILayout.BeginScrollView(calendarScroll, GUILayout.Height(height));
        try
        {
            CalendarStamp now = ReadCalendarStamp();
            GUILayout.Label(L("Teraz: ", "Now: ") + CalendarCaption(now), wrapStyle);
            if (!calendarFieldsInitialized) UseCalendarStamp(now);
        }
        catch { GUILayout.Label(L("Wczytaj zapis, aby zobaczyć datę.", "Load a save to see the date.")); }
        DrawManualSave();
        GUILayout.Space(8);
        GUILayout.Label(L("Wybierz miesiąc i dzień kalendarza", "Choose the calendar month and day"));
        string before = jumpMonth + "/" + jumpDay + "/" + jumpHour + "/" + jumpMinute;
        GUILayout.BeginHorizontal();
        GUILayout.Label(L("Miesiąc", "Month"), GUILayout.Width(75)); jumpMonth = GUILayout.TextField(jumpMonth, GUILayout.Width(70));
        GUILayout.Label(L("Dzień", "Day"), GUILayout.Width(60)); jumpDay = GUILayout.TextField(jumpDay, GUILayout.Width(60));
        GUILayout.EndHorizontal();
        int selected; Int32.TryParse(jumpDay, out selected);
        string[] days = new string[CalendarMonthDays]; for (int i = 0; i < days.Length; i++) days[i] = (i + 1).ToString();
        int choice = GUILayout.SelectionGrid(selected - 1, days, 6);
        if (choice >= 0 && choice < CalendarMonthDays && choice != selected - 1) jumpDay = (choice + 1).ToString();
        GUILayout.BeginHorizontal();
        GUILayout.Label(L("Godzina", "Hour"), GUILayout.Width(75)); jumpHour = GUILayout.TextField(jumpHour, GUILayout.Width(60));
        GUILayout.Label(":", GUILayout.Width(12)); jumpMinute = GUILayout.TextField(jumpMinute, GUILayout.Width(60));
        GUILayout.EndHorizontal();
        if (before != jumpMonth + "/" + jumpDay + "/" + jumpHour + "/" + jumpMinute) armedDayJump = null;
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(L("Aktualna data", "Current date"))) Safe(delegate { UseCalendarStamp(ReadCalendarStamp()); });
        if (GUILayout.Button("−1 " + L("dzień", "day"))) Safe(delegate { ShiftCalendarDay(-1); });
        if (GUILayout.Button("+1 " + L("dzień", "day"))) Safe(delegate { ShiftCalendarDay(1); });
        if (GUILayout.Button("+7 " + L("dni", "days"))) Safe(delegate { ShiftCalendarDay(7); });
        GUILayout.EndHorizontal();
        try { GUILayout.Label(L("Cel: ", "Target: ") + CalendarCaption(ParseDayJump()), wrapStyle); } catch (Exception e) { GUILayout.Label(Error(e), wrapStyle); }
        GUILayout.Label(L("Miesiąc ma 30 dni. Dzień kalendarza zmienia się o 03:00; 00:00–02:59 należy do poprzedniego dnia.", "Months have 30 days. The calendar day changes at 03:00; 00:00–02:59 belongs to the preceding day."), wrapStyle);
        GUILayout.Label(L("Przeskok zmienia datę bez symulowania pominiętych godzin. Zaległe wizyty i wydarzenia mogą ruszyć po wznowieniu czasu. Cofnięcie daty nie cofa zadań, przedmiotów ani wydarzeń. Przed skokiem możesz użyć „Zapisz teraz”.", "A jump changes the date without simulating skipped hours. Overdue visits and events may run when time resumes. Going back does not undo quests, items or events. You can use Save now before jumping."), wrapStyle);
        GUI.enabled = calendarReady && !manualSaveBusy && nativeSaveRoutines.Count == 0;
        if (armedDayJump == null)
        { if (GUILayout.Button(L("Przygotuj skok do wybranej daty", "Prepare jump to selected date"))) Safe(ArmDayJump); }
        else
        {
            GUILayout.Label(L("Potwierdź: ", "Confirm: ") + CalendarCaption(armedDayJump.target), wrapStyle);
            if (GUILayout.Button(L("SKOCZ DO TEGO DNIA", "JUMP TO THIS DAY"))) Safe(ConfirmDayJump);
            if (GUILayout.Button(L("Anuluj", "Cancel"))) armedDayJump = null;
        }
        GUI.enabled = true;
        if (!calendarReady) GUILayout.Label(calendarSupportError, wrapStyle);
        if (lastDayJumpReport.Length > 0) GUILayout.Label(lastDayJumpReport, wrapStyle);
        GUILayout.EndScrollView();
    }
}
