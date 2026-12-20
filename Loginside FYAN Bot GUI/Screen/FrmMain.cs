using Loginside_FYAN_Bot_GUI.Script;
using System;
using System.Windows.Forms;
using YANF.Control;
using YANF.Script;
using static AnimatorNS.AnimationType;
using static Loginside_FYAN_Bot_GUI.Properties.Resources;
using static Loginside_FYAN_Bot_GUI.Properties.Settings;
using static Loginside_FYAN_Bot_GUI.Script.Common;
using static Loginside_FYAN_Bot_GUI.Script.Constant;
using static Loginside_FYAN_Bot_GUI.Script.Constant.ServSts;
using static System.Diagnostics.Process;
using static System.IO.File;
using static System.Math;
using static YANF.Script.YANEvent;

namespace Loginside_FYAN_Bot_GUI.Screen;

public partial class FrmMain : Form
{
    #region Fields
    private readonly AppConfig _appConfig = new();
    #endregion

    #region Constructors
    public FrmMain()
    {
        InitializeComponent();
        InitItems();
        OptEvt();
        OptDisp();
    }
    #endregion

    #region Events
    // frm shown
    private void FrmMain_Shown(object sender, EventArgs e)
    {
        // display effect
        pnlMain?.ShowAnimat(ScaleAndRotate, ANIMAT_SPD);
        pnlIn?.ShowAnimatAsync(VertSlide, ANIMAT_SPD);
        pnlOut?.ShowAnimatAsync(VertSlide, ANIMAT_SPD);
        btnCl?.ShowAnimatAsync(Rotate, ANIMAT_SPD);
        pnlIns?.ShowAnimatAsync(ScaleAndHorizSlide, ANIMAT_SPD);
        GetServSyncDisp();
        //sound
        SND_PRS?.Play();
        // is missing data
        if (!Exists(CONFIG_ADR))
        {
            _ = MsgEServNotFd();
            Close();
        }
    }

    // frm closed
    private void FrmMain_FormClosed(object sender, FormClosedEventArgs e)
    {
        pnlMain?.HideAnimat(Leaf, ANIMAT_SPD);
        _ = Start(BOT_ADR);
    }

    // btn Apply click
    private void BtnAdm_Click(object sender, EventArgs e)
    {
        // sound
        SND_NEXT?.Play();
        // check passwords first, so nothing is saved when one is invalid
        var sPwd = txtPwd?.String;
        if (!IsVldPwd(sPwd))
        {
            _ = MsgEPwdFail();
            txtPwd?.ResetText();
            txtPwd?.Select();
            return;
        }
        var sPwdPrev = txtPwdPrev?.String;
        if (!IsVldPwd(sPwdPrev))
        {
            _ = MsgEPwdFail();
            txtPwdPrev?.ResetText();
            txtPwdPrev?.Select();
            return;
        }
        // main
        var isScs = true;
        // set timer in
        var tmrIn = $"{nbInHour?.Value:00}:{nbInMin?.Value:00}";
        isScs = isScs && _appConfig.Setter(tmr_in, tmrIn);
        Default.Tmr_In = tmrIn;
        // set timer out
        var tmrOut = $"{nbOutHour?.Value:00}:{nbOutMin?.Value:00}";
        isScs = isScs && _appConfig.Setter(tmr_out, tmrOut);
        Default.Tmr_Out = tmrOut;
        // set id
        var sId = txtId?.String;
        if (sId.HasVal())
        {
            isScs = isScs && _appConfig.Setter(id_ins, sId);
            Default.Id_Ins = sId;
        }
        // set secret key (encrypted, only in the service config)
        var sSecKey = txtSecKey?.String;
        if (sSecKey.HasVal())
        {
            isScs = isScs && _appConfig.SetSecret(sec_key, sSecKey);
        }
        // set day changed
        var dayChgPwd = nbDayChgPwd?.Value.ToString();
        isScs = isScs && _appConfig.Setter(day_chg_pwd, dayChgPwd);
        Default.Day_Chg_Pwd = dayChgPwd;
        // set passwords (encrypted, only in the service config)
        isScs = isScs && _appConfig.SetSecret(pwd_ins, sPwd);
        isScs = isScs && _appConfig.SetSecret(pwd_prev, sPwdPrev);
        // remove plain copies kept by older versions in the user settings
        Default.Pwd_Ins = string.Empty;
        Default.Pwd_Prev = string.Empty;
        Default.Sec_Key = string.Empty;
        // apply
        isScs = isScs && RstServ(bot_name, TIME_OUT);
        if (isScs)
        {
            _ = MsgIDone();
        }
        GetServStsSyncBtn();
        Default.Save();
    }

