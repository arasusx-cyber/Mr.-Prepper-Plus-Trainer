using System.Text.Json;

string root = Path.Combine(Path.GetTempPath(), "Mr. Prepper installer żółw " + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
var results = new List<object>();
try
{
    string pending = Path.Combine(root, "new plugin.tmp");
    string active = Path.Combine(root, "MrPrepperPlus.dll");
    string backups = Path.Combine(root, "previous versions");
    Directory.CreateDirectory(backups);
    File.WriteAllText(pending, "new version"); File.WriteAllText(active, "old version");
    bool rejected = false;
    try { File.Replace(pending, active, ""); } catch (ArgumentException) { rejected = true; }
    if (!rejected || File.ReadAllText(active) != "old version" || File.ReadAllText(pending) != "new version") throw new Exception("Empty backup path regression failed");
    results.Add(new {name = "empty_backup_string_is_rejected_without_replacing_target", passed = true});

    string backup = Path.Combine(backups, "replaced-MrPrepperPlus.dll");
    File.Replace(pending, active, backup);
    if (File.ReadAllText(active) != "new version" || File.ReadAllText(backup) != "old version" || File.Exists(pending)) throw new Exception("Valid backup replacement failed");
    results.Add(new {name = "real_backup_path_preserves_old_bytes_and_installs_new_bytes_with_spaces_and_unicode", passed = true});

    pending = Path.Combine(root, "first install.tmp");
    string first = Path.Combine(root, "first install.dll");
    File.WriteAllText(pending, "first version"); File.Move(pending, first);
    if (File.ReadAllText(first) != "first version" || File.Exists(pending)) throw new Exception("First install failed");
    results.Add(new {name = "first_install_move_creates_the_plugin", passed = true});

    string missing = Path.Combine(root, "missing.tmp");
    bool failed = false;
    try { File.Replace(missing, active, Path.Combine(backups, "failed replacement.dll")); } catch (IOException) { failed = true; }
    if (!failed || File.ReadAllText(active) != "new version") throw new Exception("Failed replacement damaged active plugin");
    results.Add(new {name = "missing_source_does_not_damage_the_active_plugin", passed = true});

    File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "installer-io-results.json"), JsonSerializer.Serialize(new {runtime = Environment.Version.ToString(), os = Environment.OSVersion.ToString(), powerShellExecuted = false, results}, new JsonSerializerOptions {WriteIndented = true}));
    Console.WriteLine("Installer file operations: " + results.Count + "/" + results.Count + " passed; .NET filesystem checks only, not Windows PowerShell execution.");
}
finally { Directory.Delete(root, true); }
