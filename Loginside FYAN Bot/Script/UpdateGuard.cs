using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using static Loginside_FYAN_Bot.Properties.Resources;

namespace Loginside_FYAN_Bot.Script
{
    /// <summary>
    /// Safe update check: compares versions, limits waiting on the network and checks the installer's SHA-256.
    /// </summary>
    internal static class UpdateGuard
    {
        /// <summary>
        /// Network timeout for the update check, in milliseconds.
        /// </summary>
        internal const int UPD_TIMEOUT_MS = 10000;

        /// <summary>
        /// A newer version found on the update server.
        /// </summary>
        internal sealed class UpdateInfo
        {
            internal Version NewVersion { get; set; }
            internal Uri Url { get; set; }
            internal string Sha256 { get; set; }
        }

        /// <summary>
        /// WebClient whose requests give up after UPD_TIMEOUT_MS.
        /// </summary>
        private sealed class TimedWebClient : WebClient
        {
            protected override WebRequest GetWebRequest(Uri address)
            {
                var req = base.GetWebRequest(address);
                req.Timeout = UPD_TIMEOUT_MS;
                if (req is HttpWebRequest http)
                {
                    http.ReadWriteTimeout = UPD_TIMEOUT_MS;
                }
                return req;
            }
        }

        /// <summary>
        /// Look for a newer version. Any network or format problem means no update.
        /// </summary>
        /// <param name="info">The update, when one is found.</param>
        /// <returns>True when a newer, well-formed update is available.</returns>
        internal static bool TryGetUpdate(out UpdateInfo info)
        {
            info = null;
            try
            {
                var current = ParseVer(app_ver);
                if (current is null)
                {
                    return false;
                }
                using var wc = new TimedWebClient();
                var remote = ParseVer(wc.DownloadString(link_ver));
                if (remote is null || remote <= current)
                {
                    return false;
                }
                if (!Uri.TryCreate(wc.DownloadString(link_app).Trim(), UriKind.Absolute, out var url) || !IsTrustedMsiUrl(url))
                {
                    return false;
                }
                var sha = wc.DownloadString(link_ver.Replace("/ver/", "/sha/")).Trim().ToLowerInvariant();
                if (!IsSha256(sha))
                {
                    return false;
                }
                info = new UpdateInfo { NewVersion = remote, Url = url, Sha256 = sha };
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Check a downloaded file against its expected SHA-256.
        /// </summary>
        /// <param name="path">File path.</param>
        /// <param name="expected">Expected SHA-256, hex.</param>
        /// <returns>True when the file exists and matches.</returns>
        internal static bool IsFileSha256(string path, string expected)
        {
            try
            {
                using var fs = File.OpenRead(path);
                using var hasher = SHA256.Create();
                var actual = BitConverter.ToString(hasher.ComputeHash(fs)).Replace("-", "");
                return string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Parse a version like 22.11.24; missing parts count as 0.
        private static Version ParseVer(string text)
            => text is not null && Version.TryParse(text.Trim(), out var v)
                ? new Version(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0))
                : null;

        // Only installers attached to a Tynab release on GitHub are accepted.
        private static bool IsTrustedMsiUrl(Uri url)
            => url.Scheme == Uri.UriSchemeHttps
            && string.Equals(url.Host, "github.com", StringComparison.OrdinalIgnoreCase)
            && url.AbsolutePath.StartsWith("/Tynab/", StringComparison.Ordinal)
            && url.AbsolutePath.Contains("/releases/download/")
            && url.AbsolutePath.EndsWith(".msi", StringComparison.OrdinalIgnoreCase);

        // True for 64 hex characters.
        private static bool IsSha256(string text)
        {
            if (text.Length != 64)
            {
                return false;
            }
            foreach (var c in text)
            {
                if (!Uri.IsHexDigit(c))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
