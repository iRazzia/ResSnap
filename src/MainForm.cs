using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ResSnap
{
    public partial class MainForm : Form
    {
        private const int WIDTH = 520;
        private const int HEIGHT = 920;
        private const int HOTKEY_ID = 0x51A7;

        private Settings cfg = new Settings();
        private List<DisplayInfo> displays = new List<DisplayInfo>();
        private List<DisplayInfo> baseModes = new List<DisplayInfo>();
        private List<ModeInfo> currentModes = new List<ModeInfo>();
        private List<Size> resolutions = new List<Size>();
        private DisplayInfo profileA;
        private bool inB, confirming, capturing, filling, loadingUi;
        private int activeMods, activeVk, confirmMs, hotkeyState;
        private HashSet<int> heldMods = new HashSet<int>();
        private long lastToggleMs = -100000;
        private Stopwatch sw = Stopwatch.StartNew();

        private enum HookMode { None, Capture, Confirm }
        private HookMode hookMode = HookMode.None;
        private IntPtr hookId = IntPtr.Zero;
        private LowLevelKeyboardProc hookProc;

        private Timer confirmTimer = new Timer();
        private Timer appTimer = new Timer();
        private Dictionary<string, bool> appRunning = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, ModeInfo> appPrevModes = new Dictionary<string, ModeInfo>(StringComparer.OrdinalIgnoreCase);
        private ConfirmOverlay overlay;
        private NotifyIcon tray;
        private ToolStripMenuItem trayOpen, trayQuit;
        private bool startHidden;

        private Label lblTitle, lblBy, lblFooter, lblADisplay, lblAValue, lblAHint, lblSecA;
        private Label lblSecB, lblLblScreen, lblLblRes, lblLblHz, lblBHint;
        private Label lblHotkeyState, lblHotkeyHint, lblHotkeyHint2, lblSecHotkey;
        private Label lblSecApps, lblAppsHint, lblSecSafety;
        private Label lblAuto, lblAutoSub, lblRestore, lblRestoreSub, lblStart, lblStartSub;
        private Label lblActive, lblStatus;
        private Card cardA, cardB, cardHotkey, cardApps, cardSafety;
        private FlatButton btnRefresh, btnAddApp, btnRemoveApp, btnEditApp;
        private GlyphButton glyphMin, glyphClose;
        private FlatButton btnHelp;
        private FlatCombo cbScreen, cbRes, cbHz, cbSeconds, cbLang;
        private ToggleSwitch togAuto, togRestore, togStart;
        private HotkeyBox hotkeyBox;
        private ListBox appList;

        public MainForm()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) Ui.K = g.DpiX / 96f;
            startHidden = Array.IndexOf(Environment.GetCommandLineArgs(), "--tray") >= 0;
            cfg = Settings.Load();
            Lang.Set(cfg.Language);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "ResSnap";
            BackColor = Theme.Bg;
            ClientSize = new Size(Ui.P(WIDTH), Ui.P(HEIGHT));
            Font = new Font("Segoe UI", 9f);
            MaximizeBox = false;
            MinimizeBox = false;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            confirmTimer.Interval = 100;
            confirmTimer.Tick += ConfirmTick;
            appTimer.Interval = 1500;
            appTimer.Tick += AppTick;
            BuildUi();
        }

        private int W { get { return Ui.P(WIDTH); } }

        private Label MakeLabel(string text, float size, bool semibold, Color color)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = new Font(semibold ? "Segoe UI Semibold" : "Segoe UI", size);
            l.ForeColor = color;
            l.BackColor = Color.Transparent;
            l.AutoSize = true;
            return l;
        }

        private FlatCombo MakeCombo(int x, int y, int w)
        {
            FlatCombo c = new FlatCombo();
            c.Bounds = new Rectangle(x, y, w, Ui.P(32));
            return c;
        }

        private void BuildUi()
        {
            int w = W;

            lblTitle = new Label();
            lblTitle.Text = "ResSnap";
            lblTitle.Font = new Font("Segoe UI Semibold", 13f);
            lblTitle.ForeColor = Theme.Text;
            lblTitle.BackColor = Theme.Bg;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(Ui.P(50), Ui.P(12));
            lblTitle.MouseDown += DragStart;
            Controls.Add(lblTitle);

            lblBy = new Label();
            lblBy.Text = "By Razzia";
            lblBy.Font = new Font("Segoe UI", 8.5f);
            lblBy.ForeColor = Theme.Muted;
            lblBy.BackColor = Theme.Bg;
            lblBy.AutoSize = true;
            lblBy.Location = new Point(Ui.P(138), Ui.P(21));
            lblBy.MouseDown += DragStart;
            Controls.Add(lblBy);

            cbLang = new FlatCombo();
            cbLang.Bounds = new Rectangle(Ui.P(216), Ui.P(10), Ui.P(126), Ui.P(30));
            cbLang.BackColor = Theme.Bg;
            for (int i = 0; i < Lang.Codes.Length; i++) cbLang.Items.Add(Lang.Names[i]);
            cbLang.SelectedIndexChanged += delegate
            {
                if (loadingUi) return;
                int i = cbLang.SelectedIndex;
                if (i < 0) return;
                cfg.Language = Lang.Codes[i];
                cfg.Save();
                Lang.Set(cfg.Language);
                ApplyLanguage();
                if (displays.Count > 0) RefreshA();
            };
            Controls.Add(cbLang);

            btnHelp = new FlatButton();
            btnHelp.BackColor = Theme.Bg;
            btnHelp.Bounds = new Rectangle(w - Ui.P(166), Ui.P(10), Ui.P(80), Ui.P(30));
            btnHelp.Click += delegate { ShowHelp(); };
            Controls.Add(btnHelp);

            glyphMin = new GlyphButton();
            glyphMin.BackColor = Theme.Bg;
            glyphMin.Bounds = new Rectangle(w - Ui.P(86), Ui.P(9), Ui.P(32), Ui.P(30));
            glyphMin.Click += delegate { HideToTray(); };
            Controls.Add(glyphMin);

            glyphClose = new GlyphButton();
            glyphClose.IsClose = true;
            glyphClose.BackColor = Theme.Bg;
            glyphClose.Bounds = new Rectangle(w - Ui.P(48), Ui.P(9), Ui.P(32), Ui.P(30));
            glyphClose.Click += delegate { Close(); };
            Controls.Add(glyphClose);

            BuildCardA(w);
            BuildCardB(w);
            BuildCardHotkey(w);
            BuildCardApps(w);
            BuildCardSafety(w);

            lblFooter = MakeLabel("", 8f, false, Theme.Muted);
            lblFooter.Location = new Point(Ui.P(22), Ui.P(862));
            Controls.Add(lblFooter);

            lblActive = MakeLabel("", 9f, true, Theme.Accent);
            lblActive.Location = new Point(Ui.P(22), Ui.P(888));
            Controls.Add(lblActive);

            lblStatus = MakeLabel("", 8.5f, false, Theme.Muted);
            lblStatus.AutoSize = false;
            lblStatus.TextAlign = ContentAlignment.MiddleRight;
            lblStatus.AutoEllipsis = true;
            lblStatus.Bounds = new Rectangle(Ui.P(170), Ui.P(888), w - Ui.P(192), Ui.P(20));
            Controls.Add(lblStatus);

            ApplyLanguage();
        }

        private void BuildCardA(int w)
        {
            cardA = new Card();
            cardA.Bounds = new Rectangle(Ui.P(18), Ui.P(56), w - Ui.P(36), Ui.P(104));
            Controls.Add(cardA);

            lblSecA = MakeLabel("", 8f, true, Theme.Muted);
            lblSecA.Location = new Point(Ui.P(18), Ui.P(13));
            cardA.Controls.Add(lblSecA);

            lblADisplay = MakeLabel("", 8f, false, Theme.Muted);
            lblADisplay.AutoSize = false;
            lblADisplay.TextAlign = ContentAlignment.MiddleRight;
            lblADisplay.AutoEllipsis = true;
            lblADisplay.Bounds = new Rectangle(cardA.Width - Ui.P(260), Ui.P(12), Ui.P(242), Ui.P(18));
            cardA.Controls.Add(lblADisplay);

            lblAValue = MakeLabel("—", 19f, true, Theme.Text);
            lblAValue.Location = new Point(Ui.P(17), Ui.P(31));
            cardA.Controls.Add(lblAValue);

            lblAHint = MakeLabel("", 8f, false, Theme.Muted);
            lblAHint.Location = new Point(Ui.P(18), Ui.P(76));
            cardA.Controls.Add(lblAHint);

            btnRefresh = new FlatButton();
            btnRefresh.BackColor = Theme.Card;
            btnRefresh.Bounds = new Rectangle(cardA.Width - Ui.P(118), Ui.P(60), Ui.P(100), Ui.P(30));
            btnRefresh.Click += delegate { RefreshA(); };
            cardA.Controls.Add(btnRefresh);
        }

        private void BuildCardB(int w)
        {
            cardB = new Card();
            cardB.Bounds = new Rectangle(Ui.P(18), Ui.P(172), w - Ui.P(36), Ui.P(196));
            Controls.Add(cardB);

            lblSecB = MakeLabel("", 8f, true, Theme.Muted);
            lblSecB.Location = new Point(Ui.P(18), Ui.P(13));
            cardB.Controls.Add(lblSecB);

            lblLblScreen = MakeLabel("", 9.5f, false, Theme.Text);
            lblLblScreen.Location = new Point(Ui.P(18), Ui.P(52));
            cardB.Controls.Add(lblLblScreen);
            cbScreen = MakeCombo(Ui.P(140), Ui.P(44), Ui.P(326));
            cbScreen.SelectedIndexChanged += delegate { if (!filling) ScreenChanged(); };
            cardB.Controls.Add(cbScreen);

            lblLblRes = MakeLabel("", 9.5f, false, Theme.Text);
            lblLblRes.Location = new Point(Ui.P(18), Ui.P(96));
            cardB.Controls.Add(lblLblRes);
            cbRes = MakeCombo(Ui.P(140), Ui.P(88), Ui.P(326));
            cbRes.SelectedIndexChanged += delegate { if (!filling) ResChanged(); };
            cardB.Controls.Add(cbRes);

            lblLblHz = MakeLabel("", 9.5f, false, Theme.Text);
            lblLblHz.Location = new Point(Ui.P(18), Ui.P(140));
            cardB.Controls.Add(lblLblHz);
            cbHz = MakeCombo(Ui.P(140), Ui.P(132), Ui.P(326));
            cbHz.SelectedIndexChanged += delegate { if (!filling) SaveCfgFromUi(); };
            cardB.Controls.Add(cbHz);

            lblBHint = MakeLabel("", 8f, false, Theme.Muted);
            lblBHint.Location = new Point(Ui.P(18), Ui.P(171));
            cardB.Controls.Add(lblBHint);
        }

        private void BuildCardHotkey(int w)
        {
            cardHotkey = new Card();
            cardHotkey.Bounds = new Rectangle(Ui.P(18), Ui.P(380), w - Ui.P(36), Ui.P(116));
            Controls.Add(cardHotkey);

            lblSecHotkey = MakeLabel("", 8f, true, Theme.Muted);
            lblSecHotkey.Location = new Point(Ui.P(18), Ui.P(13));
            cardHotkey.Controls.Add(lblSecHotkey);

            hotkeyBox = new HotkeyBox();
            hotkeyBox.Value = "—";
            hotkeyBox.Bounds = new Rectangle(Ui.P(18), Ui.P(40), Ui.P(230), Ui.P(48));
            hotkeyBox.CaptureRequested += delegate { BeginCapture(); };
            cardHotkey.Controls.Add(hotkeyBox);

            lblHotkeyState = MakeLabel("", 9f, true, Theme.Muted);
            lblHotkeyState.Location = new Point(Ui.P(264), Ui.P(42));
            cardHotkey.Controls.Add(lblHotkeyState);

            lblHotkeyHint = MakeLabel("", 8f, false, Theme.Muted);
            lblHotkeyHint.Location = new Point(Ui.P(264), Ui.P(64));
            cardHotkey.Controls.Add(lblHotkeyHint);

            lblHotkeyHint2 = MakeLabel("", 8f, false, Theme.Muted);
            lblHotkeyHint2.Location = new Point(Ui.P(264), Ui.P(84));
            cardHotkey.Controls.Add(lblHotkeyHint2);
        }

        private void BuildCardApps(int w)
        {
            cardApps = new Card();
            cardApps.Bounds = new Rectangle(Ui.P(18), Ui.P(508), w - Ui.P(36), Ui.P(148));
            Controls.Add(cardApps);

            lblSecApps = MakeLabel("", 8f, true, Theme.Muted);
            lblSecApps.Location = new Point(Ui.P(18), Ui.P(13));
            cardApps.Controls.Add(lblSecApps);

            lblAppsHint = MakeLabel("", 8f, false, Theme.Muted);
            lblAppsHint.AutoSize = false;
            lblAppsHint.TextAlign = ContentAlignment.MiddleRight;
            lblAppsHint.AutoEllipsis = true;
            lblAppsHint.Bounds = new Rectangle(cardApps.Width - Ui.P(290), Ui.P(12), Ui.P(272), Ui.P(18));
            cardApps.Controls.Add(lblAppsHint);

            appList = new ListBox();
            appList.BorderStyle = BorderStyle.None;
            appList.DrawMode = DrawMode.OwnerDrawFixed;
            appList.ItemHeight = Ui.P(26);
            appList.Font = new Font("Segoe UI", 9.5f);
            appList.BackColor = Theme.Field;
            appList.ForeColor = Theme.Text;
            appList.IntegralHeight = false;
            appList.HorizontalScrollbar = false;
            appList.Bounds = new Rectangle(Ui.P(18), Ui.P(38), cardApps.Width - Ui.P(36), Ui.P(64));
            appList.DrawItem += AppListDraw;
            cardApps.Controls.Add(appList);

            btnAddApp = new FlatButton();
            btnAddApp.BackColor = Theme.Card;
            btnAddApp.Bounds = new Rectangle(Ui.P(18), Ui.P(110), Ui.P(150), Ui.P(30));
            btnAddApp.Click += delegate { AddApp(); };
            cardApps.Controls.Add(btnAddApp);

            btnRemoveApp = new FlatButton();
            btnRemoveApp.BackColor = Theme.Card;
            btnRemoveApp.Bounds = new Rectangle(Ui.P(178), Ui.P(110), Ui.P(110), Ui.P(30));
            btnRemoveApp.Click += delegate { RemoveApp(); };
            cardApps.Controls.Add(btnRemoveApp);

            btnEditApp = new FlatButton();
            btnEditApp.BackColor = Theme.Card;
            btnEditApp.Bounds = new Rectangle(Ui.P(298), Ui.P(110), Ui.P(100), Ui.P(30));
            btnEditApp.Click += delegate { EditApp(); };
            cardApps.Controls.Add(btnEditApp);
        }

        private void AppListDraw(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= appList.Items.Count) return;
            bool sel = (e.State & DrawItemState.Selected) != 0;
            using (SolidBrush b = new SolidBrush(sel ? Color.FromArgb(45, 62, 110) : Theme.Field))
                e.Graphics.FillRectangle(b, e.Bounds);
            AppRule r = appList.Items[e.Index] as AppRule;
            if (r == null) return;
            Rectangle tr = new Rectangle(e.Bounds.X + Ui.P(8), e.Bounds.Y, e.Bounds.Width - Ui.P(8), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, r.ToString(), appList.Font, tr, sel ? Color.White : Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        private void BuildCardSafety(int w)
        {
            cardSafety = new Card();
            cardSafety.Bounds = new Rectangle(Ui.P(18), Ui.P(668), w - Ui.P(36), Ui.P(178));
            Controls.Add(cardSafety);

            lblSecSafety = MakeLabel("", 8f, true, Theme.Muted);
            lblSecSafety.Location = new Point(Ui.P(18), Ui.P(13));
            cardSafety.Controls.Add(lblSecSafety);

            togAuto = new ToggleSwitch();
            togAuto.BackColor = Theme.Card;
            togAuto.Bounds = new Rectangle(Ui.P(18), Ui.P(46), Ui.P(42), Ui.P(24));
            togAuto.CheckedChanged += delegate
            {
                if (loadingUi) return;
                cfg.AutoReturn = togAuto.Checked;
                cbSeconds.Enabled = cfg.AutoReturn;
                SaveCfg();
            };
            cardSafety.Controls.Add(togAuto);

            lblAuto = MakeLabel("", 9.5f, false, Theme.Text);
            lblAuto.Location = new Point(Ui.P(72), Ui.P(40));
            cardSafety.Controls.Add(lblAuto);

            lblAutoSub = MakeLabel("", 8f, false, Theme.Muted);
            lblAutoSub.Location = new Point(Ui.P(72), Ui.P(59));
            cardSafety.Controls.Add(lblAutoSub);

            cbSeconds = MakeCombo(cardSafety.Width - Ui.P(118), Ui.P(42), Ui.P(100));
            cbSeconds.SelectedIndexChanged += delegate
            {
                if (loadingUi) return;
                int hz;
                if (int.TryParse(cbSeconds.SelectedItem.ToString().Replace(" s", ""), out hz))
                {
                    cfg.AutoReturnSeconds = hz;
                    SaveCfg();
                }
            };
            cardSafety.Controls.Add(cbSeconds);

            togRestore = new ToggleSwitch();
            togRestore.BackColor = Theme.Card;
            togRestore.Bounds = new Rectangle(Ui.P(18), Ui.P(94), Ui.P(42), Ui.P(24));
            togRestore.CheckedChanged += delegate
            {
                if (loadingUi) return;
                cfg.RestoreOnClose = togRestore.Checked;
                SaveCfg();
            };
            cardSafety.Controls.Add(togRestore);

            lblRestore = MakeLabel("", 9.5f, false, Theme.Text);
            lblRestore.Location = new Point(Ui.P(72), Ui.P(88));
            cardSafety.Controls.Add(lblRestore);

            lblRestoreSub = MakeLabel("", 8f, false, Theme.Muted);
            lblRestoreSub.Location = new Point(Ui.P(72), Ui.P(107));
            cardSafety.Controls.Add(lblRestoreSub);

            togStart = new ToggleSwitch();
            togStart.BackColor = Theme.Card;
            togStart.Bounds = new Rectangle(Ui.P(18), Ui.P(142), Ui.P(42), Ui.P(24));
            togStart.CheckedChanged += delegate
            {
                if (loadingUi) return;
                cfg.StartWithWindows = togStart.Checked;
                Startup.Apply(cfg.StartWithWindows);
                SaveCfg();
            };
            cardSafety.Controls.Add(togStart);

            lblStart = MakeLabel("", 9.5f, false, Theme.Text);
            lblStart.Location = new Point(Ui.P(72), Ui.P(136));
            cardSafety.Controls.Add(lblStart);

            lblStartSub = MakeLabel("", 8f, false, Theme.Muted);
            lblStartSub.Location = new Point(Ui.P(72), Ui.P(155));
            cardSafety.Controls.Add(lblStartSub);
        }

        private void ApplyLanguage()
        {
            lblFooter.Text = Lang.T("footer");
            lblSecA.Text = Lang.T("sec_a");
            lblAHint.Text = Lang.T("a_hint");
            btnRefresh.Text = Lang.T("refresh");
            btnHelp.Text = Lang.T("help_title");
            lblSecB.Text = Lang.T("sec_b");
            lblLblScreen.Text = Lang.T("target_screen");
            lblLblRes.Text = Lang.T("res_b");
            lblLblHz.Text = Lang.T("hz_b");
            lblBHint.Text = Lang.T("b_hint");
            lblSecHotkey.Text = Lang.T("sec_hotkey");
            lblHotkeyHint.Text = Lang.T("hotkey_h1");
            lblHotkeyHint2.Text = Lang.T("hotkey_h2");
            lblSecApps.Text = Lang.T("sec_apps");
            lblAppsHint.Text = Lang.T("apps_hint");
            btnAddApp.Text = Lang.T("apps_add");
            btnRemoveApp.Text = Lang.T("apps_remove");
            btnEditApp.Text = Lang.T("apps_edit");
            lblSecSafety.Text = Lang.T("sec_safety");
            lblAuto.Text = Lang.T("auto_label");
            lblAutoSub.Text = Lang.T("auto_sub");
            lblRestore.Text = Lang.T("restore_label");
            lblRestoreSub.Text = Lang.T("restore_sub");
            lblStart.Text = Lang.T("start_label");
            lblStartSub.Text = Lang.T("start_sub");
            if (trayOpen != null) trayOpen.Text = Lang.T("tray_open");
            if (trayQuit != null) trayQuit.Text = Lang.T("tray_quit");
            if (overlay != null) overlay.ApplyLanguage();
            SetHotkeyState(hotkeyState);
            UpdateStateUI();
            Invalidate(true);
        }

        private void SetHotkeyState(int state)
        {
            hotkeyState = state;
            if (state == 1) { lblHotkeyState.Text = Lang.T("hotkey_active"); lblHotkeyState.ForeColor = Theme.Green; }
            else if (state == 2) { lblHotkeyState.Text = Lang.T("hotkey_unavailable"); lblHotkeyState.ForeColor = Theme.Amber; }
            else { lblHotkeyState.Text = Lang.T("hotkey_none"); lblHotkeyState.ForeColor = Theme.Muted; }
        }

        private void SetupTray()
        {
            if (tray != null) return;
            tray = new NotifyIcon();
            try { tray.Icon = Icon != null ? Icon : Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            tray.Text = "ResSnap";
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.ShowImageMargin = false;
            trayOpen = new ToolStripMenuItem(Lang.T("tray_open"));
            trayOpen.Font = new Font(trayOpen.Font, FontStyle.Bold);
            trayOpen.Click += delegate { ShowFromTray(); };
            trayQuit = new ToolStripMenuItem(Lang.T("tray_quit"));
            trayQuit.Click += delegate { Close(); };
            menu.Items.Add(trayOpen);
            menu.Items.Add(trayQuit);
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { ShowFromTray(); };
            tray.Visible = true;
        }

        private void HideToTray()
        {
            SetupTray();
            Hide();
        }

        private void ShowFromTray()
        {
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Show();
            Activate();
            BringToFront();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (WindowState == FormWindowState.Minimized && !startHidden && Visible)
            {
                WindowState = FormWindowState.Normal;
                HideToTray();
            }
        }

        private void DragStart(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Native.ReleaseCapture();
                Native.SendMessage(Handle, 0x00A1, (IntPtr)2, IntPtr.Zero);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Y < Ui.P(52)) DragStart(this, e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width > 0 && Height > 0)
            {
                using (GraphicsPath p = Draw.Round(new RectangleF(0, 0, Width, Height), Ui.PF(14))) Region = new Region(p);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);
            using (Pen pen = new Pen(Theme.Border, 1f))
            using (GraphicsPath p = Draw.Round(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Ui.PF(14)))
                g.DrawPath(pen, p);
            if (Icon != null)
            {
                using (Icon ic = new Icon(Icon, Ui.P(22), Ui.P(22)))
                    g.DrawIcon(ic, new Rectangle(Ui.P(17), Ui.P(16), Ui.P(22), Ui.P(22)));
            }
            using (Pen pen = new Pen(Theme.Border, 1f))
                g.DrawLine(pen, Ui.P(18), Ui.P(854), Width - Ui.P(18), Ui.P(854));
            base.OnPaint(e);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            LoadState();
            SetupTray();
            if (startHidden) HideToTray();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            confirmTimer.Stop();
            appTimer.Stop();
            UninstallHook();
            if (activeVk != 0) Native.UnregisterHotKey(Handle, HOTKEY_ID);
            if (overlay != null) { overlay.Hide(); overlay.Dispose(); overlay = null; }
            if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }
            // Always bring the displays back to the resolution they had when ResSnap started.
            if (cfg.RestoreOnClose)
            {
                if (baseModes.Count > 0)
                {
                    foreach (DisplayInfo b in baseModes)
                        if (!Native.IsCurrentMode(b.Device, b.W, b.H, b.Hz))
                            Native.ChangeMode(b.Device, b.W, b.H, b.Hz);
                }
                else if (profileA != null)
                {
                    if (!Native.IsCurrentMode(profileA.Device, profileA.W, profileA.H, profileA.Hz))
                        Native.ChangeMode(profileA.Device, profileA.W, profileA.H, profileA.Hz);
                }
                inB = false;
            }
            base.OnFormClosing(e);
        }
    }
}
