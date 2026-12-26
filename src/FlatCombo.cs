using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ResSnap
{
    // Dark, owner-drawn dropdown. Popup is a borderless list closed on outside click.
    public class FlatCombo : Control
    {
        public readonly List<object> Items = new List<object>();
        private int selected = -1;
        private bool hover;
        private Form popup;
        private ListBox list;
        private long closedAt = -10000;
        private static readonly Stopwatch clock = Stopwatch.StartNew();

        public event EventHandler SelectedIndexChanged;

        public FlatCombo()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
            Font = new Font("Segoe UI", 9.5f);
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        public int SelectedIndex
        {
            get { return selected; }
            set
            {
                int v = value;
                if (v < 0 || v >= Items.Count) v = -1;
                if (selected != v) { selected = v; Invalidate(); }
            }
        }

        public object SelectedItem
        {
            get { return (selected >= 0 && selected < Items.Count) ? Items[selected] : null; }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { if (!Enabled) ClosePopup(); Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left) return;
            if (popup != null) { ClosePopup(); return; }
            if (clock.ElapsedMilliseconds - closedAt < 180) return;
            OpenPopup();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Draw.ParentBg(this));
            RectangleF r = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
            Color border = (hover && Enabled) ? Color.FromArgb(74, 86, 112) : Theme.Border;
            Color fill = Enabled ? Theme.Field : Color.FromArgb(26, 31, 42);
            using (GraphicsPath p = Draw.Round(r, Ui.PF(8)))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                using (Pen pen = new Pen(border, 1f)) g.DrawPath(pen, p);
            }
            string txt = SelectedItem != null ? SelectedItem.ToString() : "";
            Rectangle tr = new Rectangle(Ui.P(11), 0, Width - Ui.P(36), Height);
            TextRenderer.DrawText(g, txt, Font, tr, Enabled ? Theme.Text : Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            float cx = Width - Ui.P(16), cy = Height / 2f, s = Ui.PF(4.5f);
            using (Pen pen = new Pen(Enabled ? Theme.Muted : Color.FromArgb(80, 88, 104), Ui.PF(1.6f)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLine(pen, cx - s, cy - s / 2f, cx, cy + s / 2f);
                g.DrawLine(pen, cx, cy + s / 2f, cx + s, cy - s / 2f);
            }
        }

        private void OpenPopup()
        {
            if (Items.Count == 0) return;
            int itemH = Ui.P(28);
            int h = Math.Min(Items.Count * itemH + Ui.P(12), Ui.P(264));
            popup = new Form();
            popup.FormBorderStyle = FormBorderStyle.None;
            popup.ShowInTaskbar = false;
            popup.StartPosition = FormStartPosition.Manual;
            popup.BackColor = Theme.Card;
            popup.Size = new Size(Width, h);
            using (GraphicsPath pr = Draw.Round(new RectangleF(0, 0, popup.Width, popup.Height), Ui.PF(9))) popup.Region = new Region(pr);
            popup.Paint += delegate(object s, PaintEventArgs pe)
            {
                pe.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath p = Draw.Round(new RectangleF(0.8f, 0.8f, popup.Width - 1.6f, popup.Height - 1.6f), Ui.PF(8)))
                using (Pen pen = new Pen(Color.FromArgb(74, 86, 112), 1.2f)) pe.Graphics.DrawPath(pen, p);
            };

            list = new ListBox();
            list.BorderStyle = BorderStyle.None;
            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.ItemHeight = itemH;
            list.Font = Font;
            list.BackColor = Theme.Field;
            list.ForeColor = Theme.Text;
            list.IntegralHeight = false;
            list.Bounds = new Rectangle(Ui.P(6), Ui.P(6), Width - Ui.P(12), h - Ui.P(12));
            list.Items.AddRange(Items.ToArray());
            list.DrawItem += ListDrawItem;
            if (selected >= 0 && selected < Items.Count) list.SelectedIndex = selected;
            list.MouseUp += delegate(object s, MouseEventArgs me)
            {
                int idx = list.IndexFromPoint(me.Location);
                if (idx >= 0) Choose(idx);
            };
            list.KeyDown += delegate(object s, KeyEventArgs ke)
            {
                if (ke.KeyCode == Keys.Enter)
                {
                    if (list.SelectedIndex >= 0) Choose(list.SelectedIndex); else ClosePopup();
                }
                else if (ke.KeyCode == Keys.Escape) ClosePopup();
            };
            popup.Controls.Add(list);
            popup.Deactivate += delegate { ClosePopup(); };
            popup.FormClosed += delegate { closedAt = clock.ElapsedMilliseconds; popup = null; list = null; };

            Point pt = PointToScreen(new Point(0, Height + Ui.P(4)));
            Rectangle wa = Screen.FromPoint(pt).WorkingArea;
            if (pt.Y + h > wa.Bottom) pt.Y = PointToScreen(new Point(0, 0)).Y - h - Ui.P(4);
            if (pt.X + Width > wa.Right) pt.X = wa.Right - Width;
            if (pt.X < wa.Left) pt.X = wa.Left;
            popup.Location = pt;
            popup.Show(FindForm());
            list.Focus();
        }

        private void ListDrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count) return;
            bool sel = (e.State & DrawItemState.Selected) != 0;
            using (SolidBrush b = new SolidBrush(sel ? Color.FromArgb(45, 62, 110) : Theme.Field))
                e.Graphics.FillRectangle(b, e.Bounds);
            string txt = Items[e.Index].ToString();
            Rectangle tr = new Rectangle(e.Bounds.X + Ui.P(7), e.Bounds.Y, e.Bounds.Width - Ui.P(7), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, txt, Font, tr, sel ? Color.White : Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        private void Choose(int idx)
        {
            ClosePopup();
            if (idx != selected)
            {
                selected = idx;
                Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }

        private void ClosePopup()
        {
            if (popup != null)
            {
                Form p = popup;
                popup = null;
                list = null;
                p.Close();
                p.Dispose();
            }
        }
    }
}
