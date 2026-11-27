using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;

public partial class MrPrepperPlus
{
    ConfigEntry<string> saveDirectory;
    ConfigEntry<bool> autoBackup;
    BackupJob backupJob;
    Action pendingInventoryAction;
    string backupStatus = "", lastBackupPath = "";
    class BackupJob { public volatile bool done; public string path, error; }
    class BackupInput { public string relative; public FileStream stream; }
    void InitBackupSettings()
    {
        saveDirectory = Config.Bind("Backups", "SaveDirectory", "");
        autoBackup = Config.Bind("Backups", "BeforeInventoryChanges", false);
    }
    void QueueInventoryAction(Action action)
    {
        if (backupJob != null || pendingInventoryAction != null || giveRequest != null)
            throw new InvalidOperationException(L("Poczekaj na zakończenie bieżącej operacji.", "Wait for the current operation to finish."));
        if (!autoBackup.Value) { action(); return; }
        StartBackup(action);
    }
    void StartBackup(Action after)
    {
        if (backupJob != null) throw new InvalidOperationException(L("Kopia już trwa.", "A backup is already running."));
        if (String.IsNullOrEmpty(saveDirectory.Value.Trim()))
            throw new InvalidOperationException(L("Wskaż folder zapisów w ustawieniach kopii.", "Set the save folder in Backup settings."));
        string source = saveDirectory.Value.Trim();
        string destination = Path.Combine(Paths.BepInExRootPath, "MrPrepperPlusBackups");
        BackupJob job = new BackupJob();
        pendingInventoryAction = after;
        backupJob = job;
        backupStatus = L("Tworzenie kopii…", "Creating backup…");
        message = backupStatus;
        Thread thread = new Thread(delegate()
        {
            try { job.path = CreateBackup(source, destination); }
            catch (Exception e) { job.error = Error(e); }
            finally { job.done = true; }
        });
        thread.IsBackground = true;
        try { thread.Start(); }
        catch { backupJob = null; pendingInventoryAction = null; throw; }
    }
    void PollBackup()
    {
        BackupJob job = backupJob;
        if (job == null || !job.done) return;
        backupJob = null;
        Action action = pendingInventoryAction;
        pendingInventoryAction = null;
        if (job.error != null)
        {
            backupStatus = L("Kopia nie powstała: ", "Backup failed: ") + job.error;
            message = backupStatus + (action == null ? "" : L(" Operacja na przedmiotach anulowana.", " Item operation cancelled."));
            Logger.LogWarning(message);
            return;
        }
        lastBackupPath = job.path;
        backupStatus = L("Zapisano kopię: ", "Backup saved: ") + Path.GetFileName(job.path);
        message = backupStatus;
        if (action != null) Safe(action);
    }
    static bool Within(string path, string parent)
    {
        string a = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string b = Path.GetFullPath(parent).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return String.Equals(a, b, StringComparison.OrdinalIgnoreCase) || a.StartsWith(b + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
    static List<string> BackupFiles(string root)
    {
        const long MaxBytes = 128L * 1024 * 1024;
        List<string> files = new List<string>();
        Stack<string> directories = new Stack<string>();
        directories.Push(root);
        long bytes = 0;
        while (directories.Count > 0)
        {
            string directory = directories.Pop();
            if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0) throw new IOException("Links are not supported in the save folder.");
            foreach (string child in Directory.GetDirectories(directory)) directories.Push(child);
            foreach (string file in Directory.GetFiles(directory))
            {
                FileInfo info = new FileInfo(file);
                if ((info.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("Links are not supported in the save folder.");
                bytes = checked(bytes + info.Length);
                files.Add(file.Substring(root.TrimEnd(Path.DirectorySeparatorChar).Length + 1));
                if (files.Count > 2048 || bytes > MaxBytes) throw new IOException("Save folder exceeds 2048 files / 128 MiB. Select the actual save folder.");
            }
        }
        files.Sort(StringComparer.Ordinal);
        if (files.Count == 0) throw new IOException("The selected save folder is empty.");
        return files;
    }
    static void RequireSameFiles(List<string> before, List<string> after)
    {
        if (before.Count != after.Count) throw new IOException("The save folder changed during backup; retry after saving finishes.");
        for (int i = 0; i < before.Count; i++) if (before[i] != after[i])
            throw new IOException("The save folder changed during backup; retry after saving finishes.");
    }
    static string CreateBackup(string sourcePath, string destinationPath)
    {
        string source = Path.GetFullPath(sourcePath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string destination = Path.GetFullPath(destinationPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (!Directory.Exists(source)) throw new DirectoryNotFoundException("Save folder does not exist.");
        if (String.Equals(source, Path.GetPathRoot(source).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
            throw new IOException("Select the actual save folder, not a drive root.");
        if (Within(destination, source) || Within(source, destination)) throw new IOException("Save and backup folders must be separate.");
        List<string> files = BackupFiles(source);
        List<BackupInput> inputs = new List<BackupInput>();
        string name = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
        string partial = Path.Combine(destination, "." + name + ".partial");
        string complete = Path.Combine(destination, name);
        try
        {
            long lockedBytes = 0;
            foreach (string relative in files)
            {
                // On Windows these shared-read handles exclude concurrent writers/deleters.
                FileStream stream = new FileStream(Path.Combine(source, relative), FileMode.Open, FileAccess.Read, FileShare.Read);
                inputs.Add(new BackupInput {relative = relative, stream = stream});
                lockedBytes = checked(lockedBytes + stream.Length);
                if (lockedBytes > 128L * 1024 * 1024) throw new IOException("Save folder grew beyond 128 MiB.");
            }
            RequireSameFiles(files, BackupFiles(source));
            Directory.CreateDirectory(partial);
            StringBuilder manifest = new StringBuilder();
            manifest.AppendLine("MrPrepperPlus " + Version + " backup; UTC " + DateTime.UtcNow.ToString("o"));
            manifest.AppendLine("Source: " + source);
            manifest.AppendLine("SHA-256  relative path");
            foreach (BackupInput input in inputs)
            {
                string path = Path.Combine(partial, "files", input.relative);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (FileStream target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None)) input.stream.CopyTo(target);
                input.stream.Position = 0;
                string hash;
                using (SHA256 sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(input.stream)).Replace("-", "").ToLowerInvariant();
                using (FileStream target = File.OpenRead(path))
                using (SHA256 sha = SHA256.Create())
                    if (BitConverter.ToString(sha.ComputeHash(target)).Replace("-", "").ToLowerInvariant() != hash) throw new IOException("Backup verification failed: " + input.relative);
                manifest.AppendLine(hash + "  " + input.relative);
            }
            RequireSameFiles(files, BackupFiles(source));
            File.WriteAllText(Path.Combine(partial, "BACKUP.txt"), manifest.ToString(), new UTF8Encoding(false));
            Directory.Move(partial, complete);
            return complete;
        }
        catch
        {
            if (Directory.Exists(partial)) try { Directory.Delete(partial, true); } catch { }
            throw;
        }
        finally { foreach (BackupInput input in inputs) input.stream.Dispose(); }
    }
}
