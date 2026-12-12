namespace VmWorkstationBackup.Core.Credentials;

/// <summary>
/// Resolves cred:// alias keys to secret material at run time. Secrets are never persisted by callers.
/// </summary>
public interface ICredentialStore
{
    bool TryGetSecret(string secretStoreKey, out string secret);

    void SetSecret(string secretStoreKey, string secret);

    void DeleteSecret(string secretStoreKey);

    bool SecretExists(string secretStoreKey);
}

public static class CredentialKeyFormatter
{
    public const string Prefix = "cred://";

    public static string ToStoreKey(string alias) =>
        alias.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)
            ? alias
            : Prefix + alias;

    public static string AliasFromStoreKey(string storeKey)
    {
        if (storeKey.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
        {
            return storeKey[Prefix.Length..];
        }

        return storeKey;
    }
}