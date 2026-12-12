using System.Diagnostics;
using System.Text;
using VmWorkstationBackup.Core.Config.Models;

namespace VmWorkstationBackup.Core.Scheduling;

/// <summary>
/// Creates and updates Task Scheduler tasks via schtasks.exe.
/// </summary>
public sealed class WindowsTaskSchedulerSync : ISchedulerSync
{
    public SchedulerSyncResult SyncJobs(IReadOnlyList<BackupJobDefinition> jobs, string executablePath, string? executableArgumentsPrefix = null)
    {
        if (!OperatingSystem.IsWindows())
        {
            return new SchedulerSyncResult
            {
                Succeeded = false,
                Message = "Task Scheduler sync requires Windows."
            };
        }

        var prefix = string.IsNullOrWhiteSpace(executableArgumentsPrefix) ? string.Empty : executableArgumentsPrefix.Trim() + " ";
        var synced = new List<string>();
        var errors = new StringBuilder();

        foreach (var job in jobs)
        {
            var taskName = SchedulerSyncFactory.TaskNameForJob(job.Id);
            if (!job.Enabled || job.Schedule is null || job.Schedule.Kind == ScheduleKind.Disabled)
            {
                _ = RunSchTasks($"/Delete /TN \"{taskName}\" /F");
                continue;
            }

            var args = $"{prefix}--run --job {job.Id}";
            var tr = $"\"{executablePath}\" {args}";
            var scheduleArgs = BuildScheduleArguments(job.Schedule);
            var createArgs = $"/Create /TN \"{taskName}\" /TR \"{tr}\" {scheduleArgs} /F /RL LIMITED";
            var (ok, output) = RunSchTasks(createArgs);
            if (ok)
            {
                synced.Add(taskName);
            }
            else
            {
                errors.AppendLine($"Job {job.Id}: {output}");
            }
        }

        return new SchedulerSyncResult
        {
            Succeeded = errors.Length == 0,
            Message = errors.Length == 0
                ? $"Synchronised {synced.Count} scheduled task(s)."
                : errors.ToString().Trim(),
            TaskNames = synced
        };
    }

    public SchedulerSyncResult DisableJob(string jobId)
    {
        var taskName = SchedulerSyncFactory.TaskNameForJob(jobId);
        var (ok, output) = RunSchTasks($"/Delete /TN \"{taskName}\" /F");
        return new SchedulerSyncResult
        {
            Succeeded = ok,
            Message = ok ? $"Removed task {taskName}." : output,
            TaskNames = ok ? new[] { taskName } : Array.Empty<string>()
        };
    }

    public DateTimeOffset? TryGetNextRunTime(string jobId)
    {
        var taskName = SchedulerSyncFactory.TaskNameForJob(jobId);
        var (_, output) = RunSchTasks($"/Query /TN \"{taskName}\" /FO LIST /V");
        if (string.IsNullOrWhiteSpace(output))
        {
            return null;
        }

        foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (line.StartsWith("Next Run Time:", StringComparison.OrdinalIgnoreCase))
            {
                var value = line["Next Run Time:".Length..].Trim();
                if (DateTime.TryParse(value, out var local))
                {
                    return new DateTimeOffset(local);
                }
            }
        }

        return null;
    }

    private static string BuildScheduleArguments(ScheduleDefinition schedule)
    {
        return schedule.Kind switch
        {
            ScheduleKind.Weekly => $"/SC WEEKLY /D {FormatDays(schedule.DaysOfWeek)} /ST {FormatTime(schedule.TimeOfDay)}",
            ScheduleKind.CustomCron => $"/SC DAILY /ST {FormatTime(schedule.TimeOfDay)}",
            _ => $"/SC DAILY /ST {FormatTime(schedule.TimeOfDay)}"
        };
    }

    private static string FormatTime(string timeOfDay) =>
        TimeSpan.TryParse(timeOfDay, out var ts)
            ? $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}"
            : timeOfDay;

    private static string FormatDays(IReadOnlyList<DayOfWeek> days)
    {
        if (days.Count == 0)
        {
            return "MON";
        }

        static string Map(DayOfWeek d) => d switch
        {
            DayOfWeek.Monday => "MON",
            DayOfWeek.Tuesday => "TUE",
            DayOfWeek.Wednesday => "WED",
            DayOfWeek.Thursday => "THU",
            DayOfWeek.Friday => "FRI",
            DayOfWeek.Saturday => "SAT",
            DayOfWeek.Sunday => "SUN",
            _ => "MON"
        };

        return string.Join(",", days.Select(Map));
    }

    private static (bool Ok, string Output) RunSchTasks(string arguments)
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "schtasks.exe",
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };
            process.Start();
            var stdout = process.StandardOutput.ReadToEnd();
            var stderr = process.StandardError.ReadToEnd();
            process.WaitForExit();
            var combined = (stdout + stderr).Trim();
            if (process.ExitCode == 0)
            {
                return (true, combined);
            }

            if (combined.Contains("The system cannot find", StringComparison.OrdinalIgnoreCase))
            {
                return (true, combined);
            }

            return (false, combined);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }
}