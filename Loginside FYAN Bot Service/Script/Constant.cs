using System;
using static System.AppDomain;
using static System.Environment;
using static System.TimeSpan;

namespace Loginside_FYAN_Bot_Service.Script;

internal static class Constant
{
    // path
    internal const string BOT_NAME = "Fyan Bot";
    internal static readonly string BRV_ADR = $@"{ExpandEnvironmentVariables("%ProgramW6432%")}\BraveSoftware\Brave-Browser\Application\brave.exe";
    internal static readonly string LOG_PATH = $@"{CurrentDomain.BaseDirectory}\log";
    internal static readonly string CR_DRV_ADR = $@"{CurrentDomain.BaseDirectory}\chromedriver.exe";

    // other
    internal const int LMT_ATK = 3;
    internal const int DFLT_DAY = 15;
    internal const int DELAY = 300;
    internal const int TIME_OUT = 3000;
    internal const int TIME_WAIT = 10;
    internal const int TMR_INTVL = 60000;
    internal const int TMR_INTVL_DFLT = 100;
    internal const string ENV_VAR_WEB_DRV_CR = "webdriver.chrome.driver";
    internal const string ME_PRCS = "msedgedriver";
    // a job may start up to this many minutes after its set time (timer drift, a previous job still running)
    internal const int RUN_WINDOW_MIN = 15;

    // config keys written by the service
    internal const string LAST_CHK_IN = "Last_Chk_In";
    internal const string LAST_CHK_OUT = "Last_Chk_Out";
    internal const string LAST_CHG_PWD = "Last_Chg_Pwd";
    internal static readonly TimeSpan WAIT_SPAN = FromSeconds(TIME_WAIT);
}
