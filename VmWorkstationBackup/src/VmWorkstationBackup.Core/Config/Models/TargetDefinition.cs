namespace VmWorkstationBackup.Core.Config.Models;

public sealed class TargetDefinition
{
    public required string Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public DestinationType Type { get; set; } = DestinationType.Local;

    public string? PathOrUri { get; set; }

    public string? BucketOrShare { get; set; }

    public string? PathPrefix { get; set; }

    public string? CredentialAlias { get; set; }

    public bool EncryptionAtRest { get; set; } = true;

    public string? RcloneRemoteName { get; set; }
}

public enum DestinationType
{
    Local,
    Smb,
    S3,
    WebDav,
    Ftp,
    Sftp,
    Rest,
    RcloneRemote
}