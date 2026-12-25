using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Desktop.Secrets;

/// <summary>
/// Keeps secrets in the person's own Windows Credential Manager, as generic credentials that stay
/// on this machine. Windows protects them with the person's sign-in; the app never writes a
/// secret anywhere else. Each copy of a secret's bytes the app makes is zeroed once used.
/// </summary>
/// <remarks>
/// It calls advapi32 itself because .NET has no managed API for Credential Manager: Microsoft's own
/// Git Credential Manager makes these same calls. CodeQL's advice to use managed code instead
/// (cs/call-to-unmanaged-code) has nothing to point to here; the calls are kept to these four,
/// loaded only from System32.
/// </remarks>
internal sealed partial class WindowsCredentialStore : ISecretStore
{
    private const uint Generic = 1;
    private const uint LocalMachine = 2;
    private const int NotFound = 1168;

    // A change is read again from 250 ms after it: every read was right from 75 ms on the slowest
    // machine measured. A turn takes a few milliseconds, or a second at most while another tool
    // tries again, so the app, which waits on a click, goes on without one after three.
    private static readonly TimeSpan Settling = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan TurnWait = TimeSpan.FromSeconds(3);

    /// <summary>The store the app uses: each change read back once Windows has settled, and made again when it isn't there, in the turn the ldo tools share.</summary>
    /// <returns>The store.</returns>
    public static ISecretStore Checked() => new CheckedSecretStore(new WindowsCredentialStore(), () => Thread.Sleep(Settling), () => KeychainTurn.Take(KeychainTurn.Shared, TurnWait));

    /// <inheritdoc />
    /// <exception cref="ConfigException">The credential store could not be read.</exception>
    public string? Read(string name)
    {
        if (!CredRead(name, Generic, 0, out IntPtr found))
        {
            int error = Marshal.GetLastPInvokeError();
            return error == NotFound ? null : throw Failed(error);
        }

        try
        {
            Credential credential = Marshal.PtrToStructure<Credential>(found);
            if (credential.CredentialBlobSize == 0 || credential.CredentialBlob == IntPtr.Zero)
            {
                return null;
            }

            byte[] blob = new byte[credential.CredentialBlobSize];
            Marshal.Copy(credential.CredentialBlob, blob, 0, blob.Length);
            try
            {
                return Encoding.UTF8.GetString(blob);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(blob);
            }
        }
        finally
        {
            CredFree(found);
        }
    }

    /// <inheritdoc />
    /// <exception cref="ConfigException">The credential store would not keep it.</exception>
    public void Write(string name, string account, string secret)
    {
        byte[] blob = Encoding.UTF8.GetBytes(secret);
        IntPtr target = Marshal.StringToCoTaskMemUni(name);
        IntPtr user = Marshal.StringToCoTaskMemUni(account);
        IntPtr data = Marshal.AllocCoTaskMem(Math.Max(blob.Length, 1));
        try
        {
            Marshal.Copy(blob, 0, data, blob.Length);
            Credential credential = new()
            {
                Type = Generic,
                TargetName = target,
                UserName = user,
                CredentialBlob = data,
                CredentialBlobSize = (uint)blob.Length,
                Persist = LocalMachine,
            };
            if (!CredWrite(in credential, 0))
            {
                throw Failed(Marshal.GetLastPInvokeError());
            }
        }
        finally
        {
            Marshal.Copy(new byte[blob.Length], 0, data, blob.Length);
            CryptographicOperations.ZeroMemory(blob);
            Marshal.FreeCoTaskMem(data);
            Marshal.FreeCoTaskMem(user);
            Marshal.FreeCoTaskMem(target);
        }
    }

    /// <inheritdoc />
    /// <exception cref="ConfigException">The credential store would not forget it.</exception>
    public void Delete(string name)
    {
        if (!CredDelete(name, Generic, 0) && Marshal.GetLastPInvokeError() is var error and not NotFound)
        {
            throw Failed(error);
        }
    }

    private static ConfigException Failed(int error) => new(
        CoreTexts.SecretsFailed.With(new TextValue("problem", new Win32Exception(error).Message)),
        CoreTexts.SecretsFailedHint.With());

    [LibraryImport("advapi32.dll", EntryPoint = "CredReadW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CredRead(string target, uint type, uint flags, out IntPtr credential);

    [LibraryImport("advapi32.dll", EntryPoint = "CredWriteW", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CredWrite(in Credential credential, uint flags);

    [LibraryImport("advapi32.dll", EntryPoint = "CredDeleteW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CredDelete(string target, uint type, uint flags);

    [LibraryImport("advapi32.dll", EntryPoint = "CredFree")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial void CredFree(IntPtr buffer);

    // CREDENTIALW, field for field. Every field is blittable, so it passes as it is.
    [StructLayout(LayoutKind.Sequential)]
    private struct Credential
    {
        public uint Flags;
        public uint Type;
        public IntPtr TargetName;
        public IntPtr Comment;
        public uint LastWrittenLow;
        public uint LastWrittenHigh;
        public uint CredentialBlobSize;
        public IntPtr CredentialBlob;
        public uint Persist;
        public uint AttributeCount;
        public IntPtr Attributes;
        public IntPtr TargetAlias;
        public IntPtr UserName;
    }
}
