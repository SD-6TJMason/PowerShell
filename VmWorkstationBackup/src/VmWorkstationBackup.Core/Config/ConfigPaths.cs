namespace VmWorkstationBackup.Core.Config;

/// <summary>
/// Documented configuration layout under ProgramData (Windows) or /etc/vm-backup (Linux).
/// </summary>
public sealed class ConfigPaths
{
    public string RootDirectory { get; }
    public string SettingsFile { get; }
    public string JobsDirectory { get; }
    public string SourcesDirectory { get; }
    public string TargetsDirectory { get; }
    public string RetentionDirectory { get; }
    public string CredentialsFile { get; }

    public ConfigPaths(string rootDirectory)
    {
        RootDirectory = rootDirectory;
        SettingsFile = Path.Combine(rootDirectory, "settings.json");
        JobsDirectory = Path.Combine(rootDirectory, "jobs");
        SourcesDirectory = Path.Combine(rootDirectory, "sources");
        TargetsDirectory = Path.Combine(rootDirectory, "targets");
        RetentionDirectory = Path.Combine(rootDirectory, "retention");
        CredentialsFile = Path.Combine(rootDirectory, "credentials.json");
    }

    public const string ConfigRootEnvironmentVariable = "VMBACKUP_CONFIG_ROOT";

    public static ConfigPaths CreateDefault()
    {
        var overrideRoot = Environment.GetEnvironmentVariable(ConfigRootEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(overrideRoot))
        {
            return new ConfigPaths(overrideRoot);
        }

        if (OperatingSystem.IsWindows())
        {
            var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            return new ConfigPaths(Path.Combine(programData, "VmBackup"));
        }

        var xdg = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        var configHome = string.IsNullOrWhiteSpace(xdg)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config")
            : xdg;
        return new ConfigPaths(Path.Combine(configHome, "vm-backup"));
    }

    public void EnsureDirectoryStructure()
    {
        Directory.CreateDirectory(RootDirectory);
        Directory.CreateDirectory(JobsDirectory);
        Directory.CreateDirectory(SourcesDirectory);
        Directory.CreateDirectory(TargetsDirectory);
        Directory.CreateDirectory(RetentionDirectory);
    }
}