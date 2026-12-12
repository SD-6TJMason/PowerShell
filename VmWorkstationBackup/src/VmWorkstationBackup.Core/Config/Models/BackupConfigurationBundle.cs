namespace VmWorkstationBackup.Core.Config.Models;

public sealed class BackupConfigurationBundle
{
    public GlobalSettings Settings { get; set; } = new();

    public List<BackupJobDefinition> Jobs { get; set; } = new();

    public List<SourceDefinition> Sources { get; set; } = new();

    public List<TargetDefinition> Targets { get; set; } = new();

    public List<RetentionProfile> RetentionProfiles { get; set; } = new();

    public CredentialRegistry Credentials { get; set; } = new();
}