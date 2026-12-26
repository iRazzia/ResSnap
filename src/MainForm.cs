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
        private const int HEIGHT = 758;
        private const int HOTKEY_ID = 0x51A7;

        private Settings cfg = new Settings();
        private List<DisplayInfo> displays = new List<DisplayInfo>();
        private List<ModeInfo> currentModes = new List<ModeInfo>();
        private List<Size> resolutions = new List<Size>();
        private DisplayInfo profileA;
        private bool inB, confirming, capturing, filling, loadingUi;
        private int activeMods, activeVk, confirmMs;
        private HashSet<int> heldMods = new HashSet<int>();
        private long lastToggleMs = -100000;
        private Stopwatch sw = Stopwatch.StartNew();

        private enum HookMode { None, Capture, Confirm }
        private HookMode hookMode = HookMode.None;
        private IntPtr hookId = IntPtr.Zero;
        private LowLevelKeyboardProc hookProc;

        private Timer confirmTimer = new Timer();
        private ConfirmOverlay overlay;
        private NotifyIcon tray;
        private bool startHidden;

        private Label lblTitle, lblBy, lblFooter, lblADisplay, lblAValue, lblAHint;
        private Label lblHotkeyState, lblHotkeyHint, lblHotkeyHint2;
        private Label lblAuto, lblAutoSub, lblRestore, lblRestoreSub, lblStart, lblStartSub;
        private Label lblActive, lblStatus;
        private Card cardA, cardB, cardHotkey, cardSafety;
        private FlatButton btnRefresh;
        private GlyphButton glyphMin, glyphClose;
        private FlatCombo cbScreen, cbRes, cbHz, cbSeconds;
        private ToggleSwitch togAuto, togRestore, togStart;
        private HotkeyBox hotkeyBox;

        public MainForm()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) Ui.K = g.DpiX / 96f;
            startHidden = Array.IndexOf(Environment.GetCommandLineArgs(), "--tray") >= 0;
            cfg = Settings.Load();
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
            BuildCardSafety(w);

            lblFooter = MakeLabel("Outil communautaire pour passer d'un réglage d'écran à un autre en un raccourci.", 8f, false, Theme.Muted);
            lblFooter.Location = new Point(Ui.P(22), Ui.P(702));
            Controls.Add(lblFooter);

            lblActive = MakeLabel("Profil actif : A", 9f, true, Theme.Accent);
            lblActive.Location = new Point(Ui.P(22), Ui.P(728));
            Controls.Add(lblActive);

            lblStatus = MakeLabel("", 8.5f, false, Theme.Muted);
            lblStatus.AutoSize = false;
            lblStatus.TextAlign = ContentAlignment.MiddleRight;
            lblStatus.Bounds = new Rectangle(Ui.P(170), Ui.P(728), w - Ui.P(192), Ui.P(20));
            Controls.Add(lblStatus);
        }

        private void BuildCardA(int w)
        {
            cardA = new Card();
            cardA.Bounds = new Rectangle(Ui.P(18), Ui.P(56), w - Ui.P(36), Ui.P(104));
            Controls.Add(cardA);

            Label t = MakeLabel("PROFIL A  ·  ACTUEL", 8f, true, Theme.Muted);
            t.Location = new Point(Ui.P(18), Ui.P(13));
            cardA.Controls.Add(t);

            lblADisplay = MakeLabel("", 8f, false, Theme.Muted);
            lblADisplay.AutoSize = false;
            lblADisplay.TextAlign = ContentAlignment.MiddleRight;
            lblADisplay.AutoEllipsis = true;
            lblADisplay.Bounds = new Rectangle(cardA.Width - Ui.P(260), Ui.P(12), Ui.P(242), Ui.P(18));
            cardA.Controls.Add(lblADisplay);

            lblAValue = MakeLabel("—", 19f, true, Theme.Text);
            lblAValue.Location = new Point(Ui.P(17), Ui.P(31));
            cardA.Controls.Add(lblAValue);

            lblAHint = MakeLabel("Résolution et fréquence actuelles de l'écran principal", 8f, false, Theme.Muted);
            lblAHint.Location = new Point(Ui.P(18), Ui.P(76));
            cardA.Controls.Add(lblAHint);

            btnRefresh = new FlatButton();
            btnRefresh.Text = "Actualiser";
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

            Label t = MakeLabel("PROFIL B  ·  CIBLE", 8f, true, Theme.Muted);
            t.Location = new Point(Ui.P(18), Ui.P(13));
            cardB.Controls.Add(t);

            Label l1 = MakeLabel("Écran cible", 9.5f, false, Theme.Text);
            l1.Location = new Point(Ui.P(18), Ui.P(52));
            cardB.Controls.Add(l1);
            cbScreen = MakeCombo(Ui.P(140), Ui.P(44), Ui.P(326));
            cbScreen.SelectedIndexChanged += delegate { if (!filling) ScreenChanged(); };
            cardB.Controls.Add(cbScreen);

            Label l2 = MakeLabel("Résolution B", 9.5f, false, Theme.Text);
            l2.Location = new Point(Ui.P(18), Ui.P(96));
            cardB.Controls.Add(l2);
            cbRes = MakeCombo(Ui.P(140), Ui.P(88), Ui.P(326));
            cbRes.SelectedIndexChanged += delegate { if (!filling) ResChanged(); };
            cardB.Controls.Add(cbRes);

            Label l3 = MakeLabel("Fréquence B", 9.5f, false, Theme.Text);
            l3.Location = new Point(Ui.P(18), Ui.P(140));
            cardB.Controls.Add(l3);
            cbHz = MakeCombo(Ui.P(140), Ui.P(132), Ui.P(326));
            cbHz.SelectedIndexChanged += delegate { if (!filling) SaveCfgFromUi(); };
            cardB.Controls.Add(cbHz);

            Label hint = MakeLabel("Modes réellement supportés par l'écran et la carte graphique", 8f, false, Theme.Muted);
            hint.Location = new Point(Ui.P(18), Ui.P(171));
            cardB.Controls.Add(hint);
        }

        private void BuildCardHotkey(int w)
        {
            cardHotkey = new Card();
            cardHotkey.Bounds = new Rectangle(Ui.P(18), Ui.P(380), w - Ui.P(36), Ui.P(116));
            Controls.Add(cardHotkey);

            Label t = MakeLabel("RACCOURCI GLOBAL", 8f, true, Theme.Muted);
            t.Location = new Point(Ui.P(18), Ui.P(13));
            cardHotkey.Controls.Add(t);

            hotkeyBox = new HotkeyBox();
            hotkeyBox.Value = "—";
            hotkeyBox.Bounds = new Rectangle(Ui.P(18), Ui.P(40), Ui.P(230), Ui.P(48));
            hotkeyBox.CaptureRequested += delegate { BeginCapture(); };
            cardHotkey.Controls.Add(hotkeyBox);

            lblHotkeyState = MakeLabel("●  Non défini", 9f, true, Theme.Muted);
            lblHotkeyState.Location = new Point(Ui.P(264), Ui.P(42));
            cardHotkey.Controls.Add(lblHotkeyState);

            lblHotkeyHint = MakeLabel("Fonctionne en jeu et en arrière-plan.", 8f, false, Theme.Muted);
            lblHotkeyHint.Location = new Point(Ui.P(264), Ui.P(64));
            cardHotkey.Controls.Add(lblHotkeyHint);

            lblHotkeyHint2 = MakeLabel("Clique sur la touche pour la modifier.", 8f, false, Theme.Muted);
            lblHotkeyHint2.Location = new Point(Ui.P(264), Ui.P(84));
            cardHotkey.Controls.Add(lblHotkeyHint2);
        }

        private void BuildCardSafety(int w)
        {
            cardSafety = new Card();
            cardSafety.Bounds = new Rectangle(Ui.P(18), Ui.P(508), w - Ui.P(36), Ui.P(178));
            Controls.Add(cardSafety);

            Label t = MakeLabel("SÉCURITÉ", 8f, true, Theme.Muted);
            t.Location = new Point(Ui.P(18), Ui.P(13));
            cardSafety.Controls.Add(t);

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

            lblAuto = MakeLabel("Retour automatique vers A", 9.5f, false, Theme.Text);
            lblAuto.Location = new Point(Ui.P(72), Ui.P(40));
            cardSafety.Controls.Add(lblAuto);

            lblAutoSub = MakeLabel("Sans confirmation ou avec Échap.", 8f, false, Theme.Muted);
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

            lblRestore = MakeLabel("Restaurer A à la fermeture", 9.5f, false, Theme.Text);
            lblRestore.Location = new Point(Ui.P(72), Ui.P(88));
            cardSafety.Controls.Add(lblRestore);

            lblRestoreSub = MakeLabel("Revient au profil A quand l'app se ferme.", 8f, false, Theme.Muted);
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

            lblStart = MakeLabel("Démarrer avec Windows", 9.5f, false, Theme.Text);
            lblStart.Location = new Point(Ui.P(72), Ui.P(136));
            cardSafety.Controls.Add(lblStart);

            lblStartSub = MakeLabel("Lance l'app en arrière-plan au démarrage du PC.", 8f, false, Theme.Muted);
            lblStartSub.Location = new Point(Ui.P(72), Ui.P(155));
            cardSafety.Controls.Add(lblStartSub);
        }

        private void SetupTray()
        {
            if (tray != null) return;
            tray = new NotifyIcon();
            try { tray.Icon = Icon != null ? Icon : Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            tray.Text = "ResSnap";
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.ShowImageMargin = false;
            ToolStripMenuItem open = new ToolStripMenuItem("Ouvrir");
            open.Font = new Font(open.Font, FontStyle.Bold);
            open.Click += delegate { ShowFromTray(); };
            ToolStripMenuItem quit = new ToolStripMenuItem("Quitter");
            quit.Click += delegate { Close(); };
            menu.Items.Add(open);
            menu.Items.Add(quit);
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
                g.DrawLine(pen, Ui.P(18), Ui.P(694), Width - Ui.P(18), Ui.P(694));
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
            UninstallHook();
            if (activeVk != 0) Native.UnregisterHotKey(Handle, HOTKEY_ID);
            if (overlay != null) { overlay.Hide(); overlay.Dispose(); overlay = null; }
            if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }
            if (inB && cfg.RestoreOnClose && profileA != null)
            {
                Native.ChangeMode(profileA.Device, profileA.W, profileA.H, profileA.Hz);
                inB = false;
            }
            base.OnFormClosing(e);
        }
    }
}
