using System;
using System.ComponentModel;
using System.Drawing;
using System.Net;
using System.Windows.Forms;
using YANF.Script;
using YANF.Script.Service;
using static Loginside_FYAN_Bot.Properties.Resources;
using static Loginside_FYAN_Bot.Script.Common;
using static Loginside_FYAN_Bot.Script.Constant;
using static System.Diagnostics.Process;
using static System.Drawing.Color;
using static System.Math;
using static System.Windows.Forms.Application;
using static System.Windows.Forms.FormStartPosition;
using static System.Windows.Forms.Keys;
using static System.Windows.Forms.MessageBoxButtons;
using static System.Windows.Forms.MessageBoxIcon;
using static YANF.Script.YANConstant;

namespace Loginside_FYAN_Bot.Screen;

internal class Manager : Form
{
    #region Fields
    private IYANDlvScrService _dlvScrService;
    private readonly Timer _tmrMain;
    private readonly Timer _tmrUp;
    // kept while the download runs (a "using" would dispose it before the async download ends)
    private WebClient _wc;
    private int _pct;
    private bool _isDownloaded;
    #endregion

    #region Constructors
    internal Manager()
    {
        InitializeComponent();
        _tmrUp = new Timer
        {
            Interval = TMR_INTVL_DFLT,
            Enabled = true
        };
        _tmrUp.Tick += TmrUpd_Tick;
        Load += Manager_Load;
    }

    internal Manager(Timer tmrMain)
    {
        _tmrMain = tmrMain;
        InitializeComponent();
        _tmrUp = new Timer
        {
            Interval = TMR_INTVL_DFLT,
            Enabled = true
        };
        _tmrUp.Tick += TmrUpd_Tick;
        Load += Manager_Load;
    }
    #endregion

    #region Overridden
    // Hide sub windows
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80;
            return cp;
        }
    }

    // Disable close
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData) => keyData == (Alt | F4) || base.ProcessCmdKey(ref msg, keyData);
    #endregion

    #region Events
    // Load
    private void Manager_Load(object sender, EventArgs e)
    {
        if (!IsUpd())
        {
            Close();
        }
    }

    // Timer update
    private void TmrUpd_Tick(object sender, EventArgs e)
    {
        // install only once the file is complete (progress can reach 100% before the file is written)
        if (_isDownloaded)
        {
            _tmrUp.StopAdv();
            StopServ(bot_name, TIME_OUT);
            KillPrcs(app_name);
            _dlvScrService.OffLoader();
            _ = Start(FILE_SETUP_ADR);
            Exit();
        }
    }

    // Update download progress changed
    private void Upd_DownloadProgressChanged(object sender, DownloadProgressChangedEventArgs e)
    {
        _pct = e.ProgressPercentage;
        _ = Invoke((MethodInvoker)delegate
        {
            _dlvScrService.PublishValue(_pct, string.Format("{0} MB / {1} MB", (e.BytesReceived / 1024d / 1024d).ToString("0.00"), (e.TotalBytesToReceive / 1024d / 1024d).ToString("0.00")), (int)Ceiling(_pct * W_UPDATE_SCR / 100d));
        });
    }

    // Update download completed
    private void Upd_DownloadFileCompleted(object sender, AsyncCompletedEventArgs e)
    {
        _wc?.Dispose();
        _wc = null;
        if (e.Error is null && !e.Cancelled)
        {
            _isDownloaded = true;
            return;
        }
        // failed: drop the partial file and go back to checking later
        _tmrUp.StopAdv();
        DelFileAdv(FILE_SETUP_ADR);
        _dlvScrService?.OffLoader();
        _ = MessageBox.Show($"Không tải được bản cập nhật!\n{e.Error?.Message}", "LỖI", OK, Error);
        _tmrMain?.StartAdv();
        Close();
    }
    #endregion

    #region Methods
    // Is update
    private bool IsUpd()
    {
        try
        {
            if (!IsNetAvail())
            {
                return false;
            }
            _wc = new WebClient();
            // update only when the published version is newer (a text match takes "2.0.10" for "2.0.1")
            if (!System.Version.TryParse(_wc.DownloadString(link_ver)?.Trim(), out var verNew) || verNew <= System.Version.Parse(app_ver))
            {
                _wc.Dispose();
                _wc = null;
                return false;
            }
            // download only from this app's own GitHub releases, over HTTPS
            if (!Uri.TryCreate(_wc.DownloadString(link_app)?.Trim(), UriKind.Absolute, out var uriApp) || !IsTrustedSetupUri(uriApp))
            {
                _wc.Dispose();
                _wc = null;
                return false;
            }
            _tmrMain?.StopAdv();
            _ = MessageBox.Show($"{bot_name} đã có phiên bản mới!", "CẬP NHẬT", OK, Information);
            _dlvScrService = new YANUpdScrService();
            _dlvScrService.OnLoader(this);
            _pct = 0;
            _isDownloaded = false;
            _tmrUp.StartAdv();
            CrtDirAdv(FRNT_PATH);
            DelFileAdv(FILE_SETUP_ADR);
            _wc.DownloadProgressChanged += Upd_DownloadProgressChanged;
            _wc.DownloadFileCompleted += Upd_DownloadFileCompleted;
            _wc.DownloadFileAsync(uriApp, FILE_SETUP_ADR);
            return true;
        }
        catch (Exception)
        {
            // no network, server error, bad file: try again on a later tick
            _wc?.Dispose();
            _wc = null;
            _tmrMain?.StartAdv();
            return false;
        }
    }

    // Setup file must come from this app's GitHub releases over HTTPS
    private static bool IsTrustedSetupUri(Uri uri) => uri.Scheme == Uri.UriSchemeHttps
        && uri.Host.Equals(UPD_HOST, StringComparison.OrdinalIgnoreCase)
        && uri.AbsolutePath.StartsWith(UPD_PATH, StringComparison.OrdinalIgnoreCase);
    #endregion

    #region Design
    // Init
    private void InitializeComponent()
    {
        ComponentResourceManager resources = new(typeof(Manager));
        SuspendLayout();
        AutoScaleMode = AutoScaleMode.None;
        BackColor = FromArgb(64, 0, 64);
        ClientSize = new Size(284, 261);
        ControlBox = false;
        Enabled = false;
        FormBorderStyle = FormBorderStyle.None;
        Icon = (Icon)resources.GetObject("$this.Icon");
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "Manager";
        Opacity = 0D;
        ShowInTaskbar = false;
        StartPosition = Manual;
        TransparencyKey = FromArgb(64, 0, 64);
        Width = 0;
        Height = 0;
        ResumeLayout(false);
    }
    #endregion
}
