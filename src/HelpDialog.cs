using System;
using System.Drawing;
using System.Windows.Forms;

namespace ResSnap
{
    // Modal help window: a short explanation of every section in the current language.
    public class HelpDialog : Form
    {
        public HelpDialog()
        {
            Text = Lang.T("help_title");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            AutoScaleMode = AutoScaleMode.None;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            ClientSize = new Size(Ui.P(500), Ui.P(604));
            Font = new Font("Segoe UI", 9f);

            Label lblTitle = new Label();
            lblTitle.Text = "ResSnap  ·  " + Lang.T("help_title");
            lblTitle.Font = new Font("Segoe UI Semibold", 12f);
            lblTitle.ForeColor = Theme.Text;
            lblTitle.BackColor = Theme.Bg;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(Ui.P(20), Ui.P(18));
            Controls.Add(lblTitle);

            Panel body = new Panel();
            body.Bounds = new Rectangle(Ui.P(20), Ui.P(58), Ui.P(460), Ui.P(480));
            body.BackColor = Theme.Bg;
            body.AutoScroll = true;
            Controls.Add(body);

            string[,] sections = new string[,]
            {
                { "help_sec_a", "help_a" },
                { "help_sec_b", "help_b" },
                { "help_sec_hotkey", "help_hotkey" },
                { "help_sec_apps", "help_apps" },
                { "help_sec_safety", "help_safety" }
            };
            Font fHead = new Font("Segoe UI Semibold", 9.5f);
            Font fBody = new Font("Segoe UI", 9f);
            Color bodyColor = Color.FromArgb(205, 212, 226);
            int y = Ui.P(4);
            int textW = Ui.P(424);

            for (int i = 0; i < sections.GetLength(0); i++)
            {
                Label h = new Label();
                h.Text = Lang.T(sections[i, 0]);
                h.Font = fHead;
                h.ForeColor = Theme.Accent;
                h.BackColor = Theme.Bg;
                h.AutoSize = true;
                h.UseMnemonic = false;
                h.Location = new Point(Ui.P(4), y);
                body.Controls.Add(h);
                y += Ui.P(24);

                string text = Lang.T(sections[i, 1]);
                Size sz = TextRenderer.MeasureText(text, fBody, new Size(textW, int.MaxValue), TextFormatFlags.WordBreak);
                Label b = new Label();
                b.Text = text;
                b.Font = fBody;
                b.ForeColor = bodyColor;
                b.BackColor = Theme.Bg;
                b.AutoSize = false;
                b.UseMnemonic = false;
                b.Bounds = new Rectangle(Ui.P(4), y, textW, sz.Height + Ui.P(2));
                body.Controls.Add(b);
                y += sz.Height + Ui.P(18);
            }

            FlatButton btnClose = new FlatButton();
            btnClose.Kind = FlatButton.Style.Primary;
            btnClose.BackColor = Theme.Bg;
            btnClose.Text = Lang.T("help_close");
            btnClose.Bounds = new Rectangle(Ui.P(380), Ui.P(556), Ui.P(100), Ui.P(32));
            btnClose.Click += delegate { Close(); };
            Controls.Add(btnClose);

            KeyPreview = true;
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) Close();
            };
        }
    }
}
