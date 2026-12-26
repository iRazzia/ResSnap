using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ResSnap
{
    public class ConfirmOverlay : Form
    {
        private FlatButton btnKeep, btnRevert;
        private int seconds = 10;
        private Font fTitle = new Font("Segoe UI Semibold", 13f);
        private Font fBody = new Font("Segoe UI Semibold", 10f);
        private Font fSmall = new Font("Segoe UI", 8f);
        public event EventHandler KeepClicked;
        public event EventHandler RevertClicked;

        public ConfirmOverlay()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.Card;
            Size = new Size(Ui.P(430), Ui.P(146));
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Font = new Font("Segoe UI", 9f);

            btnKeep = new FlatButton();
            btnKeep.Kind = FlatButton.Style.Primary;
            btnKeep.Text = "Garder B  (Entrée)";
            btnKeep.BackColor = Theme.Card;
            btnKeep.Bounds = new Rectangle(Ui.P(24), Ui.P(96), Ui.P(180), Ui.P(34));
            btnKeep.Click += delegate { if (KeepClicked != null) KeepClicked(this, EventArgs.Empty); };
            Controls.Add(btnKeep);

            btnRevert = new FlatButton();
            btnRevert.Kind = FlatButton.Style.Secondary;
            btnRevert.Text = "Revenir à A  (Échap)";
            btnRevert.BackColor = Theme.Card;
            btnRevert.Bounds = new Rectangle(Ui.P(214), Ui.P(96), Ui.P(192), Ui.P(34));
            btnRevert.Click += delegate { if (RevertClicked != null) RevertClicked(this, EventArgs.Empty); };
            Controls.Add(btnRevert);

            KeyPreview = true;
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) { if (RevertClicked != null) RevertClicked(this, EventArgs.Empty); }
                else if (e.KeyCode == Keys.Enter) { if (KeepClicked != null) KeepClicked(this, EventArgs.Empty); }
            };
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000 | 0x00000080; // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
                return cp;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width > 0 && Height > 0)
            {
                using (GraphicsPath p = Draw.Round(new RectangleF(0, 0, Width, Height), Ui.PF(15))) Region = new Region(p);
            }
        }

        public void SetCountdown(int s)
        {
            if (seconds != s) { seconds = s; Invalidate(); }
        }

        public void ApplyLanguage()
        {
            btnKeep.Text = Lang.T("ov_keep");
            btnRevert.Text = Lang.T("ov_revert");
            Invalidate(true);
        }

        public void ShowOverlay(Form owner)
        {
            ApplyLanguage();
            Rectangle b = Screen.PrimaryScreen.Bounds;
            Location = new Point(b.X + (b.Width - Width) / 2, b.Y + (b.Height - Height) / 2);
            if (!Visible) Show(owner);
            TopMost = true;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Card);
            RectangleF r = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
            using (GraphicsPath p = Draw.Round(r, Ui.PF(14)))
            using (Pen pen = new Pen(Theme.Accent, 1.8f)) g.DrawPath(pen, p);

            TextRenderer.DrawText(g, Lang.T("ov_title"), fTitle, new Point(Ui.P(24), Ui.P(16)), Theme.Text, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, Lang.F("ov_count", seconds), fBody, new Point(Ui.P(24), Ui.P(48)), Theme.Accent, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, Lang.T("ov_sub"), fSmall, new Point(Ui.P(24), Ui.P(70)), Theme.Muted, TextFormatFlags.NoPadding);
        }
    }
}
