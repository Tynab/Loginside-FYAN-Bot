using Loginside_FYAN_Bot_Shared;
using System;
using System.Configuration;
using static Loginside_FYAN_Bot_GUI.Script.Common;
using static Loginside_FYAN_Bot_GUI.Script.Constant;
using static System.Configuration.ConfigurationManager;
using static System.IO.File;

namespace Loginside_FYAN_Bot_GUI.Script;

internal class AppConfig
{
    #region Methods
    // Open the service config fresh on every call, so a change the service saved is never overwritten by a stale copy
    private Configuration Open() => OpenMappedExeConfiguration(new ExeConfigurationFileMap
    {
        ExeConfigFilename = CONFIG_ADR
    }, ConfigurationUserLevel.None);

    /// <summary>
    /// Get value from app config.
    /// </summary>
    /// <param name="key">Key.</param>
    /// <returns>Value as string.</returns>
    internal string Getter(string key) => Exists(CONFIG_ADR) ? Open()?.AppSettings?.Settings[key]?.Value : null;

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
            SecretStore.RestrictAcl(CONFIG_ADR);
            return true;
        }
        catch (Exception ex)
        {
            _ = MsgEFree(ex?.Message);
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
        catch
        {
            // encrypted on another machine or damaged: the user enters it again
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
