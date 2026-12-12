using VmWorkstationBackup.Core.Config.Models;

namespace VmWorkstationBackup.Core.Scheduling;

public sealed class SchedulerSyncResult
{
    public bool Succeeded { get; init; }

    public string Message { get; init; } = string.Empty;

    public IReadOnlyList<string> TaskNames { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Maps job definitions to OS scheduler objects (Task Scheduler on Windows).
/// </summary>
public interface ISchedulerSync
{
    SchedulerSyncResult SyncJobs(IReadOnlyList<BackupJobDefinition> jobs, string executablePath, string? executableArgumentsPrefix = null);

    SchedulerSyncResult DisableJob(string jobId);

    DateTimeOffset? TryGetNextRunTime(string jobId);
}