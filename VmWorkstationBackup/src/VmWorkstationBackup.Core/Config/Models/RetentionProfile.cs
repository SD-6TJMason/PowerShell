namespace VmWorkstationBackup.Core.Config.Models;

public sealed class RetentionProfile
{
    public required string Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public int KeepDaily { get; set; } = 7;

    public int KeepWeekly { get; set; } = 4;

    public int KeepMonthly { get; set; } = 12;
}