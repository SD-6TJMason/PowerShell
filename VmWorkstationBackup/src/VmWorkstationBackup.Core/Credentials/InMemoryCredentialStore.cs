namespace VmWorkstationBackup.Core.Credentials;

/// <summary>
/// Non-Windows and unit-test credential store (never write secrets to disk).
/// </summary>
public sealed class InMemoryCredentialStore : ICredentialStore
{
    private readonly Dictionary<string, string> _secrets = new(StringComparer.OrdinalIgnoreCase);

    public bool TryGetSecret(string secretStoreKey, out string secret) =>
        _secrets.TryGetValue(secretStoreKey, out secret!);

    public void SetSecret(string secretStoreKey, string secret) =>
        _secrets[secretStoreKey] = secret;

    public void DeleteSecret(string secretStoreKey) =>
        _secrets.Remove(secretStoreKey);

    public bool SecretExists(string secretStoreKey) =>
        _secrets.ContainsKey(secretStoreKey);
}