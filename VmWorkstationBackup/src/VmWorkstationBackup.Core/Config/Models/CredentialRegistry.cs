using VmWorkstationBackup.Core.Config;

namespace VmWorkstationBackup.Core.Config.Models;

/// <summary>
/// On-disk registry: aliases only — secrets live in the OS credential store under cred:// keys.
/// </summary>
public sealed class CredentialRegistry
{
    public int SchemaVersion { get; set; } = Config.SchemaVersion.Current;

    public List<CredentialAliasEntry> Aliases { get; set; } = new();
}

public sealed class CredentialAliasEntry
{
    public required string Alias { get; set; }

    public CredentialKind Kind { get; set; }

    public string? BoundTargetId { get; set; }

    /// <summary>Reference inside the OS secret store, e.g. cred://smb-home-nas.</summary>
    public string SecretStoreKey { get; set; } = string.Empty;

    public DateTimeOffset? RotatedAt { get; set; }

    public DateTimeOffset? LastTestedAt { get; set; }

    public bool? LastTestSucceeded { get; set; }
}

public enum CredentialKind
{
    UsernamePassword,
    AccessToken,
    ResticRepositoryPassword,
    SshKey
}