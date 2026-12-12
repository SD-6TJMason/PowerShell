using VmWorkstationBackup.Core.Config.Models;

namespace VmWorkstationBackup.Core.Transfer;

public sealed class TransferBackendRegistry
{
    private readonly IReadOnlyDictionary<DestinationType, ITransferBackend> _backends;

    public TransferBackendRegistry(IEnumerable<ITransferBackend>? backends = null)
    {
        backends ??= CreateDefaultBackends();
        _backends = backends.ToDictionary(b => b.SupportedType);
    }

    public ITransferBackend Resolve(DestinationType type)
    {
        if (_backends.TryGetValue(type, out var backend))
        {
            return backend;
        }

        throw new NotSupportedException($"No transfer backend registered for {type}.");
    }

    public static IEnumerable<ITransferBackend> CreateDefaultBackends() => new ITransferBackend[]
    {
        new PlaceholderTransferBackend(DestinationType.Local, "local disk"),
        new PlaceholderTransferBackend(DestinationType.Smb, "SMB/UNC"),
        new PlaceholderTransferBackend(DestinationType.S3, "S3-compatible"),
        new PlaceholderTransferBackend(DestinationType.WebDav, "WebDAV"),
        new PlaceholderTransferBackend(DestinationType.Ftp, "FTP"),
        new PlaceholderTransferBackend(DestinationType.Sftp, "SFTP"),
        new PlaceholderTransferBackend(DestinationType.Rest, "REST API"),
        new PlaceholderTransferBackend(DestinationType.RcloneRemote, "rclone remote")
    };
}