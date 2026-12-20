using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using static Loginside_FYAN_Bot_Service.Properties.Resources;
using static Loginside_FYAN_Bot_Service.Script.Common;
using static Loginside_FYAN_Bot_Service.Script.Constant;
using static OpenQA.Selenium.By;
using static System.Threading.Thread;

namespace Loginside_FYAN_Bot_Service.Script.Model;

internal class FyanBot
{
    #region Fields
    private readonly Logger _logger = new();
    private readonly AppConfig _appConfig = new();
    #endregion

    #region Porperties
    internal string Name { get; } = BOT_NAME;
    internal bool IsCheckIn { get; set; } = true;
    #endregion

    #region Methods
    /// <summary>
    /// Bot check in/out: try one browser at a time and stop at the first success,
    /// so the site sees one login and one check in/out, not one per browser.
    /// </summary>
    /// <returns>Is success.</returns>
    internal bool BotChk()
    {
        foreach (var bot in new ShdwBot[]
        {
            new GcBot(this),
            new FfBot(this),
            new MeBot(this),
            new IeBot(this),
            new CbBot(this)
        })
        {
            if (bot.ShdwBotChk())
            {
                return true;
            }
        }
        _logger?.WrInfo(Name, IsCheckIn ? "Check in failed on every browser!" : "Check out failed on every browser!");
        return false;
    }

    /// <summary>
    /// Bot change password: try one browser at a time and stop at the first success.
    /// </summary>
    /// <returns>Is success.</returns>
    internal bool BotPwd()
    {
        foreach (var bot in new ShdwBot[]
        {
            new GcBot(),
            new FfBot(),
            new MeBot(),
            new IeBot(),
            new CbBot()
        })
        {
            if (bot.ShdwBotPwd())
            {
                // the site now uses the preventive password: swap both in config
                var pwdOld = _appConfig?.GetSecret(pwd_ins);
                var pwdNew = _appConfig?.GetSecret(pwd_prev);
                if (_appConfig?.SetSecret(pwd_ins, pwdNew) != true || _appConfig?.SetSecret(pwd_prev, pwdOld) != true)
                {
                    _logger?.WrInfo(Name, "Password changed on the site, but the config could not be saved! The current password is the one set as preventive password. Set it again on the GUI.");
                }
                return true;
            }
        }
        _logger?.WrInfo(Name, "Password change failed on every browser!");
        return false;
    }

    // Shadow login
    private void ShdwLogin(string shdwName, IWebDriver drv, WebDriverWait webDrWait, AccountInside acctIns)
    {
        // access link
        drv?.Manage()?.Window?.Maximize();
        drv?.Navigate()?.GoToUrl(link_ins);
        Sleep(TIME_OUT);
        // enter Id
        webDrWait?.Until(e => e?.FindElement(Id(id_inp_id)))?.SendKeys(acctIns?.Id);
        Sleep(DELAY);
        // enter password
        webDrWait?.Until(e => e?.FindElement(Id(id_inp_pwd)))?.SendKeys(acctIns?.Pwd);
        Sleep(DELAY);
        // enter OTP
        webDrWait?.Until(e => e?.FindElement(Id(id_inp_otp)))?.SendKeys(GetOtp(acctIns?.SecKey));
        Sleep(DELAY);
        // login
        webDrWait?.Until(e => e?.FindElement(Id(id_btn_login)))?.Click();
        _logger?.WrInfo(shdwName, "Logged!");
        Sleep(TIME_OUT);
    }

    /// <summary>
    /// Shadow check in/out.
    /// </summary>
    /// <param name="shdwName"></param>
    /// <param name="drv"></param>
    /// <param name="acctIns"></param>
    protected void ShdwChkIO(string shdwName, IWebDriver drv, AccountInside acctIns)
    {
        var webElem = new WebDriverWait(drv, WAIT_SPAN);
        ShdwLogin(shdwName, drv, webElem, acctIns);
        // check click
        (IsCheckIn ? webElem?.Until(e => e?.FindElement(Id(id_btn_chkin))) : webElem?.Until(e => e?.FindElement(Id(id_btn_chkout))))?.Click();
        _logger?.WrInfo(shdwName, IsCheckIn ? "Checked in!" : "Checked out!");
        Sleep(DELAY);
    }

    /// <summary>
    /// Shadow change password.
    /// </summary>
    /// <param name="shdwName"></param>
    /// <param name="drv"></param>
    /// <param name="acctIns"></param>
    protected void ShdwChgPwd(string shdwName, IWebDriver drv, AccountInside acctIns)
    {
        var webElem = new WebDriverWait(drv, WAIT_SPAN);
        ShdwLogin(shdwName, drv, webElem, acctIns);
        // forward
        drv?.Navigate()?.GoToUrl(link_ins_chg_pwd);
        // enter old password
        webElem?.Until(e => e?.FindElement(Id(id_old_pwd)))?.SendKeys(acctIns?.Pwd);
        Sleep(DELAY);
        // enter new password
        webElem?.Until(e => e?.FindElement(Id(id_new_pwd)))?.SendKeys(acctIns?.PwdPrev);
        Sleep(DELAY);
        // enter confirm password
        webElem?.Until(e => e?.FindElement(Id(id_cfm_pwd)))?.SendKeys(acctIns?.PwdPrev);
        Sleep(DELAY);
        // change password
        webElem?.Until(e => e?.FindElement(Id(id_btn_chg_pwd)))?.Click();
        _logger?.WrInfo(shdwName, "Password changed!");
        Sleep(TIME_OUT);
    }
    #endregion
}
