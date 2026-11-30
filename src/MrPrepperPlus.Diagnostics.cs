using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using BepInEx;

public partial class MrPrepperPlus
{
    bool Enabled(int id)
    { return id == 1 ? turbo : id == 5 ? protect : id == 7 ? paused : cheatEnabled[id]; }
    string FeatureStatus(int id)
    {
        if (!available[id]) return L("BRAK ZGODNEJ METODY", "NO COMPATIBLE METHOD");
        int count = 0, ready = 0;
        foreach (Part part in parts) if (part.feature == id) { count++; if (part.ready) ready++; }
        string status = ready < count ? L("CZĘŚCIOWO", "PARTIAL") + " " + ready + "/" + count : L("GOTOWE", "READY");
        if (failures[id] != null) return status + " | " + L("BŁĄD / OCZEKIWANIE", "ERROR / WAITING");
        if (lastApplied[id] >= 0) status += " | " + L("UŻYTO", "USED");
        else if (Enabled(id)) status += " | " + L("CZEKA NA WYWOŁANIE", "WAITING FOR CALL");
        return status;
    }
    string DiagnosticText()
    {
        StringBuilder text = new StringBuilder();
        text.AppendLine("MrPrepperPlus " + Version);
        text.AppendLine("UTC: " + DateTime.UtcNow.ToString("o"));
        text.AppendLine("This report records runtime discovery/callbacks, not a full game compatibility test.");
        text.AppendLine("Game assembly: " + (game == null ? "MISSING" : game.FullName));
        if (game != null) try
        {
            text.AppendLine("MVID: " + game.ManifestModule.ModuleVersionId);
            if (File.Exists(game.Location)) using (FileStream file = File.OpenRead(game.Location))
                using (SHA256 sha = SHA256.Create()) text.AppendLine("Assembly SHA256: " + BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "").ToLowerInvariant());
        }
        catch (Exception e) { text.AppendLine("Assembly fingerprint error: " + Error(e)); }
        text.AppendLine("Language: " + language.Value);
        text.AppendLine("Remember enabled options: " + rememberEnabledOptions.Value + "; waiting for load: " + PendingStartupCount());
        text.AppendLine("Nonfinite generator loads sanitized: " + nonfinitePowerLoads);
        text.AppendLine("Dialogue recovery ready: " + recoveryReady + "; location reentry ready: " + reentryReady);
        text.AppendLine("Recoveries: " + dialogueRecoveries + "; reentries: " + locationReentries + "; " + recoveryLastReport);
        text.AppendLine("Calendar jump ready: " + calendarReady + "; jumps: " + calendarJumps + "; " + calendarSupportError + "; " + lastDayJumpReport);
        text.AppendLine("Manual save ready: " + manualSaveReady + "; saves: " + manualSaves + "; native async routines: " + nativeSaveRoutines.Count + "; " + manualSaveSupportError + "; " + lastManualSaveReport);
        text.AppendLine("Previous manual-save file: " + lastManualSaveBackup);
        text.AppendLine("Backups configured: " + (!String.IsNullOrEmpty(saveDirectory.Value.Trim())) + "; automatic: " + autoBackup.Value);
        text.AppendLine("Experimental stacks allowed: " + experimentalStacks.Value);
        text.AppendLine("Inspected game revision: " + knownGame + "; expected SHA256=" + SupportedGameHash);
        text.AppendLine("Trainer mouse guard: " + blockClicksThroughWindow.Value + "; patched game methods=" + inputPatchedMethods + "; failed methods=" + inputPatchFailures + "; " + inputPatchError);
        text.AppendLine("Backpack deletion uses ItemsManager.RemoveItem(InterfaceItem, int); selected stack only; optional inventory backups apply.");
        for (int id = 0; id < FeatureCount; id++)
        {
            text.AppendLine();
            text.AppendLine(ids[id] + ": " + FeatureStatus(id) + "; enabled=" + Enabled(id) + "; key=" + KeyLabel(id));
            if (failures[id] != null) text.AppendLine("  Runtime: " + failures[id]);
            foreach (Part part in parts) if (part.feature == id)
                text.AppendLine("  " + part.name + ": " + (part.ready ? "ready" : "unavailable") + "; callbacks=" + part.hits + (part.error == null ? "" : "; " + part.error));
        }
        text.AppendLine();
        text.AppendLine("Anti-faint/forced-night/instant hooks are enabled only for the inspected game binary. ForceDie and arrest remain native.");
        text.AppendLine("Free crafting covers synchronous ItemControl.Craft calls only.");
        text.AppendLine("Fast crafting uses one minute per remaining item. Instant uses the native workbench coroutine, up to 25 completion steps per frame.");
        text.AppendLine("Instant construction affects the active room or the builder that owns the current countdown; paused/unstarted jobs must be started or resumed normally.");
        return text.ToString();
    }
    void ExportDiagnostics()
    {
        string directory = Path.Combine(Paths.BepInExRootPath, "MrPrepperPlusDiagnostics");
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "diagnostics-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".txt");
        File.WriteAllText(path, DiagnosticText(), new UTF8Encoding(false));
        message = L("Zapisano diagnostykę: ", "Diagnostics saved: ") + path;
    }
}
