using System;
using System.Collections.Generic;
using System.IO;

namespace ResSnap
{
    public class AppRule
    {
        public string Exe = "";
        public string Device = "";
        public int W, H, Hz;
        public override string ToString()
        {
            return Exe + "   →   " + W + " × " + H + " · " + Hz + " Hz";
        }
    }

    public class Settings
    {
        public string Language = "";
        public List<AppRule> Apps = new List<AppRule>();
        public string BDisplay = "";
        public int BWidth = 0;
        public int BHeight = 0;
        public int BHz = 0;
        public int Mods = 0;
        public int Vk = 0x77; // F8
        public bool AutoReturn = true;
        public int AutoReturnSeconds = 10;
        public bool RestoreOnClose = true;
        public bool StartWithWindows = true;

        public static string Dir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ResSnap"); }
        }

        public static string FilePath
        {
            get { return Path.Combine(Dir, "settings.ini"); }
        }

        private static string LegacyPath
        {
            get { return Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Spliter"), "settings.ini"); }
        }

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                string path = FilePath;
                if (!File.Exists(path) && File.Exists(LegacyPath)) path = LegacyPath;
                if (!File.Exists(path)) return s;
                foreach (string raw in File.ReadAllLines(path))
                {
                    string line = raw.Trim();
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    int n;
                    switch (k)
                    {
                        case "BDisplay": s.BDisplay = v; break;
                        case "BWidth": if (int.TryParse(v, out n)) s.BWidth = n; break;
                        case "BHeight": if (int.TryParse(v, out n)) s.BHeight = n; break;
                        case "BHz": if (int.TryParse(v, out n)) s.BHz = n; break;
                        case "Mods": if (int.TryParse(v, out n)) s.Mods = n; break;
                        case "Vk": if (int.TryParse(v, out n)) s.Vk = n; break;
                        case "AutoReturn": s.AutoReturn = (v == "1"); break;
                        case "AutoReturnSeconds": if (int.TryParse(v, out n) && n >= 1 && n <= 300) s.AutoReturnSeconds = n; break;
                        case "RestoreOnClose": s.RestoreOnClose = (v == "1"); break;
                        case "StartWithWindows": s.StartWithWindows = (v == "1"); break;
                        case "Language": s.Language = v; break;
                        case "App":
                        {
                            string[] p = v.Split('|');
                            if (p.Length == 5)
                            {
                                AppRule a = new AppRule();
                                a.Exe = p[0];
                                a.Device = p[1];
                                if (!int.TryParse(p[2], out a.W) || !int.TryParse(p[3], out a.H) || !int.TryParse(p[4], out a.Hz)) continue;
                                if (a.Exe.Length == 0 || a.W <= 0 || a.H <= 0 || a.Hz <= 0) continue;
                                s.Apps.Add(a);
                            }
                            break;
                        }
                    }
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                if (!Directory.Exists(Dir)) Directory.CreateDirectory(Dir);
                List<string> lines = new List<string>();
                lines.Add("BDisplay=" + BDisplay);
                lines.Add("BWidth=" + BWidth.ToString());
                lines.Add("BHeight=" + BHeight.ToString());
                lines.Add("BHz=" + BHz.ToString());
                lines.Add("Mods=" + Mods.ToString());
                lines.Add("Vk=" + Vk.ToString());
                lines.Add("AutoReturn=" + (AutoReturn ? "1" : "0"));
                lines.Add("AutoReturnSeconds=" + AutoReturnSeconds.ToString());
                lines.Add("RestoreOnClose=" + (RestoreOnClose ? "1" : "0"));
                lines.Add("StartWithWindows=" + (StartWithWindows ? "1" : "0"));
                lines.Add("Language=" + Language);
                foreach (AppRule a in Apps)
                    lines.Add("App=" + a.Exe + "|" + a.Device + "|" + a.W + "|" + a.H + "|" + a.Hz);
                File.WriteAllLines(FilePath, lines.ToArray());
            }
            catch { }
        }
    }

    public static class Startup
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "ResSnap";
        private const string OldValueName = "Spliter";

        public static void Apply(bool enable)
        {
            try
            {
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return;
                    k.DeleteValue(OldValueName, false);
                    if (enable) k.SetValue(ValueName, "\"" + System.Windows.Forms.Application.ExecutablePath + "\" --tray");
                    else k.DeleteValue(ValueName, false);
                }
            }
            catch { }
        }
    }
}
