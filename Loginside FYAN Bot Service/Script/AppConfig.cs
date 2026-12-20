using Loginside_FYAN_Bot_Shared;
using System;
using System.Configuration;
using static System.Configuration.ConfigurationManager;
using static System.Reflection.Assembly;

namespace Loginside_FYAN_Bot_Service.Script;

internal class AppConfig
{
    #region Fields
    private readonly Logger _logger = new();
    private readonly string _exePath = GetExecutingAssembly()?.Location;
    #endregion

    #region Methods
    // Open config fresh on every call, so changes saved by another instance (GUI, other bot) are never overwritten by a stale copy
    private Configuration Open() => OpenExeConfiguration(_exePath);

    /// <summary>
    /// Get value from app config.
    /// </summary>
    /// <param name="key">Key.</param>
    /// <returns>Value as string.</returns>
    internal string Getter(string key)
    {
        try
        {
            return Open()?.AppSettings?.Settings[key]?.Value;
        }
        catch (Exception ex)
        {
            _logger?.WrErr("Config read error", ex);
            return null;
        }
    }

    /// <summary>
    /// Set value to app config.
    /// </summary>
    /// <typeparam name="T">Datatype.</typeparam>
    /// <param name="key">Key.</param>
    /// <param name="value">Value.</param>
    /// <returns>Is success.</returns>
    internal bool Setter<T>(string key, T value)
    {
        try
        {
            var cfg = Open();
            var settings = cfg.AppSettings.Settings;
            if (settings[key] is null)
            {
                settings.Add(key, value?.ToString());
            }
            else
            {
                settings[key].Value = value?.ToString();
            }
            cfg.Save();
            SecretStore.RestrictAcl(cfg.FilePath);
            return true;
        }
        catch (Exception ex)
        {
            _logger?.WrErr($"Config save error ({key})", ex);
            return false;
        }
    }

    /// <summary>
    /// Get secret (password, secret key) from app config.
    /// </summary>
    /// <param name="key">Key.</param>
    /// <returns>Plain secret, or null when it can't be read.</returns>
    internal string GetSecret(string key)
    {
        try
        {
            return SecretStore.Unprotect(Getter(key));
        }
        catch (Exception ex)
        {
            _logger?.WrErr($"Config secret read error ({key})", ex);
            return null;
        }
    }

    /// <summary>
    /// Set secret (password, secret key) to app config, encrypted.
    /// </summary>
    /// <param name="key">Key.</param>
    /// <param name="value">Plain secret.</param>
    /// <returns>Is success.</returns>
    internal bool SetSecret(string key, string value) => Setter(key, SecretStore.Protect(value));
    #endregion
}
