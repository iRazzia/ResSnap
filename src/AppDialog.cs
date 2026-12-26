using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ResSnap
{
    // Marker item for the "Custom..." entry in the Profile B resolution list.
    public class CustomResItem
    {
        private string text;
        public CustomResItem() { }
        public CustomResItem(int w, int h, int hz)
        {
            text = Lang.T("res_custom").TrimEnd('…') + " (" + w + " × " + h + " · " + hz + " Hz)";
        }
        public override string ToString() { return text ?? Lang.T("res_custom"); }
    }

    // Modal dialog to pick a resolution (preset from the display modes or custom values).
    public class ResolutionDialog : Form
    {
        private FlatCombo cbPreset;
        private TextBox tbW, tbH, tbHz;
        private FlatButton btnOk, btnCancel;
        private Label lblError;
        private List<ModeInfo> modes;
        private List<Size> presets = new List<Size>();
        private bool filling;
        public int ResW, ResH, ResHz;

        public ResolutionDialog(string title, List<ModeInfo> sourceModes, int w, int h, int hz)
        {
            modes = sourceModes ?? new List<ModeInfo>();
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            AutoScaleMode = AutoScaleMode.None;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            ClientSize = new Size(Ui.P(384), Ui.P(258));
            Font = new Font("Segoe UI", 9.5f);
            KeyPreview = true;

            Label lblTitle = MakeLabel(title, 11f, true, Theme.Text);
            lblTitle.Location = new Point(Ui.P(18), Ui.P(14));
            Controls.Add(lblTitle);

            Label lblPreset = MakeLabel(Lang.T("dlg_preset"), 8.5f, false, Theme.Muted);
            lblPreset.Location = new Point(Ui.P(18), Ui.P(50));
            Controls.Add(lblPreset);

            foreach (ModeInfo m in modes)
            {
                Size s = new Size(m.W, m.H);
                if (!presets.Contains(s)) presets.Add(s);
            }
            presets.Sort(delegate(Size a, Size b)
            {
                int c = (b.Width * b.Height).CompareTo(a.Width * a.Height);
                if (c != 0) return c;
                c = b.Width.CompareTo(a.Width);
                if (c != 0) return c;
                return b.Height.CompareTo(a.Height);
            });

            cbPreset = new FlatCombo();
            cbPreset.BackColor = Theme.Bg;
            cbPreset.Bounds = new Rectangle(Ui.P(18), Ui.P(68), Ui.P(348), Ui.P(32));
            foreach (Size s in presets) cbPreset.Items.Add(s.Width + " × " + s.Height);
            cbPreset.SelectedIndexChanged += delegate
            {
                if (filling) return;
                int i = cbPreset.SelectedIndex;
                if (i < 0 || i >= presets.Count) return;
                Size s = presets[i];
                filling = true;
                tbW.Text = s.Width.ToString();
                tbH.Text = s.Height.ToString();
                int bestHz = 0;
                foreach (ModeInfo m in modes)
                    if (m.W == s.Width && m.H == s.Height && m.Hz > bestHz) bestHz = m.Hz;
                if (bestHz > 0) tbHz.Text = bestHz.ToString();
                filling = false;
                lblError.Text = "";
            };
            Controls.Add(cbPreset);

            AddField(Lang.T("dlg_w"), Ui.P(18), Ui.P(104), Ui.P(104), out tbW);
            AddField(Lang.T("dlg_h"), Ui.P(132), Ui.P(104), Ui.P(104), out tbH);
            AddField(Lang.T("dlg_hz"), Ui.P(246), Ui.P(120), Ui.P(120), out tbHz);

            Label lblNote = MakeLabel(Lang.T("dlg_note"), 8f, false, Theme.Muted);
            lblNote.Location = new Point(Ui.P(18), Ui.P(170));
            Controls.Add(lblNote);

            lblError = MakeLabel("", 8f, false, Theme.Red);
            lblError.Location = new Point(Ui.P(18), Ui.P(188));
            Controls.Add(lblError);

            btnCancel = new FlatButton();
            btnCancel.BackColor = Theme.Bg;
            btnCancel.Text = Lang.T("dlg_cancel");
            btnCancel.Bounds = new Rectangle(Ui.P(174), Ui.P(212), Ui.P(90), Ui.P(32));
            btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnCancel);

            btnOk = new FlatButton();
            btnOk.Kind = FlatButton.Style.Primary;
            btnOk.BackColor = Theme.Bg;
            btnOk.Text = Lang.T("dlg_ok");
            btnOk.Bounds = new Rectangle(Ui.P(276), Ui.P(212), Ui.P(90), Ui.P(32));
            btnOk.Click += delegate { TryAccept(); };
            Controls.Add(btnOk);

            filling = true;
            tbW.Text = w > 0 ? w.ToString() : "";
            tbH.Text = h > 0 ? h.ToString() : "";
            tbHz.Text = hz > 0 ? hz.ToString() : "";
            filling = false;
            SelectPresetFor(w, h);

            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
                else if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; TryAccept(); }
            };
        }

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

        private void AddField(string caption, int labelX, int boxX, int boxW, out TextBox box)
        {
            Label lb = MakeLabel(caption, 8.5f, false, Theme.Muted);
            lb.Location = new Point(labelX, Ui.P(116));
            Controls.Add(lb);
            box = new TextBox();
            box.BorderStyle = BorderStyle.FixedSingle;
            box.BackColor = Theme.Field;
            box.ForeColor = Theme.Text;
            box.Font = new Font("Segoe UI", 10f);
            box.TextAlign = HorizontalAlignment.Center;
            box.Bounds = new Rectangle(boxX, Ui.P(136), boxW, Ui.P(26));
            box.TextChanged += delegate
            {
                if (filling) return;
                lblError.Text = "";
                int v;
                int.TryParse(tbW.Text.Trim(), out v);
                int.TryParse(tbH.Text.Trim(), out v);
                SelectPresetFor(ParseInt(tbW.Text), ParseInt(tbH.Text));
            };
            Controls.Add(box);
        }

        private static int ParseInt(string text)
        {
            int v;
            if (!int.TryParse(text.Trim(), out v)) return -1;
            return v;
        }

        private void SelectPresetFor(int w, int h)
        {
            int idx = presets.IndexOf(new Size(w, h));
            cbPreset.SelectedIndex = idx;
        }

        private void TryAccept()
        {
            int w = ParseInt(tbW.Text), h = ParseInt(tbH.Text), hz = ParseInt(tbHz.Text);
            if (w < 320 || w > 16384 || h < 200 || h > 16384 || hz < 1 || hz > 1000)
            {
                lblError.Text = Lang.T("dlg_invalid");
                return;
            }
            ResW = w;
            ResH = h;
            ResHz = hz;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
