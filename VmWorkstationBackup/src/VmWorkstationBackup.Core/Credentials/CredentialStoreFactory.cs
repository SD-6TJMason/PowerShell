namespace VmWorkstationBackup.Core.Credentials;

public static partial class CredentialStoreFactory
{
    public static ICredentialStore CreateDefault() => CreatePlatformStore();

    private static partial ICredentialStore CreatePlatformStore();
}