namespace VmWorkstationBackup.Core.Credentials;

public static partial class CredentialStoreFactory
{
    private static partial ICredentialStore CreatePlatformStore() => new WindowsCredentialManagerStore();
}