    // btn Active click
    private void BtnAct_Click(object sender, EventArgs e)
    {
        // sound
        SND_NEXT?.Play();
        // check status for action
        var isScs = true;
        switch (GetServSts(bot_name))
        {
            case Started:
                {
                    isScs = StopServ(bot_name, TIME_OUT);
                    break;
                }
            case Stoped:
                {
                    isScs = StrtServ(bot_name, TIME_OUT);
                    break;
                }
        }
        // re-sync
        if (isScs)
        {
            _ = MsgIDone();
        }
        GetServStsSyncBtn();
    }

    // btn Close click
    private void BtnCl_Click(object sender, EventArgs e)
    {
        // action
        Close();
        // sound
        SND_NEXT?.PlaySync();
    }
    #endregion

    #region Methods
    // Option event
    private void OptEvt()
    {
        // move frm by pnl
        foreach (var pnl in this.GetAllObjs(typeof(Panel)))
        {
            pnl.MouseDown += MoveFrmMod_MouseDown;
            pnl.MouseMove += MoveFrm_MouseMove;
            pnl.MouseUp += MoveFrm_MouseUp;
        }
        // move frm by pnl
        foreach (var gradPnl in this.GetAllObjs(typeof(YANGradPnl)))
        {
            gradPnl.MouseDown += MoveFrmMod_MouseDown;
            gradPnl.MouseMove += MoveFrm_MouseMove;
            gradPnl.MouseUp += MoveFrm_MouseUp;
        }
        // move frm by lbl
        foreach (var lbl in this.GetAllObjs(typeof(Label)))
        {
            lbl.MouseDown += MoveFrmMod_MouseDown;
            lbl.MouseMove += MoveFrm_MouseMove;
            lbl.MouseUp += MoveFrm_MouseUp;
        }
        // txt password
        _txtPwd?.ForEach(x =>
        {
            x.KeyDown += TxtPwd_KeyDown;
            x.KeyUp += TxtPwd_KeyUp;
            x.StringChanged += TxtPwd_StringChanged;
        });
    }

    // Option display
    private void OptDisp()
    {
        nbInHour.Value = Max(GetHourConfig(tmr_in), GetHourConfigLocal(Default.Tmr_In));
        nbInMin.Value = Max(GetMinConfig(tmr_in), GetMinConfigLocal(Default.Tmr_In));
        nbOutHour.Value = Max(GetHourConfig(tmr_out), GetHourConfigLocal(Default.Tmr_Out));
        nbOutMin.Value = Max(GetMinConfig(tmr_out), GetMinConfigLocal(Default.Tmr_Out));
        txtId.String = _appConfig?.Getter(id_ins).Dflt4(Default.Id_Ins);
        txtPwd.String = _appConfig?.GetSecret(pwd_ins).Dflt4(Default.Pwd_Ins);
        txtSecKey.String = _appConfig?.GetSecret(sec_key).Dflt4(Default.Sec_Key);
        txtPwdPrev.String = _appConfig?.GetSecret(pwd_prev).Dflt4(Default.Pwd_Prev);
        var dayChgPwd = _appConfig?.Getter(day_chg_pwd).Dflt4(Default.Day_Chg_Pwd);
        nbDayChgPwd.Value = !dayChgPwd.HasVal() ? DFLT_DAY : dayChgPwd.IntPrs(DFLT_DAY);
        pnlMain?.Select();
    }

    // Get service sync display
    private void GetServSyncDisp()
    {
        if (GetServSts(bot_name) != NotFd)
        {
            GetServStsSyncBtn();
            // show btn apply
            if (!btnAdm.Visible)
            {
                btnAdm?.ShowAnimatAsync(VertBlind, ANIMAT_SPD);
            }
            // show btn active
            if (!btnAct.Visible)
            {
                btnAct?.ShowAnimatAsync(VertBlind, ANIMAT_SPD);
            }
        }
    }

    // Get service status sync button active
    private void GetServStsSyncBtn()
    {
        if (GetServSts(bot_name) == Started)
        {
            btnAct.Text = "Dừng Bot";
            btnAct.BackColor = CLR_ACT_STOP;
        }
        else
        {
            btnAct.Text = "Chạy Bot";
            btnAct.BackColor = CLR_ACT_STRT;
        }
    }

    // Get hour from config
    private decimal GetHourConfig(string key)
    {
        var val = _appConfig?.Getter(key);
        return val.HasVal() ? val.Split(':')[0].IntPrs(0) : 0;
    }

    // Get minute from config
    private decimal GetMinConfig(string key)
    {
        var val = _appConfig?.Getter(key);
        return val.HasVal() ? val.Split(':')[1].IntPrs(0) : 0;
    }

    // Get hour from config local
    private decimal GetHourConfigLocal(string val) => val.HasVal() ? val.Split(':')[0].IntPrs(0) : 0;

    // Get minute from config local
    private decimal GetMinConfigLocal(string val) => val.HasVal() ? val.Split(':')[1].IntPrs(0) : 0;
    #endregion
}
