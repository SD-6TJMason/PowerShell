using System.Runtime.InteropServices;
using System.Text;

namespace VmWorkstationBackup.Core.Credentials;

/// <summary>
/// Windows Credential Manager backing store for cred:// aliases.
/// </summary>
public sealed class WindowsCredentialManagerStore : ICredentialStore
{
    private const string TargetPrefix = "VmBackup:";

    public bool TryGetSecret(string secretStoreKey, out string secret)
    {
        secret = string.Empty;
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        var target = ToTargetName(secretStoreKey);
        if (!CredRead(target, CRED_TYPE_GENERIC, 0, out var credentialPtr) || credentialPtr == IntPtr.Zero)
        {
            return false;
        }

        try
        {
            var credential = Marshal.PtrToStructure<CREDENTIAL>(credentialPtr);
            if (credential.CredentialBlobSize <= 0 || credential.CredentialBlob == IntPtr.Zero)
            {
                return false;
            }

            var bytes = new byte[credential.CredentialBlobSize];
            Marshal.Copy(credential.CredentialBlob, bytes, 0, bytes.Length);
            secret = Encoding.UTF8.GetString(bytes);
            return true;
        }
        finally
        {
            CredFree(credentialPtr);
        }
    }

    public void SetSecret(string secretStoreKey, string secret)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows Credential Manager is only available on Windows.");
        }

        var target = ToTargetName(secretStoreKey);
        var blob = Encoding.UTF8.GetBytes(secret);
        var credential = new CREDENTIAL
        {
            Type = CRED_TYPE_GENERIC,
            TargetName = target,
            UserName = CredentialKeyFormatter.AliasFromStoreKey(secretStoreKey),
            CredentialBlobSize = (uint)blob.Length,
            CredentialBlob = Marshal.AllocCoTaskMem(blob.Length),
            Persist = CRED_PERSIST_LOCAL_MACHINE,
            AttributeCount = 0,
            Comment = "VmWorkstation Backup secret alias"
        };

        Marshal.Copy(blob, 0, credential.CredentialBlob, blob.Length);
        try
        {
            if (!CredWrite(ref credential, 0))
            {
                throw new InvalidOperationException($"Failed to write credential for {secretStoreKey} (win32 {Marshal.GetLastWin32Error()}).");
            }
        }
        finally
        {
            Marshal.FreeCoTaskMem(credential.CredentialBlob);
        }
    }

    public void DeleteSecret(string secretStoreKey)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        CredDelete(ToTargetName(secretStoreKey), CRED_TYPE_GENERIC, 0);
    }

    public bool SecretExists(string secretStoreKey) => TryGetSecret(secretStoreKey, out _);

    private static string ToTargetName(string secretStoreKey) =>
        TargetPrefix + CredentialKeyFormatter.AliasFromStoreKey(secretStoreKey);

    private const uint CRED_TYPE_GENERIC = 1;
    private const uint CRED_PERSIST_LOCAL_MACHINE = 2;

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CredRead(string target, uint type, uint reservedFlag, out IntPtr credentialPtr);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CredWrite([In] ref CREDENTIAL userCredential, uint flags);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CredDelete(string target, uint type, uint flags);

    [DllImport("advapi32.dll")]
    private static extern void CredFree(IntPtr buffer);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct CREDENTIAL
    {
        public uint Flags;
        public uint Type;
        public string TargetName;
        public string Comment;
        public long LastWritten;
        public uint CredentialBlobSize;
        public IntPtr CredentialBlob;
        public uint Persist;
        public uint AttributeCount;
        public IntPtr Attributes;
        public string TargetAlias;
        public string UserName;
    }
}