using VmWorkstationBackup.Core.Config.Models;

namespace VmWorkstationBackup.Core.Config;

public sealed class ConfigStore
{
    private readonly ConfigPaths _paths;

    public ConfigStore(ConfigPaths? paths = null)
    {
        _paths = paths ?? ConfigPaths.CreateDefault();
    }

    public ConfigPaths Paths => _paths;

    public BackupConfigurationBundle Load()
    {
        _paths.EnsureDirectoryStructure();
        var bundle = new BackupConfigurationBundle();

        if (File.Exists(_paths.SettingsFile))
        {
            bundle.Settings = ConfigSerializer.Deserialize<GlobalSettings>(File.ReadAllText(_paths.SettingsFile));
        }

        bundle.Jobs = LoadCollection<BackupJobDefinition>(_paths.JobsDirectory);
        bundle.Sources = LoadCollection<SourceDefinition>(_paths.SourcesDirectory);
        bundle.Targets = LoadCollection<TargetDefinition>(_paths.TargetsDirectory);
        bundle.RetentionProfiles = LoadCollection<RetentionProfile>(_paths.RetentionDirectory);

        if (File.Exists(_paths.CredentialsFile))
        {
            bundle.Credentials = ConfigSerializer.Deserialize<CredentialRegistry>(File.ReadAllText(_paths.CredentialsFile));
        }

        return bundle;
    }

    public void Save(BackupConfigurationBundle bundle)
    {
        _paths.EnsureDirectoryStructure();
        WriteAtomic(_paths.SettingsFile, ConfigSerializer.Serialize(bundle.Settings));
        WriteCollection(_paths.JobsDirectory, bundle.Jobs, j => j.Id);
        WriteCollection(_paths.SourcesDirectory, bundle.Sources, s => s.Id);
        WriteCollection(_paths.TargetsDirectory, bundle.Targets, t => t.Id);
        WriteCollection(_paths.RetentionDirectory, bundle.RetentionProfiles, r => r.Id);
        WriteAtomic(_paths.CredentialsFile, ConfigSerializer.Serialize(bundle.Credentials));
    }

    private static List<T> LoadCollection<T>(string directory)
    {
        if (!Directory.Exists(directory))
        {
            return new List<T>();
        }

        var items = new List<T>();
        foreach (var file in Directory.EnumerateFiles(directory, "*.json"))
        {
            items.Add(ConfigSerializer.Deserialize<T>(File.ReadAllText(file)));
        }

        return items;
    }

    private static void WriteCollection<T>(string directory, IReadOnlyList<T> items, Func<T, string> idSelector)
    {
        Directory.CreateDirectory(directory);
        var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            var id = idSelector(item);
            keep.Add(id + ".json");
            var path = Path.Combine(directory, id + ".json");
            WriteAtomic(path, ConfigSerializer.Serialize(item));
        }

        foreach (var existing in Directory.EnumerateFiles(directory, "*.json"))
        {
            if (!keep.Contains(Path.GetFileName(existing)))
            {
                File.Delete(existing);
            }
        }
    }

    private static void WriteAtomic(string path, string content)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temp = path + ".tmp";
        File.WriteAllText(temp, content);
        if (File.Exists(path))
        {
            File.Replace(temp, path, destinationBackupFileName: path + ".bak", ignoreMetadataErrors: true);
        }
        else
        {
            File.Move(temp, path);
        }
    }
}