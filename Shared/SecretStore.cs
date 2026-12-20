using System;
using System.IO;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using static System.Security.AccessControl.AccessControlType;
using static System.Security.AccessControl.FileSystemRights;
using static System.Security.Cryptography.DataProtectionScope;
using static System.Security.Principal.WellKnownSidType;

namespace Loginside_FYAN_Bot_Shared;

/// <summary>
/// Protect secrets (password, OTP secret key) stored in the service config.
/// Shared by the GUI and the service, which run as different accounts on the same machine.
/// </summary>
internal static class SecretStore
{
    #region Fields
    private const string PREFIX = "dpapi:";
    private static readonly byte[] ENTROPY = Encoding.UTF8.GetBytes("Loginside FYAN Bot");
    #endregion

    #region Methods
    /// <summary>
    /// Encrypt a secret with DPAPI (machine scope).
    /// </summary>
    /// <param name="plain">Plain text.</param>
    /// <returns>Protected text with prefix.</returns>
    internal static string Protect(string plain) => string.IsNullOrEmpty(plain) ? plain : PREFIX + Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(plain), ENTROPY, LocalMachine));

    /// <summary>
    /// Decrypt a secret. Values saved by older versions (no prefix) are returned as they are.
    /// </summary>
    /// <param name="stored">Stored text.</param>
    /// <returns>Plain text.</returns>
    internal static string Unprotect(string stored) => string.IsNullOrEmpty(stored) || !stored.StartsWith(PREFIX, StringComparison.Ordinal)
        ? stored
        : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(stored.Substring(PREFIX.Length)), ENTROPY, LocalMachine));

    /// <summary>
    /// Allow only SYSTEM and Administrators to read or change the file.
    /// </summary>
    /// <param name="path">File path.</param>
    internal static void RestrictAcl(string path)
    {
        if (!File.Exists(path))
        {
            return;
        }
        var sec = new FileSecurity();
        sec.SetAccessRuleProtection(true, false);
        sec.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(LocalSystemSid, null), FullControl, Allow));
        sec.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(BuiltinAdministratorsSid, null), FullControl, Allow));
        File.SetAccessControl(path, sec);
    }
    #endregion
}
