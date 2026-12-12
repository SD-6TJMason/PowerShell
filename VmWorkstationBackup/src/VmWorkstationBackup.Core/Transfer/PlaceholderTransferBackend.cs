using VmWorkstationBackup.Core.Config.Models;

namespace VmWorkstationBackup.Core.Transfer;

/// <summary>
/// Shared placeholder for backends pending restic/rclone integration.
/// </summary>
public sealed class PlaceholderTransferBackend : ITransferBackend
{
    private readonly DestinationType _type;
    private readonly string _label;

    public PlaceholderTransferBackend(DestinationType type, string label)
    {
        _type = type;
        _label = label;
    }

    public DestinationType SupportedType => _type;

    public Task<TransferResult> TransferAsync(TransferContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(new TransferResult
        {
            Succeeded = context.DryRun,
            Message = context.DryRun
                ? $"[stub] Dry-run connectivity placeholder for {_label}."
                : $"[todo] Implement {_label} transfer."
        });

    public Task<TransferResult> TestConnectionAsync(TargetDefinition target, CancellationToken cancellationToken = default) =>
        Task.FromResult(new TransferResult
        {
            Succeeded = false,
            Message = $"[stub] Test connection for {_label} not yet implemented."
        });
}