namespace VmWorkstationBackup.Core.Snapshots;

/// <summary>
/// TODO: Wire vmrun.exe snapshot create/delete with timeouts and quiesce flags.
/// </summary>
public sealed class StubVmRunSnapshotModule : ISnapshotModule
{
    public Task<SnapshotResult> CreateSnapshotAsync(SnapshotRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new SnapshotResult
        {
            Succeeded = false,
            Message = $"[stub] vmrun snapshot not implemented for '{request.VmxPath}'."
        });

    public Task<SnapshotResult> RemoveSnapshotAsync(string vmxPath, string snapshotName, CancellationToken cancellationToken = default) =>
        Task.FromResult(new SnapshotResult
        {
            Succeeded = false,
            Message = "[stub] vmrun snapshot removal not implemented."
        });
}