using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ResSnap
{
    // Modal dialog to pick an application: a running program (open window) or a file on disk.
    public class AppPickerDialog : Form
    {
        private class ProcessItem
        {
            public string Exe;
            public string Title;
            public override string ToString()
            {
                return string.IsNullOrEmpty(Title) ? Exe : Exe + "  —  " + Title;
            }
        }

        private ListBox list;
        private FlatButton btnBrowse, btnRefresh, btnCancel, btnOk;
        private Label lblEmpty;
        public string SelectedExe;

        public AppPickerDialog()
        {
            Text = Lang.T("apps_pick_title");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            AutoScaleMode = AutoScaleMode.None;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            ClientSize = new Size(Ui.P(420), Ui.P(404));
            Font = new Font("Segoe UI", 9.5f);
            KeyPreview = true;

            Label lblTitle = MakeLabel(Lang.T("apps_pick_title"), 11f, true, Theme.Text);
            lblTitle.Location = new Point(Ui.P(18), Ui.P(14));
            Controls.Add(lblTitle);

            Label lblRunning = MakeLabel(Lang.T("apps_pick_running"), 8.5f, false, Theme.Muted);
            lblRunning.Location = new Point(Ui.P(18), Ui.P(46));
            Controls.Add(lblRunning);

            list = new ListBox();
            list.BorderStyle = BorderStyle.FixedSingle;
            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.ItemHeight = Ui.P(24);
            list.Font = new Font("Segoe UI", 9.5f);
            list.BackColor = Theme.Field;
            list.ForeColor = Theme.Text;
            list.IntegralHeight = false;
            list.HorizontalScrollbar = false;
            list.Bounds = new Rectangle(Ui.P(18), Ui.P(64), Ui.P(384), Ui.P(268));
            list.DrawItem += ListDraw;
            list.DoubleClick += delegate { Accept(); };
            Controls.Add(list);

            lblEmpty = MakeLabel(Lang.T("apps_pick_empty"), 8f, false, Theme.Muted);
            lblEmpty.Location = new Point(Ui.P(32), Ui.P(180));
            Controls.Add(lblEmpty);

            btnBrowse = MakeButton(Lang.T("apps_pick_browse"), Ui.P(18), Ui.P(348), Ui.P(112), false);
            btnBrowse.Click += delegate { Browse(); };
            btnRefresh = MakeButton(Lang.T("refresh"), Ui.P(138), Ui.P(348), Ui.P(104), false);
            btnRefresh.Click += delegate { LoadProcesses(); };
            btnCancel = MakeButton(Lang.T("dlg_cancel"), Ui.P(250), Ui.P(348), Ui.P(72), false);
            btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            btnOk = MakeButton(Lang.T("dlg_ok"), Ui.P(330), Ui.P(348), Ui.P(72), true);
            btnOk.Click += delegate { Accept(); };

            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
                else if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Accept(); }
            };

            LoadProcesses();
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

        private FlatButton MakeButton(string text, int x, int y, int w, bool primary)
        {
            FlatButton b = new FlatButton();
            if (primary) b.Kind = FlatButton.Style.Primary;
            b.BackColor = Theme.Bg;
            b.Text = text;
            b.Bounds = new Rectangle(x, y, w, Ui.P(32));
            Controls.Add(b);
            return b;
        }

        private void ListDraw(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= list.Items.Count) return;
            bool sel = (e.State & DrawItemState.Selected) != 0;
            using (SolidBrush b = new SolidBrush(sel ? Color.FromArgb(45, 62, 110) : Theme.Field))
                e.Graphics.FillRectangle(b, e.Bounds);
            Rectangle tr = new Rectangle(e.Bounds.X + Ui.P(8), e.Bounds.Y, e.Bounds.Width - Ui.P(8), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, list.Items[e.Index].ToString(), list.Font, tr, sel ? Color.White : Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        private void LoadProcesses()
        {
            List<ProcessItem> items = new List<ProcessItem>();
            Dictionary<string, bool> seen = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            int self = Process.GetCurrentProcess().Id;
            Process[] all;
            try { all = Process.GetProcesses(); }
            catch { all = new Process[0]; }
            foreach (Process p in all)
            {
                try
                {
                    if (p.Id == self || p.MainWindowHandle == IntPtr.Zero) continue;
                    string title = p.MainWindowTitle;
                    if (string.IsNullOrEmpty(title)) continue;
                    string path = "";
                    try { path = p.MainModule.FileName; } catch { }
                    string exe = string.IsNullOrEmpty(path) ? p.ProcessName + ".exe" : Path.GetFileName(path);
                    if (string.IsNullOrEmpty(exe) || seen.ContainsKey(exe)) continue;
                    seen[exe] = true;
                    ProcessItem it = new ProcessItem();
                    it.Exe = exe;
                    it.Title = title;
                    items.Add(it);
                }
                catch { }
                finally { p.Dispose(); }
            }
            items.Sort(delegate(ProcessItem a, ProcessItem b)
            {
                return string.Compare(a.Exe, b.Exe, StringComparison.OrdinalIgnoreCase);
            });
            list.BeginUpdate();
            list.Items.Clear();
            foreach (ProcessItem it in items) list.Items.Add(it);
            if (list.Items.Count > 0) list.SelectedIndex = 0;
            list.EndUpdate();
            lblEmpty.Visible = list.Items.Count == 0;
        }

        private void Browse()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = Lang.T("apps_pick_title");
                dlg.Filter = Lang.T("apps_pick_filter");
                dlg.CheckFileExists = true;
                try { dlg.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles); } catch { }
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                SelectedExe = Path.GetFileName(dlg.FileName);
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        private void Accept()
        {
            ProcessItem it = list.SelectedItem as ProcessItem;
            if (it == null) return;
            SelectedExe = it.Exe;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
