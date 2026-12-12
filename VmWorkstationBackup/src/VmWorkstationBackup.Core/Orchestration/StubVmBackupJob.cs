namespace VmWorkstationBackup.Core.Orchestration;

/// <summary>
/// MVP placeholder — vmrun snapshot and restic/rclone transfer to be implemented in a later phase.
/// </summary>
public sealed class StubVmBackupJob : IVmBackupJob
{
    public Task<BackupJobResult> ExecuteAsync(BackupJobContext context, CancellationToken cancellationToken = default)
    {
        var lines = new List<string>
        {
            $"[stub] Starting job '{context.Job.DisplayName}' ({context.Job.Id}) in mode {context.Mode}.",
            "[todo] Invoke vmrun for snapshot/quiesce per source settings.",
            "[todo] Transfer VM artefacts via configured backend (restic/rclone).",
            $"[stub] Targets: {string.Join(", ", context.Targets.Select(t => t.Id))}"
        };

        if (context.Mode == BackupRunMode.DryRun)
        {
            lines.Add("[stub] Dry run complete — no snapshot or transfer performed.");
        }
        else
        {
            lines.Add("[stub] Backup actions not yet implemented.");
        }

        return Task.FromResult(new BackupJobResult
        {
            Succeeded = true,
            Message = context.Mode == BackupRunMode.DryRun
                ? "Dry run pre-flight completed (stub)."
                : "Job stub completed without performing backup (TODO: vmrun/restic).",
            LogLines = lines
        });
    }
}