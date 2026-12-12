using VmWorkstationBackup.Core.Config;

namespace VmWorkstationBackup.Core.Config.Models;

public sealed class GlobalSettings
{
    public int SchemaVersion { get; set; } = Config.SchemaVersion.Current;

    public string LogLevel { get; set; } = "Information";

    public int ConcurrentJobLimit { get; set; } = 1;

    public string? AlertWebhookUrl { get; set; }

    public bool EncryptionAtRestEnabled { get; set; } = true;

    public bool EncryptionInTransitEnabled { get; set; } = true;

    public decimal PreflightFreeSpacePercentThreshold { get; set; } = 15m;

    public bool AlertsEnabled { get; set; } = true;

    public string? EmailRelayHost { get; set; }

    public int? EmailRelayPort { get; set; }
}