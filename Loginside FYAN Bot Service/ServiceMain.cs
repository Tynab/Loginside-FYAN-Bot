using Loginside_FYAN_Bot_Service.Script;
using Loginside_FYAN_Bot_Service.Script.Model;
using System;
using System.ServiceProcess;
using System.Threading;
using static Loginside_FYAN_Bot_Service.Properties.Resources;
using static Loginside_FYAN_Bot_Service.Script.Common;
using static Loginside_FYAN_Bot_Service.Script.Constant;
using static System.DateTime;
using static System.DayOfWeek;
using Timer = System.Timers.Timer;

namespace Loginside_FYAN_Bot_Service;

public partial class ServiceMain : ServiceBase
{
    #region Fields
    private readonly Logger _logger = new();
    // kept in a field so it is not garbage collected, and stopped in OnStop
    private readonly Timer _tmr = new(TMR_INTVL);
    // 1 while a job runs, so timer ticks never overlap
    private int _isBusy = 0;
    #endregion

    #region Constructors
    public ServiceMain() => InitializeComponent();
    #endregion

    #region Overridden
    protected override void OnStart(string[] args)
    {
        _logger?.WrInfo(BOT_NAME, "Started!");
        _tmr.Elapsed += (_, _) => OnTmrBotEvent();
        _tmr.Start();
    }

    protected override void OnStop()
    {
        _tmr.Stop();
        _tmr.Dispose();
        _logger?.WrInfo(BOT_NAME, "Stopped!");
    }
    #endregion

    #region Events
    // On timer bot
    private void OnTmrBotEvent()
    {
        // skip this tick while the previous job is still running
        if (Interlocked.Exchange(ref _isBusy, 1) == 1)
        {
            return;
        }
        try
        {
            // clean up drivers left by an earlier job (no job is running now)
            KillPrcs(cr_prcs);
            KillPrcs(ge_prcs);
            KillPrcs(ie_prcs);
            KillPrcs(ME_PRCS);
            var cfg = new AppConfig();
            var now = Now;
            var today = now.ToString("yyyy-MM-dd");
            // for time
            if (now.DayOfWeek != Sunday)
            {
                if (IsDue(now, cfg.Getter(tmr_in)) && cfg.Getter(LAST_CHK_IN) != today)
                {
                    // mark first, so a restart during the job does not repeat it
                    _ = cfg.Setter(LAST_CHK_IN, today);
                    new FyanBot
                    {
                        IsCheckIn = true
                    }.BotChk();
                }
                else if (IsDue(now, cfg.Getter(tmr_out)) && cfg.Getter(LAST_CHK_OUT) != today)
                {
                    _ = cfg.Setter(LAST_CHK_OUT, today);
                    new FyanBot
                    {
                        IsCheckIn = false
                    }.BotChk();
                }
            }
            // for date: at most one attempt per month, also across service restarts
            var month = now.ToString("yyyy-MM");
            if (now.Day == MinDayPrs(cfg.Getter(day_chg_pwd)) && cfg.Getter(LAST_CHG_PWD) != month)
            {
                if (cfg.Setter(LAST_CHG_PWD, month))
                {
                    _ = new FyanBot().BotPwd();
                }
                else
                {
                    _logger?.WrInfo(BOT_NAME, "Password change skipped: config can't be saved!");
                }
            }
        }
        catch (Exception ex)
        {
            // System.Timers.Timer hides exceptions, so log them here
            _logger?.WrErr($"{BOT_NAME} error", ex);
        }
        finally
        {
            _ = Interlocked.Exchange(ref _isBusy, 0);
        }
    }
    #endregion

    #region Methods
    // Is the set time (HH:mm) reached within the run window
    private static bool IsDue(DateTime now, string hhmm)
    {
        var parts = hhmm?.Split(':');
        if (parts?.Length != 2 || !int.TryParse(parts[0], out var hour) || !int.TryParse(parts[1], out var min) || hour is < 0 or > 23 || min is < 0 or > 59)
        {
            return false;
        }
        var set = now.Date.AddHours(hour).AddMinutes(min);
        return now >= set && now < set.AddMinutes(RUN_WINDOW_MIN);
    }
    #endregion
}
