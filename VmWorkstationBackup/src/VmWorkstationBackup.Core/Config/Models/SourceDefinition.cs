namespace VmWorkstationBackup.Core.Config.Models;

public sealed class SourceDefinition
{
    public required string Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string? VmxPath { get; set; }

    public bool PreferGuestQuiesce { get; set; } = true;

    public bool PowerOffFallback { get; set; }

    public string? MaintenanceWindowDescription { get; set; }
}