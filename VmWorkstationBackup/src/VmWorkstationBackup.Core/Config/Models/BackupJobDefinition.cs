namespace VmWorkstationBackup.Core.Config.Models;

public sealed class BackupJobDefinition
{
    public required string Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public bool Enabled { get; set; } = true;

    public string? SourceId { get; set; }

    public IReadOnlyList<string> TargetIds { get; set; } = Array.Empty<string>();

    public string? RetentionProfileId { get; set; }

    /// <summary>Task Scheduler trigger summary (daily time, days of week, etc.).</summary>
    public ScheduleDefinition? Schedule { get; set; }

    public bool DryRunByDefault { get; set; }

    public bool PilotMode { get; set; }
}

public sealed class ScheduleDefinition
{
    public ScheduleKind Kind { get; set; } = ScheduleKind.Daily;

    /// <summary>Local time of day (HH:mm).</summary>
    public string TimeOfDay { get; set; } = "02:00";

    public IReadOnlyList<DayOfWeek> DaysOfWeek { get; set; } =
        new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday };

    public string? CronExpression { get; set; }
}

public enum ScheduleKind
{
    Daily,
    Weekly,
    CustomCron,
    Disabled
}