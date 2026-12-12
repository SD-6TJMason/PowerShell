namespace VmWorkstationBackup.Core.Scheduling;

public static class SchedulerSyncFactory
{
    public const string TaskFolder = @"VmBackup";

    public static ISchedulerSync CreateDefault() =>
        OperatingSystem.IsWindows()
            ? new WindowsTaskSchedulerSync()
            : new StubSchedulerSync();

    public static string TaskNameForJob(string jobId) => $"{TaskFolder}\\Job-{jobId}";
}