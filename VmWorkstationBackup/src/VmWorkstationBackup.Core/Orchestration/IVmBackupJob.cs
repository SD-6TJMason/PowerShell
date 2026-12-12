using VmWorkstationBackup.Core.Config.Models;

namespace VmWorkstationBackup.Core.Orchestration;

public enum BackupRunMode
{
    Normal,
    DryRun,
    Pilot
}

public sealed class BackupJobContext
{
    public required BackupJobDefinition Job { get; init; }

    public SourceDefinition? Source { get; init; }

    public IReadOnlyList<TargetDefinition> Targets { get; init; } = Array.Empty<TargetDefinition>();

    public GlobalSettings Settings { get; init; } = new();

    public BackupRunMode Mode { get; init; } = BackupRunMode.Normal;
}

public sealed class BackupJobResult
{
    public bool Succeeded { get; init; }

    public string Message { get; init; } = string.Empty;

    public IReadOnlyList<string> LogLines { get; init; } = Array.Empty<string>();
}

public interface IVmBackupJob
{
    Task<BackupJobResult> ExecuteAsync(BackupJobContext context, CancellationToken cancellationToken = default);
}