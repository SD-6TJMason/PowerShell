namespace VmWorkstationBackup.Core.Snapshots;

public sealed class SnapshotRequest
{
    public required string VmxPath { get; init; }

    public required string SnapshotName { get; init; }

    public bool PreferGuestQuiesce { get; init; } = true;
}

public sealed class SnapshotResult
{
    public bool Succeeded { get; init; }

    public string Message { get; init; } = string.Empty;
}

public interface ISnapshotModule
{
    Task<SnapshotResult> CreateSnapshotAsync(SnapshotRequest request, CancellationToken cancellationToken = default);

    Task<SnapshotResult> RemoveSnapshotAsync(string vmxPath, string snapshotName, CancellationToken cancellationToken = default);
}