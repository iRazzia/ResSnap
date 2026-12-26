using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ResSnap
{
    public static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(13, 16, 23);
        public static readonly Color Card = Color.FromArgb(23, 27, 36);
        public static readonly Color Field = Color.FromArgb(31, 37, 50);
        public static readonly Color Border = Color.FromArgb(40, 46, 61);
        public static readonly Color Text = Color.FromArgb(240, 243, 250);
        public static readonly Color Muted = Color.FromArgb(138, 147, 166);
        public static readonly Color Accent = Color.FromArgb(91, 140, 255);
        public static readonly Color AccentHi = Color.FromArgb(120, 162, 255);
        public static readonly Color Green = Color.FromArgb(61, 214, 140);
        public static readonly Color Red = Color.FromArgb(255, 107, 107);
        public static readonly Color Amber = Color.FromArgb(255, 190, 92);
    }

    public static class Ui
    {
        public static float K = 1f;
        public static int P(float v) { return (int)Math.Round(v * K); }
        public static float PF(float v) { return v * K; }
    }

    public static class Draw
    {
        // Backdrop color behind a control: cards change fill when active.
        public static Color ParentBg(Control c)
        {
            Card card = c.Parent as Card;
            if (card != null) return Card.FillColor(card.Active);
            return c.Parent != null ? c.Parent.BackColor : Theme.Card;
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            float d = radius * 2f;
            GraphicsPath p = new GraphicsPath();
            if (d <= 0.5f) { p.AddRectangle(r); return p; }
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    public class Card : Panel
    {
        public bool Active;
        public Card()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
        }
        public static Color FillColor(bool active) { return active ? Color.FromArgb(25, 32, 52) : Theme.Card; }
        public void SetActive(bool value)
        {
            if (Active != value)
            {
                Active = value;
                Invalidate(true);
                foreach (Control c in Controls) c.Invalidate();
            }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);
            RectangleF r = new RectangleF(0.8f, 0.8f, Width - 1.6f, Height - 1.6f);
            using (GraphicsPath p = Draw.Round(r, Ui.PF(13)))
            {
                using (SolidBrush b = new SolidBrush(FillColor(Active))) g.FillPath(b, p);
                using (Pen pen = new Pen(Active ? Theme.Accent : Theme.Border, Active ? 1.6f : 1f)) g.DrawPath(pen, p);
            }
        }
    }

    public class FlatButton : Control
    {
        public enum Style { Primary, Secondary }
        public Style Kind = Style.Secondary;
        private bool hover, down;

        public FlatButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI Semibold", 8.5f);
            TabStop = false;
            BackColor = Theme.Card;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Draw.ParentBg(this));
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color fill, border, text;
            if (Kind == Style.Primary)
            {
                fill = !Enabled ? Theme.Field : (down ? Color.FromArgb(72, 116, 226) : (hover ? Theme.AccentHi : Theme.Accent));
                border = fill;
                text = Enabled ? Color.White : Theme.Muted;
            }
            else
            {
                fill = !Enabled ? Theme.Card : (down ? Theme.Border : (hover ? Color.FromArgb(42, 50, 68) : Theme.Field));
                border = !Enabled ? Theme.Border : (hover ? Color.FromArgb(74, 86, 112) : Theme.Border);
                text = Enabled ? Theme.Text : Theme.Muted;
            }
            using (GraphicsPath p = Draw.Round(r, Ui.PF(8)))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                using (Pen pen = new Pen(border, 1f)) g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height), text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }
    }

    public class GlyphButton : Control
    {
        public bool IsClose;
        private bool hover;
        public GlyphButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            TabStop = false;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            if (hover)
            {
                using (GraphicsPath p = Draw.Round(new RectangleF(0, 0, Width, Height), Ui.PF(7)))
                using (SolidBrush b = new SolidBrush(IsClose ? Color.FromArgb(220, 68, 78) : Theme.Field))
                    g.FillPath(b, p);
            }
            Color c = hover ? (IsClose ? Color.White : Theme.Text) : Theme.Muted;
            using (Pen pen = new Pen(c, Math.Max(1.4f, Ui.PF(1.4f))))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                float cx = Width / 2f, cy = Height / 2f, s = Ui.PF(5f);
                if (IsClose)
                {
                    g.DrawLine(pen, cx - s, cy - s, cx + s, cy + s);
                    g.DrawLine(pen, cx + s, cy - s, cx - s, cy + s);
                }
                else g.DrawLine(pen, cx - s, cy, cx + s, cy);
            }
        }
    }

    public class ToggleSwitch : Control
    {
        private bool on;
        public event EventHandler CheckedChanged;
        public bool Checked
        {
            get { return on; }
            set { if (on != value) { on = value; Invalidate(); } }
        }
        public ToggleSwitch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            TabStop = false;
        }
        protected override void OnClick(EventArgs e)
        {
            on = !on;
            Invalidate();
            if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            base.OnClick(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            float h = Height - 1f, w = Width - 1f;
            RectangleF track = new RectangleF(0.5f, 0.5f, w, h);
            using (GraphicsPath p = Draw.Round(track, h / 2f))
            {
                using (SolidBrush b = new SolidBrush(on ? Theme.Accent : Color.FromArgb(52, 60, 78))) g.FillPath(b, p);
            }
            float d = h - 4f;
            float x = on ? w - d - 2f : 2f;
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, x, 2f, d, d);
        }
    }

    public class HotkeyBox : Control
    {
        private string value = "";
        private bool capturing;
        public string Value
        {
            get { return value; }
            set { this.value = value ?? ""; Invalidate(); }
        }
        public bool Capturing
        {
            get { return capturing; }
            set { if (capturing != value) { capturing = value; Invalidate(); } }
        }
        private bool hover;
        private Font fBig = new Font("Segoe UI Semibold", 14f);
        private Font fSmall = new Font("Segoe UI", 9.5f);
        public event EventHandler CaptureRequested;

        public HotkeyBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            BackColor = Theme.Card;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e)
        {
            if (CaptureRequested != null) CaptureRequested(this, EventArgs.Empty);
            base.OnClick(e);
        }
        protected override bool IsInputKey(Keys keyData) { return true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF r = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
            Color border = capturing ? Theme.Accent : (hover ? Color.FromArgb(74, 86, 112) : Theme.Border);
            using (GraphicsPath p = Draw.Round(r, Ui.PF(10)))
            {
                using (SolidBrush b = new SolidBrush(Theme.Field)) g.FillPath(b, p);
                using (Pen pen = new Pen(border, capturing ? 1.8f : 1f)) g.DrawPath(pen, p);
            }
            string txt = capturing ? "Appuie sur une combinaison..." : value;
            Font f = capturing ? fSmall : fBig;
            Color c = capturing ? Theme.Muted : Theme.Text;
            TextRenderer.DrawText(g, txt, f, new Rectangle(0, 0, Width, Height), c,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }
    }
}
