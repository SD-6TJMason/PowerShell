using VmWorkstationBackup.Core.Config.Models;

namespace VmWorkstationBackup.Core.Scheduling;

public sealed class StubSchedulerSync : ISchedulerSync
{
    public SchedulerSyncResult SyncJobs(IReadOnlyList<BackupJobDefinition> jobs, string executablePath, string? executableArgumentsPrefix = null)
    {
        var names = jobs.Where(j => j.Enabled && j.Schedule?.Kind != ScheduleKind.Disabled)
            .Select(j => SchedulerSyncFactory.TaskNameForJob(j.Id))
            .ToList();
        return new SchedulerSyncResult
        {
            Succeeded = true,
            Message = "Scheduler sync is not implemented on this platform (stub). On Windows hosts, Task Scheduler tasks would be created.",
            TaskNames = names
        };
    }

    public SchedulerSyncResult DisableJob(string jobId) => new()
    {
        Succeeded = true,
        Message = $"Scheduler disable stub for job {jobId}.",
        TaskNames = new[] { SchedulerSyncFactory.TaskNameForJob(jobId) }
    };

    public DateTimeOffset? TryGetNextRunTime(string jobId) => null;
}