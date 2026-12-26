using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ResSnap
{
    public partial class MainForm
    {
        private bool customB;
        private int lastResIndex;

        // ---------- State / detection ----------

        private void LoadState()
        {
            loadingUi = true;
            displays = Native.GetDisplays();
            baseModes = new List<DisplayInfo>();
            foreach (DisplayInfo d0 in displays)
            {
                DisplayInfo b = new DisplayInfo();
                b.Device = d0.Device;
                b.Name = d0.Name;
                b.W = d0.W;
                b.H = d0.H;
                b.Hz = d0.Hz;
                b.Primary = d0.Primary;
                baseModes.Add(b);
            }
            if (displays.Count > 0)
            {
                DisplayInfo p = displays.Find(delegate(DisplayInfo x) { return x.Primary; });
                if (p == null) p = displays[0];
                profileA = p;
                lblAValue.Text = p.W + " × " + p.H + "  ·  " + p.Hz + " Hz";
                lblADisplay.Text = p.Name;
                foreach (DisplayInfo d in displays) cbScreen.Items.Add(d);
                DisplayInfo target = displays.Find(delegate(DisplayInfo x) { return x.Device == cfg.BDisplay; });
                bool useSaved = target != null;
                if (target == null) target = p;
                cbScreen.SelectedIndex = displays.IndexOf(target);
                LoadModesForDisplay(target, useSaved);
            }
            else
            {
                lblAValue.Text = Lang.T("no_display");
            }

            int li = Lang.IndexOf(Lang.Code);
            if (li < 0) li = 1;
            cbLang.SelectedIndex = li;

            togAuto.Checked = cfg.AutoReturn;
            togRestore.Checked = cfg.RestoreOnClose;
            togStart.Checked = cfg.StartWithWindows;
            Startup.Apply(cfg.StartWithWindows);
            int[] secs = new int[] { 3, 5, 10, 15, 20, 30, 60 };
            foreach (int s in secs) cbSeconds.Items.Add(s + " s");
            int si = Array.IndexOf(secs, cfg.AutoReturnSeconds);
            if (si < 0) { cbSeconds.Items.Add(cfg.AutoReturnSeconds + " s"); si = cbSeconds.Items.Count - 1; }
            cbSeconds.SelectedIndex = si;
            cbSeconds.Enabled = cfg.AutoReturn;
            loadingUi = false;
            if (displays.Count > 0) SaveCfgFromUi();

            RefreshAppList(null);
            foreach (AppRule r in cfg.Apps) appRunning[r.Exe] = IsAppRunning(r.Exe);
            appTimer.Start();

            if (cfg.Vk != 0)
            {
                hotkeyBox.Value = HotkeyText(cfg.Mods, cfg.Vk);
                TrySetHotkey(cfg.Mods, cfg.Vk, true);
            }
            UpdateStateUI();
        }

        private void DetectA()
        {
            displays = Native.GetDisplays();
            if (displays.Count == 0) { profileA = null; lblAValue.Text = Lang.T("no_display"); lblADisplay.Text = ""; return; }
            DisplayInfo p = displays.Find(delegate(DisplayInfo x) { return x.Primary; });
            if (p == null) p = displays[0];
            profileA = p;
            lblAValue.Text = p.W + " × " + p.H + "  ·  " + p.Hz + " Hz";
            lblADisplay.Text = p.Name;
        }

        private string SelectedDevice()
        {
            DisplayInfo d = cbScreen.SelectedItem as DisplayInfo;
            return d != null ? d.Device : null;
        }

        private void RebuildScreenCombo(string selectDevice)
        {
            filling = true;
            cbScreen.Items.Clear();
            foreach (DisplayInfo d in displays) cbScreen.Items.Add(d);
            int idx = -1;
            for (int i = 0; i < displays.Count; i++)
                if (displays[i].Device == selectDevice) { idx = i; break; }
            if (idx >= 0) cbScreen.SelectedIndex = idx;
            filling = false;
        }

        private void RefreshA()
        {
            if (!inB) DetectA(); else displays = Native.GetDisplays();
            if (displays.Count == 0) { Status(Lang.T("st_no_display"), Theme.Red); return; }
            string keep = SelectedDevice();
            RebuildScreenCombo(keep);
            if (cbScreen.SelectedIndex < 0 && cbScreen.Items.Count > 0) cbScreen.SelectedIndex = 0;
            Status(inB ? Lang.T("st_refreshed_b") : Lang.T("st_refreshed_a"), Theme.Green);
        }

        // ---------- Profile B selection ----------

        private void ScreenChanged()
        {
            DisplayInfo d = cbScreen.SelectedItem as DisplayInfo;
            if (d == null) return;
            LoadModesForDisplay(d, d.Device == cfg.BDisplay);
        }

        private void ResChanged()
        {
            DisplayInfo d = cbScreen.SelectedItem as DisplayInfo;
            int ri = cbRes.SelectedIndex;
            if (d != null && ri == resolutions.Count)
            {
                int defW = cfg.BWidth > 0 ? cfg.BWidth : (profileA != null ? profileA.W : 1920);
                int defH = cfg.BHeight > 0 ? cfg.BHeight : (profileA != null ? profileA.H : 1080);
                int defHz = cfg.BHz > 0 ? cfg.BHz : (profileA != null ? profileA.Hz : 60);
                int rw, rh, rhz;
                if (!PickResolution(d.Device, Lang.T("dlg_title_b"), defW, defH, defHz, out rw, out rh, out rhz))
                {
                    filling = true;
                    cbRes.SelectedIndex = lastResIndex;
                    filling = false;
                    return;
                }
                customB = true;
                cfg.BWidth = rw;
                cfg.BHeight = rh;
                cfg.BHz = rhz;
                SaveCfg();
                cbRes.Items[resolutions.Count] = new CustomResItem(rw, rh, rhz);
                cbRes.Invalidate();
                FillHzCustom();
                Status(Lang.F("st_custom_set", rw, rh, rhz), Theme.Green);
                return;
            }
            customB = false;
            lastResIndex = ri;
            FillHz(false);
        }

        private void LoadModesForDisplay(DisplayInfo d, bool useSaved)
        {
            filling = true;
            currentModes = Native.GetModes(d.Device);
            resolutions = new List<Size>();
            foreach (ModeInfo m in currentModes)
            {
                Size s = new Size(m.W, m.H);
                bool exists = false;
                foreach (Size r in resolutions) if (r == s) { exists = true; break; }
                if (!exists) resolutions.Add(s);
            }
            resolutions.Sort(delegate(Size a, Size b)
            {
                int c = (b.Width * b.Height).CompareTo(a.Width * a.Height);
                if (c != 0) return c;
                c = b.Width.CompareTo(a.Width);
                if (c != 0) return c;
                return b.Height.CompareTo(a.Height);
            });
            cbRes.Items.Clear();
            foreach (Size r in resolutions) cbRes.Items.Add(r.Width + " × " + r.Height);
            cbRes.Items.Add(new CustomResItem());
            int sel = 0;
            bool custom = false;
            if (useSaved && cfg.BWidth > 0)
            {
                int idx = resolutions.IndexOf(new Size(cfg.BWidth, cfg.BHeight));
                if (idx >= 0) sel = idx;
                else
                {
                    sel = resolutions.Count;
                    custom = true;
                    cbRes.Items[sel] = new CustomResItem(cfg.BWidth, cfg.BHeight, cfg.BHz);
                }
            }
            if (cbRes.Items.Count > 0) cbRes.SelectedIndex = sel;
            lastResIndex = custom ? 0 : sel;
            filling = false;
            customB = custom;
            if (custom) FillHzCustom(); else FillHz(useSaved);
        }

        private void FillHzCustom()
        {
            filling = true;
            cbHz.Items.Clear();
            cbHz.Items.Add(cfg.BHz + " Hz");
            cbHz.SelectedIndex = 0;
            filling = false;
        }

        private void FillHz(bool useSaved)
        {
            filling = true;
            cbHz.Items.Clear();
            List<int> hzs = new List<int>();
            int ri = cbRes.SelectedIndex;
            if (ri >= 0 && ri < resolutions.Count)
            {
                Size r = resolutions[ri];
                foreach (ModeInfo m in currentModes)
                    if (m.W == r.Width && m.H == r.Height && !hzs.Contains(m.Hz)) hzs.Add(m.Hz);
            }
            hzs.Sort(delegate(int a, int b) { return b.CompareTo(a); });
            foreach (int hz in hzs) cbHz.Items.Add(hz + " Hz");
            int sel = 0;
            if (useSaved)
            {
                int idx = hzs.IndexOf(cfg.BHz);
                if (idx >= 0) sel = idx;
            }
            if (hzs.Count > 0) cbHz.SelectedIndex = sel;
            filling = false;
            SaveCfgFromUi();
        }

        private void SaveCfg()
        {
            if (loadingUi) return;
            cfg.Save();
        }

        private void SaveCfgFromUi()
        {
            if (loadingUi) return;
            DisplayInfo d = cbScreen.SelectedItem as DisplayInfo;
            if (d != null) cfg.BDisplay = d.Device;
            int ri = cbRes.SelectedIndex;
            if (ri >= 0 && ri < resolutions.Count)
            {
                cfg.BWidth = resolutions[ri].Width;
                cfg.BHeight = resolutions[ri].Height;
            }
            int hi = cbHz.SelectedIndex;
            if (hi >= 0)
            {
                int hz;
                if (int.TryParse(cbHz.Items[hi].ToString().Replace(" Hz", ""), out hz)) cfg.BHz = hz;
            }
            cfg.Save();
        }

        private ModeInfo SelectedBMode()
        {
            DisplayInfo d = cbScreen.SelectedItem as DisplayInfo;
            if (d == null) return null;
            int ri = cbRes.SelectedIndex, hi = cbHz.SelectedIndex;
            ModeInfo m = new ModeInfo();
            m.Device = d.Device;
            m.Name = d.Name;
            if (customB && ri == resolutions.Count)
            {
                if (cfg.BWidth <= 0 || cfg.BHeight <= 0 || cfg.BHz <= 0) return null;
                m.W = cfg.BWidth;
                m.H = cfg.BHeight;
                m.Hz = cfg.BHz;
                return m;
            }
            if (ri < 0 || ri >= resolutions.Count || hi < 0) return null;
            int hz;
            if (!int.TryParse(cbHz.Items[hi].ToString().Replace(" Hz", ""), out hz)) return null;
            Size r = resolutions[ri];
            m.W = r.Width;
            m.H = r.Height;
            m.Hz = hz;
            return m;
        }

        // ---------- Applications bound to a resolution ----------

        private bool PickResolution(string device, string title, int w, int h, int hz, out int rw, out int rh, out int rhz)
        {
            rw = w; rh = h; rhz = hz;
            List<ModeInfo> modes;
            DisplayInfo cur = cbScreen.SelectedItem as DisplayInfo;
            if (cur != null && cur.Device == device) modes = currentModes;
            else modes = string.IsNullOrEmpty(device) ? currentModes : Native.GetModes(device);
            using (ResolutionDialog dlg = new ResolutionDialog(title, modes, w, h, hz))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return false;
                rw = dlg.ResW;
                rh = dlg.ResH;
                rhz = dlg.ResHz;
                return true;
            }
        }

        private void RefreshAppList(string selectExe)
        {
            appList.BeginUpdate();
            appList.Items.Clear();
            foreach (AppRule r in cfg.Apps) appList.Items.Add(r);
            int idx = -1;
            if (selectExe != null)
            {
                for (int i = 0; i < cfg.Apps.Count; i++)
                    if (string.Equals(cfg.Apps[i].Exe, selectExe, StringComparison.OrdinalIgnoreCase)) { idx = i; break; }
            }
            if (idx >= 0) appList.SelectedIndex = idx;
            appList.EndUpdate();
            appList.Invalidate();
        }

        private void AddApp()
        {
            DisplayInfo d = cbScreen.SelectedItem as DisplayInfo;
            if (d == null) { Status(Lang.T("st_pick_b"), Theme.Amber); return; }
            int defW = cfg.BWidth, defH = cfg.BHeight, defHz = cfg.BHz;
            if (defW <= 0 || defH <= 0 || defHz <= 0)
            {
                ModeInfo bm = SelectedBMode();
                if (bm != null) { defW = bm.W; defH = bm.H; defHz = bm.Hz; }
            }
            string exe;
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = Lang.T("apps_pick_title");
                dlg.Filter = Lang.T("apps_pick_filter");
                dlg.CheckFileExists = true;
                try { dlg.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles); } catch { }
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                exe = Path.GetFileName(dlg.FileName);
            }
            if (string.IsNullOrEmpty(exe)) return;
            AppRule rule = cfg.Apps.Find(delegate(AppRule r) { return string.Equals(r.Exe, exe, StringComparison.OrdinalIgnoreCase); });
            bool updated = rule != null;
            if (updated)
            {
                defW = rule.W;
                defH = rule.H;
                defHz = rule.Hz;
            }
            int rw, rh, rhz;
            if (!PickResolution(d.Device, Lang.F("dlg_title_app", exe), defW, defH, defHz, out rw, out rh, out rhz)) return;
            if (!updated)
            {
                rule = new AppRule();
                rule.Exe = exe;
                cfg.Apps.Add(rule);
            }
            rule.Device = d.Device;
            rule.W = rw;
            rule.H = rh;
            rule.Hz = rhz;
            cfg.Save();
            appRunning[exe] = IsAppRunning(exe);
            RefreshAppList(exe);
            Status(updated ? Lang.F("st_app_updated", exe) : Lang.F("st_app_added", exe, rw, rh, rhz), Theme.Green);
        }

        private void EditApp()
        {
            int i = appList.SelectedIndex;
            if (i < 0 || i >= cfg.Apps.Count) return;
            AppRule rule = cfg.Apps[i];
            string device = rule.Device;
            if (string.IsNullOrEmpty(device))
            {
                DisplayInfo d = cbScreen.SelectedItem as DisplayInfo;
                device = d != null ? d.Device : null;
            }
            int rw, rh, rhz;
            if (!PickResolution(device, Lang.F("dlg_title_app", rule.Exe), rule.W, rule.H, rule.Hz, out rw, out rh, out rhz)) return;
            rule.W = rw;
            rule.H = rh;
            rule.Hz = rhz;
            if (!string.IsNullOrEmpty(device)) rule.Device = device;
            cfg.Save();
            RefreshAppList(rule.Exe);
            Status(Lang.F("st_app_updated", rule.Exe), Theme.Green);
        }

        private void RemoveApp()
        {
            int i = appList.SelectedIndex;
            if (i < 0 || i >= cfg.Apps.Count) return;
            string exe = cfg.Apps[i].Exe;
            AppRule removed = cfg.Apps[i];
            cfg.Apps.RemoveAt(i);
            cfg.Save();
            appRunning.Remove(exe);
            RestoreAppMode(exe, removed.Device);
            RefreshAppList(null);
            Status(Lang.F("st_app_removed", exe), Theme.Muted);
        }

        private static bool IsAppRunning(string exe)
        {
            try
            {
                string name = Path.GetFileNameWithoutExtension(exe);
                if (string.IsNullOrEmpty(name)) return false;
                Process[] list = Process.GetProcessesByName(name);
                bool any = list.Length > 0;
                foreach (Process p in list) p.Dispose();
                return any;
            }
            catch { return false; }
        }

        private void AppTick(object sender, EventArgs e)
        {
            foreach (AppRule r in cfg.Apps)
            {
                bool now = IsAppRunning(r.Exe);
                bool before;
                if (!appRunning.TryGetValue(r.Exe, out before)) before = false;
                appRunning[r.Exe] = now;
                if (now && !before) ApplyAppRule(r);
                else if (!now && before) RestoreAppMode(r.Exe, r.Device);
            }
        }

        private void ApplyAppRule(AppRule r)
        {
            if (Native.IsCurrentMode(r.Device, r.W, r.H, r.Hz)) return;
            ModeInfo prev = Native.GetCurrentMode(r.Device);
            int res = Native.ChangeMode(r.Device, r.W, r.H, r.Hz);
            if (res != 0) Status(Lang.F("st_app_failed", r.Exe, res), Theme.Red);
            else
            {
                if (prev != null) appPrevModes[r.Exe] = prev;
                Status(Lang.F("st_app_applied", r.Exe, r.W, r.H, r.Hz), Theme.Green);
            }
        }

        private void RestoreAppMode(string exe, string device)
        {
            ModeInfo prev;
            if (!appPrevModes.TryGetValue(exe, out prev)) return;
            appPrevModes.Remove(exe);
            if (prev == null) return;
            string dev = string.IsNullOrEmpty(prev.Device) ? device : prev.Device;
            if (string.IsNullOrEmpty(dev)) return;
            if (Native.IsCurrentMode(dev, prev.W, prev.H, prev.Hz)) return;
            int res = Native.ChangeMode(dev, prev.W, prev.H, prev.Hz);
            if (res != 0) Status(Lang.F("st_app_restore_failed", exe, res), Theme.Red);
            else Status(Lang.F("st_app_restored", exe, prev.W, prev.H, prev.Hz), Theme.Green);
        }

        // ---------- Toggle A <-> B ----------

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312 && m.WParam.ToInt32() == HOTKEY_ID)
            {
                OnHotkeyPressed();
                return;
            }
            base.WndProc(ref m);
        }

        private void OnHotkeyPressed()
        {
            if (confirming) { RevertFromConfirm(); return; }
            long now = sw.ElapsedMilliseconds;
            if (now - lastToggleMs < 400) return;
            lastToggleMs = now;
            if (inB) GoToA(false); else GoToB();
        }

        private void GoToB()
        {
            ModeInfo m = SelectedBMode();
            if (m == null) { Status(Lang.T("st_pick_b"), Theme.Amber); return; }
            int r = Native.ChangeMode(m.Device, m.W, m.H, m.Hz);
            if (r != 0) { Status(Lang.F("st_b_refused", r), Theme.Red); return; }
            inB = true;
            UpdateStateUI();
            Status(Lang.F("st_b_applied", m.W, m.H, m.Hz), Theme.Green);
            if (cfg.AutoReturn) StartConfirm();
        }

        private void GoToA(bool auto)
        {
            if (confirming) StopConfirm();
            if (profileA == null) { Status(Lang.T("st_a_unavailable"), Theme.Red); return; }
            int r = Native.ChangeMode(profileA.Device, profileA.W, profileA.H, profileA.Hz);
            inB = false;
            UpdateStateUI();
            if (r != 0) Status(Lang.F("st_a_failed", r), Theme.Red);
            else Status(auto ? Lang.T("st_a_auto") : Lang.T("st_a_done"), auto ? Theme.Amber : Theme.Green);
        }

        private void UpdateStateUI()
        {
            lblActive.Text = inB ? Lang.T("active_b") : Lang.T("active_a");
            lblActive.ForeColor = inB ? Theme.Green : Theme.Accent;
            cardA.SetActive(!inB);
            cardB.SetActive(inB);
        }

        private void Status(string text, Color color)
        {
            lblStatus.Text = text;
            lblStatus.ForeColor = color;
        }

        // ---------- Confirmation / auto-return ----------

        private void EnsureOverlay()
        {
            if (overlay != null) return;
            overlay = new ConfirmOverlay();
            overlay.KeepClicked += delegate { KeepB(); };
            overlay.RevertClicked += delegate { RevertFromConfirm(); };
        }

        private void StartConfirm()
        {
            confirming = true;
            confirmMs = cfg.AutoReturnSeconds * 1000;
            EnsureOverlay();
            overlay.SetCountdown((confirmMs + 999) / 1000);
            overlay.ShowOverlay(this);
            hookMode = HookMode.Confirm;
            if (hookId == IntPtr.Zero) InstallHook(HookMode.Confirm);
            confirmTimer.Start();
        }

        private void StopConfirm()
        {
            confirming = false;
            confirmTimer.Stop();
            if (overlay != null) overlay.Hide();
            UninstallHook();
        }

        private void ConfirmTick(object sender, EventArgs e)
        {
            if (!confirming) { confirmTimer.Stop(); return; }
            confirmMs -= confirmTimer.Interval;
            if (confirmMs <= 0) { RevertFromConfirm(); return; }
            if (overlay != null) overlay.SetCountdown((confirmMs + 999) / 1000);
        }

        private void KeepB()
        {
            if (!confirming) return;
            StopConfirm();
            Status(Lang.T("st_b_kept"), Theme.Green);
        }

        private void RevertFromConfirm()
        {
            if (!confirming) return;
            StopConfirm();
            GoToA(true);
        }

        // ---------- Hotkey registration ----------

        private bool IsFunctionKey(int vk) { return vk >= 0x70 && vk <= 0x87; }

        private int CurrentMods()
        {
            int m = 0;
            if ((Native.GetAsyncKeyState(0x11) & 0x8000) != 0 || (Native.GetAsyncKeyState(0xA2) & 0x8000) != 0 || (Native.GetAsyncKeyState(0xA3) & 0x8000) != 0) m |= Native.MOD_CONTROL;
            if ((Native.GetAsyncKeyState(0x12) & 0x8000) != 0 || (Native.GetAsyncKeyState(0xA4) & 0x8000) != 0 || (Native.GetAsyncKeyState(0xA5) & 0x8000) != 0) m |= Native.MOD_ALT;
            if ((Native.GetAsyncKeyState(0x10) & 0x8000) != 0 || (Native.GetAsyncKeyState(0xA0) & 0x8000) != 0 || (Native.GetAsyncKeyState(0xA1) & 0x8000) != 0) m |= Native.MOD_SHIFT;
            if ((Native.GetAsyncKeyState(0x5B) & 0x8000) != 0 || (Native.GetAsyncKeyState(0x5C) & 0x8000) != 0) m |= Native.MOD_WIN;
            return m;
        }

        private static int ModsFromKeys(Keys mods)
        {
            int m = 0;
            if ((mods & Keys.Control) != 0) m |= Native.MOD_CONTROL;
            if ((mods & Keys.Alt) != 0) m |= Native.MOD_ALT;
            if ((mods & Keys.Shift) != 0) m |= Native.MOD_SHIFT;
            return m;
        }

        private string KeyName(int vk)
        {
            if (vk >= 0x70 && vk <= 0x87) return "F" + (vk - 0x6F);
            if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
            if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
            if (vk >= 0x60 && vk <= 0x69) return "Num " + (vk - 0x60);
            switch (vk)
            {
                case 0x0D: return Lang.T("k_enter");
                case 0x08: return Lang.T("k_back");
                case 0x20: return Lang.T("k_space");
                case 0x09: return "Tab";
                case 0x25: return Lang.T("k_left");
                case 0x26: return Lang.T("k_up");
                case 0x27: return Lang.T("k_right");
                case 0x28: return Lang.T("k_down");
                case 0x2D: return Lang.T("k_ins");
                case 0x2E: return Lang.T("k_del");
                case 0x24: return Lang.T("k_home");
                case 0x23: return Lang.T("k_end");
                case 0x21: return Lang.T("k_pgup");
                case 0x22: return Lang.T("k_pgdn");
                case 0xBA: return ";";
                case 0xBB: return "=";
                case 0xBC: return ",";
                case 0xBD: return "-";
                case 0xBE: return ".";
                case 0xBF: return "/";
                case 0xDB: return "[";
                case 0xDC: return "\\";
                case 0xDD: return "]";
                case 0xDE: return "²";
                case 0xC0: return "²";
            }
            return ((Keys)vk).ToString();
        }

        private string HotkeyText(int mods, int vk)
        {
            List<string> parts = new List<string>();
            if ((mods & Native.MOD_CONTROL) != 0) parts.Add("Ctrl");
            if ((mods & Native.MOD_ALT) != 0) parts.Add("Alt");
            if ((mods & Native.MOD_SHIFT) != 0) parts.Add(Lang.T("mod_shift"));
            if ((mods & Native.MOD_WIN) != 0) parts.Add("Win");
            if (vk != 0) parts.Add(KeyName(vk));
            return string.Join(" + ", parts.ToArray());
        }

        private void TrySetHotkey(int mods, int vk, bool initial)
        {
            if (vk == 0) return;
            if (mods == 0 && !IsFunctionKey(vk))
            {
                hotkeyBox.Value = activeVk != 0 ? HotkeyText(activeMods, activeVk) : "—";
                Status(Lang.T("st_mod_needed"), Theme.Amber);
                return;
            }
            if (activeVk != 0) Native.UnregisterHotKey(Handle, HOTKEY_ID);
            bool ok = Native.RegisterHotKey(Handle, HOTKEY_ID, mods | Native.MOD_NOREPEAT, vk);
            if (ok)
            {
                activeMods = mods;
                activeVk = vk;
                cfg.Mods = mods;
                cfg.Vk = vk;
                cfg.Save();
                hotkeyBox.Value = HotkeyText(mods, vk);
                SetHotkeyState(1);
                if (!initial) Status(Lang.F("st_hotkey_on", hotkeyBox.Value), Theme.Green);
            }
            else
            {
                if (activeVk != 0) Native.RegisterHotKey(Handle, HOTKEY_ID, activeMods | Native.MOD_NOREPEAT, activeVk);
                if (activeVk != 0)
                {
                    hotkeyBox.Value = HotkeyText(activeMods, activeVk);
                    SetHotkeyState(1);
                }
                else
                {
                    hotkeyBox.Value = HotkeyText(mods, vk);
                    SetHotkeyState(2);
                }
                Status(Lang.T("st_hotkey_fail"), Theme.Red);
            }
        }

        // ---------- Hotkey capture ----------

        private void BeginCapture()
        {
            if (capturing) return;
            capturing = true;
            heldMods.Clear();
            hotkeyBox.Capturing = true;
            hotkeyBox.Value = "…";
            Activate();
            hotkeyBox.Focus();
            InstallHook(HookMode.Capture);
            Status(Lang.T("st_capture_prompt"), Theme.Amber);
        }

        private int ModBit(int vk)
        {
            switch (vk)
            {
                case 0x11: case 0xA2: case 0xA3: return Native.MOD_CONTROL;
                case 0x12: case 0xA4: case 0xA5: return Native.MOD_ALT;
                case 0x10: case 0xA0: case 0xA1: return Native.MOD_SHIFT;
                case 0x5B: case 0x5C: return Native.MOD_WIN;
            }
            return 0;
        }

        private bool IsModifierVk(int vk) { return ModBit(vk) != 0; }

        private int HeldMods()
        {
            int m = 0;
            foreach (int vk in heldMods) m |= ModBit(vk);
            return m;
        }

        // While capturing, the hook swallows every key, so the system async state
        // of Ctrl/Alt/Shift is not updated. Track modifiers from the hook stream.
        private void HandleCaptureKey(int vk, bool isDown)
        {
            if (IsModifierVk(vk))
            {
                if (isDown) heldMods.Add(vk); else heldMods.Remove(vk);
                int m = HeldMods();
                hotkeyBox.Value = m == 0 ? "…" : HotkeyText(m, 0) + " + …";
                hotkeyBox.Invalidate();
                return;
            }
            if (!isDown) return;
            if (vk == 0x1B) { EndCapture(0, 0, false); return; }
            EndCapture(HeldMods(), vk, true);
        }

        private void EndCapture(int mods, int vk, bool applied)
        {
            if (!capturing) return;
            capturing = false;
            hotkeyBox.Capturing = false;
            if (confirming) hookMode = HookMode.Confirm; else UninstallHook();
            if (applied) TrySetHotkey(mods, vk, false);
            else
            {
                hotkeyBox.Value = activeVk != 0 ? HotkeyText(activeMods, activeVk) : "—";
                Status(Lang.T("st_capture_cancel"), Theme.Muted);
            }
        }

        // ---------- Low-level keyboard hook ----------

        private bool InstallHook(HookMode mode)
        {
            hookMode = mode;
            if (hookId == IntPtr.Zero)
            {
                hookProc = HookCallback;
                hookId = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, hookProc, Native.GetModuleHandle(null), 0);
            }
            return hookId != IntPtr.Zero;
        }

        private void UninstallHook()
        {
            hookMode = HookMode.None;
            if (hookId != IntPtr.Zero)
            {
                Native.UnhookWindowsHookEx(hookId);
                hookId = IntPtr.Zero;
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode < 0) return Native.CallNextHookEx(hookId, nCode, wParam, lParam);
            int msg = wParam.ToInt32();
            bool isDown = msg == 0x100 || msg == 0x104;
            bool isUp = msg == 0x101 || msg == 0x105;
            if (!isDown && !isUp) return Native.CallNextHookEx(hookId, nCode, wParam, lParam);
            int vk = System.Runtime.InteropServices.Marshal.ReadInt32(lParam);

            if (hookMode == HookMode.Capture)
            {
                try { HandleCaptureKey(vk, isDown); } catch { }
                return (IntPtr)1;
            }
            if (hookMode == HookMode.Confirm && isDown)
            {
                if (vk == 0x1B)
                {
                    try { BeginInvoke(new MethodInvoker(RevertFromConfirm)); } catch { }
                    return (IntPtr)1;
                }
                if (vk == 0x0D)
                {
                    try { BeginInvoke(new MethodInvoker(KeepB)); } catch { }
                    return (IntPtr)1;
                }
            }
            return Native.CallNextHookEx(hookId, nCode, wParam, lParam);
        }
    }
}
