using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ResSnap
{
    public partial class MainForm
    {
        // ---------- State / detection ----------

        private void LoadState()
        {
            loadingUi = true;
            displays = Native.GetDisplays();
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
                lblAValue.Text = "Aucun écran détecté";
            }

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
            if (displays.Count == 0) { profileA = null; lblAValue.Text = "Aucun écran détecté"; lblADisplay.Text = ""; return; }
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
            if (displays.Count == 0) { Status("Aucun écran actif détecté.", Theme.Red); return; }
            string keep = SelectedDevice();
            RebuildScreenCombo(keep);
            if (cbScreen.SelectedIndex < 0 && cbScreen.Items.Count > 0) cbScreen.SelectedIndex = 0;
            Status(inB ? "Liste des écrans actualisée." : "Profil A actualisé.", Theme.Green);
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
            int sel = 0;
            if (useSaved && cfg.BWidth > 0)
            {
                int idx = resolutions.IndexOf(new Size(cfg.BWidth, cfg.BHeight));
                if (idx >= 0) sel = idx;
            }
            if (resolutions.Count > 0) cbRes.SelectedIndex = sel;
            filling = false;
            FillHz(useSaved);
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
            int ri = cbRes.SelectedIndex, hi = cbHz.SelectedIndex;
            if (d == null || ri < 0 || ri >= resolutions.Count || hi < 0) return null;
            int hz;
            if (!int.TryParse(cbHz.Items[hi].ToString().Replace(" Hz", ""), out hz)) return null;
            Size r = resolutions[ri];
            ModeInfo m = new ModeInfo();
            m.W = r.Width;
            m.H = r.Height;
            m.Hz = hz;
            m.Device = d.Device;
            m.Name = d.Name;
            return m;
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
            if (m == null) { Status("Choisis un profil B valide.", Theme.Amber); return; }
            int r = Native.ChangeMode(m.Device, m.W, m.H, m.Hz);
            if (r != 0) { Status("Profil B refusé par Windows (code " + r + ").", Theme.Red); return; }
            inB = true;
            UpdateStateUI();
            Status("Profil B appliqué : " + m.W + " × " + m.H + " · " + m.Hz + " Hz.", Theme.Green);
            if (cfg.AutoReturn) StartConfirm();
        }

        private void GoToA(bool auto)
        {
            if (confirming) StopConfirm();
            if (profileA == null) { Status("Profil A indisponible.", Theme.Red); return; }
            int r = Native.ChangeMode(profileA.Device, profileA.W, profileA.H, profileA.Hz);
            inB = false;
            UpdateStateUI();
            if (r != 0) Status("Retour à A impossible (code " + r + ").", Theme.Red);
            else Status(auto ? "Retour automatique vers A." : "Profil A restauré.", auto ? Theme.Amber : Theme.Green);
        }

        private void UpdateStateUI()
        {
            lblActive.Text = inB ? "Profil actif : B" : "Profil actif : A";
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
            Status("Profil B conservé. Raccourci pour revenir à A.", Theme.Green);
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
                case 0x0D: return "Entrée";
                case 0x08: return "Retour";
                case 0x20: return "Espace";
                case 0x09: return "Tab";
                case 0x25: return "Flèche gauche";
                case 0x26: return "Flèche haut";
                case 0x27: return "Flèche droite";
                case 0x28: return "Flèche bas";
                case 0x2D: return "Inser";
                case 0x2E: return "Suppr";
                case 0x24: return "Début";
                case 0x23: return "Fin";
                case 0x21: return "Page préc.";
                case 0x22: return "Page suiv.";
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
            if ((mods & Native.MOD_SHIFT) != 0) parts.Add("Maj");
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
                Status("Ajoute Ctrl, Alt ou Maj (ou utilise F1 à F24).", Theme.Amber);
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
                lblHotkeyState.Text = "●  Actif";
                lblHotkeyState.ForeColor = Theme.Green;
                if (!initial) Status("Raccourci " + hotkeyBox.Value + " activé.", Theme.Green);
            }
            else
            {
                if (activeVk != 0) Native.RegisterHotKey(Handle, HOTKEY_ID, activeMods | Native.MOD_NOREPEAT, activeVk);
                if (activeVk != 0)
                {
                    hotkeyBox.Value = HotkeyText(activeMods, activeVk);
                    lblHotkeyState.Text = "●  Actif";
                    lblHotkeyState.ForeColor = Theme.Green;
                }
                else
                {
                    hotkeyBox.Value = HotkeyText(mods, vk);
                    lblHotkeyState.Text = "●  Indisponible";
                    lblHotkeyState.ForeColor = Theme.Amber;
                }
                Status("Raccourci déjà utilisé ou refusé par Windows.", Theme.Red);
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
            Status("Appuie sur une combinaison (Échap pour annuler).", Theme.Amber);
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
                Status("Saisie annulée.", Theme.Muted);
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
