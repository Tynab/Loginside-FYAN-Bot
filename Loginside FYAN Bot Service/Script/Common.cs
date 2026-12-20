using OtpNet;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using static Loginside_FYAN_Bot_Service.Script.Constant;
using static OtpNet.Base32Encoding;
using static System.Diagnostics.Process;
using static System.Threading.Thread;

namespace Loginside_FYAN_Bot_Service.Script;

internal static class Common
{
    #region OTP
    /// <summary>
    /// Get OTP.
    /// </summary>
    /// <param name="secKey">Secret key.</param>
    /// <returns>OTP.</returns>
    internal static string GetOtp(string secKey)
    {
        try
        {
            return new Totp(ToBytes(secKey))?.ComputeTotp();
        }
        catch (Exception ex)
        {
            new Logger()?.WrErr("Getter OTP error", ex);
            return string.Empty;
        }
    }
    #endregion

    #region Text
    /// <summary>
    /// Has values.
    /// </summary>
    /// <param name="ss">String params.</param>
    /// <returns>Params has value.</returns>
    internal static bool HasVals(params string[] ss) => ss.All(s => !string.IsNullOrWhiteSpace(s));
    #endregion

    #region Numeric
    /// <summary>
    /// Parse to min day.
    /// </summary>
    /// <param name="s">String</param>
    /// <returns>Valid hour.</returns>
    internal static int MinDayPrs(string s)
    {
        _ = int.TryParse(s, out var rslt);
        return rslt is >= 1 and <= 28 ? rslt : DFLT_DAY;
    }
    #endregion

    #region Other
    /// <summary>
    /// Kill process.
    /// </summary>
    /// <param name="name">Process name.</param>
    internal static void KillPrcs(string name)
    {
        // normal close
        foreach (var proc in GetProcessesByName(name))
        {
            if (!proc.CloseMainWindow())
            {
                Sleep(TMR_INTVL_DFLT);
                TryKill(proc);
            }
        }
        Sleep(TMR_INTVL_DFLT * 10);
        // kill
        foreach (var proc in GetProcessesByName(name))
        {
            Sleep(TMR_INTVL_DFLT);
            TryKill(proc);
        }
    }

    // Kill a process that may already have exited
    private static void TryKill(Process proc)
    {
        try
        {
            proc?.Kill();
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
        {
            // already exited or access denied: nothing to clean up
        }
    }
    #endregion
}
