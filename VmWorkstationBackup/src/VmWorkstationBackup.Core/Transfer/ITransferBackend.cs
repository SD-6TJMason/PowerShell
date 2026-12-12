using VmWorkstationBackup.Core.Config.Models;

namespace VmWorkstationBackup.Core.Transfer;

public sealed class TransferContext
{
    public required TargetDefinition Target { get; init; }

    public required string SourceDirectory { get; init; }

    public bool DryRun { get; init; }
}

public sealed class TransferResult
{
    public bool Succeeded { get; init; }

    public string Message { get; init; } = string.Empty;
}

public interface ITransferBackend
{
    DestinationType SupportedType { get; }

    Task<TransferResult> TransferAsync(TransferContext context, CancellationToken cancellationToken = default);

    Task<TransferResult> TestConnectionAsync(TargetDefinition target, CancellationToken cancellationToken = default);
}