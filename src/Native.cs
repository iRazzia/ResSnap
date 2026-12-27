using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ResSnap
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public int StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion;
        public short dmDriverVersion;
        public short dmSize;
        public short dmDriverExtra;
        public int dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public int dmDisplayOrientation;
        public int dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel;
        public int dmPelsWidth;
        public int dmPelsHeight;
        public int dmDisplayFlags;
        public int dmDisplayFrequency;
        public int dmICMMethod;
        public int dmICMIntent;
        public int dmMediaType;
        public int dmDitherType;
        public int dmReserved1;
        public int dmReserved2;
        public int dmPanningWidth;
        public int dmPanningHeight;
    }

    public class DisplayInfo
    {
        public string Device = "";
        public string Name = "";
        public int W, H, Hz;
        public bool Primary;
        public override string ToString() { return Name; }
        public DisplayInfo Copy()
        {
            DisplayInfo c = new DisplayInfo();
            c.Device = Device;
            c.Name = Name;
            c.W = W;
            c.H = H;
            c.Hz = Hz;
            c.Primary = Primary;
            return c;
        }
    }

    public class ModeInfo
    {
        public int W, H, Hz;
        public string Device = "";
        public string Name = "";
    }

    public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    public static class Native
    {
        public const int ENUM_CURRENT_SETTINGS = -1;
        public const int DM_PELSWIDTH = 0x80000;
        public const int DM_PELSHEIGHT = 0x100000;
        public const int DM_DISPLAYFREQUENCY = 0x400000;
        public const uint CDS_UPDATEREGISTRY = 0x1;
        public const int MOD_ALT = 0x1;
        public const int MOD_CONTROL = 0x2;
        public const int MOD_SHIFT = 0x4;
        public const int MOD_WIN = 0x8;
        public const int MOD_NOREPEAT = 0x4000;
        public const int WH_KEYBOARD_LL = 13;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern bool EnumDisplayDevices(string lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern bool EnumDisplaySettingsEx(string lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DEVMODE devMode);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int ChangeDisplaySettingsEx(string lpszDeviceName, ref DEVMODE lpDevMode, IntPtr hwnd, uint dwflags, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, int fsModifiers, int vk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        public static List<DisplayInfo> GetDisplays()
        {
            List<DisplayInfo> list = new List<DisplayInfo>();
            DISPLAY_DEVICE dd = new DISPLAY_DEVICE();
            dd.cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE));
            for (uint i = 0; EnumDisplayDevices(null, i, ref dd, 0); i++)
            {
                if ((dd.StateFlags & 0x1) == 0) continue;      // not active
                if ((dd.StateFlags & 0x8) != 0) continue;      // mirroring driver
                string dev = dd.DeviceName;
                string name = dd.DeviceString;
                DISPLAY_DEVICE md = new DISPLAY_DEVICE();
                md.cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE));
                if (EnumDisplayDevices(dev, 0, ref md, 0))
                {
                    string model = MonitorModel(md.DeviceID);
                    if (!string.IsNullOrEmpty(model)) name = model;
                    else if (!string.IsNullOrEmpty(md.DeviceString)) name = md.DeviceString;
                }
                DEVMODE dm = new DEVMODE();
                dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
                if (!EnumDisplaySettingsEx(dev, ENUM_CURRENT_SETTINGS, ref dm, 0)) continue;
                DisplayInfo di = new DisplayInfo();
                di.Device = dev;
                di.Name = Lang.T("display") + " " + (list.Count + 1) + " · " + name;
                di.W = dm.dmPelsWidth;
                di.H = dm.dmPelsHeight;
                di.Hz = dm.dmDisplayFrequency;
                di.Primary = (dm.dmPositionX == 0 && dm.dmPositionY == 0);
                list.Add(di);
            }
            if (list.Count > 0)
            {
                bool anyPrimary = false;
                foreach (DisplayInfo d in list) if (d.Primary) { anyPrimary = true; break; }
                if (!anyPrimary) list[0].Primary = true;
            }
            foreach (DisplayInfo d in list)
                if (d.Primary) d.Name += "  (" + Lang.T("primary") + ")";
            return list;
        }

        // Read the monitor model name from its EDID-friendly name in the registry.
        // DeviceID looks like MONITOR\HKC240A\{guid}\0003.
        private static string MonitorModel(string deviceId)
        {
            try
            {
                if (string.IsNullOrEmpty(deviceId)) return "";
                string[] p = deviceId.Split('\\');
                if (p.Length < 4) return "";
                string pnp = p[1];
                string suffix = p[p.Length - 2] + "\\" + p[p.Length - 1];
                using (RegistryKey enc = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\DISPLAY\" + pnp))
                {
                    if (enc == null) return "";
                    foreach (string sub in enc.GetSubKeyNames())
                    {
                        using (RegistryKey k = enc.OpenSubKey(sub))
                        {
                            if (k == null) continue;
                            string drv = k.GetValue("Driver") as string;
                            if (drv == null || !drv.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) continue;
                            string fn = k.GetValue("FriendlyName") as string;
                            return CleanName(fn);
                        }
                    }
                }
            }
            catch { }
            return "";
        }

        // FriendlyName looks like @System32\drivers\dxgkrnl.sys,#303;Generic Monitor (%1);(24N1)
        private static string CleanName(string fn)
        {
            if (string.IsNullOrEmpty(fn)) return "";
            int s = fn.LastIndexOf(';');
            if (s >= 0) fn = fn.Substring(s + 1);
            fn = fn.Trim();
            if (fn.Length >= 2 && fn[0] == '(' && fn[fn.Length - 1] == ')') fn = fn.Substring(1, fn.Length - 2).Trim();
            if (fn.Contains("%") || fn.Contains("@")) return "";
            return fn;
        }

        public static List<ModeInfo> GetModes(string device)
        {
            List<ModeInfo> result = new List<ModeInfo>();
            HashSet<string> seen = new HashSet<string>();
            for (int pass = 0; pass < 2 && result.Count == 0; pass++)
            {
                DEVMODE dm = new DEVMODE();
                dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
                for (int i = 0; EnumDisplaySettings(device, i, ref dm); i++)
                {
                    if (pass == 0 && dm.dmBitsPerPel != 32) continue;
                    if (dm.dmPelsWidth < 320 || dm.dmPelsHeight < 200) continue;
                    if (dm.dmDisplayFrequency <= 0) continue;
                    string key = dm.dmPelsWidth + "x" + dm.dmPelsHeight + "@" + dm.dmDisplayFrequency;
                    if (!seen.Add(key)) continue;
                    ModeInfo m = new ModeInfo();
                    m.W = dm.dmPelsWidth;
                    m.H = dm.dmPelsHeight;
                    m.Hz = dm.dmDisplayFrequency;
                    result.Add(m);
                }
            }
            return result;
        }

        public static ModeInfo GetCurrentMode(string device)
        {
            try
            {
                DEVMODE dm = new DEVMODE();
                dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
                if (!EnumDisplaySettingsEx(device, ENUM_CURRENT_SETTINGS, ref dm, 0)) return null;
                ModeInfo m = new ModeInfo();
                m.Device = device;
                m.W = dm.dmPelsWidth;
                m.H = dm.dmPelsHeight;
                m.Hz = dm.dmDisplayFrequency;
                return m;
            }
            catch { return null; }
        }

        public static bool IsCurrentMode(string device, int w, int h, int hz)
        {
            ModeInfo m = GetCurrentMode(device);
            return m != null && m.W == w && m.H == h && m.Hz == hz;
        }

        public static int ChangeMode(string device, int w, int h, int hz)
        {
            DEVMODE dm = new DEVMODE();
            dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
            bool found = false;
            for (int i = 0; EnumDisplaySettings(device, i, ref dm); i++)
            {
                if (dm.dmBitsPerPel == 32 && dm.dmPelsWidth == w && dm.dmPelsHeight == h && dm.dmDisplayFrequency == hz)
                {
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                dm = new DEVMODE();
                dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
                if (!EnumDisplaySettings(device, ENUM_CURRENT_SETTINGS, ref dm)) return -1;
            }
            dm.dmFields = DM_PELSWIDTH | DM_PELSHEIGHT | DM_DISPLAYFREQUENCY;
            dm.dmPelsWidth = w;
            dm.dmPelsHeight = h;
            dm.dmDisplayFrequency = hz;
            return ChangeDisplaySettingsEx(device, ref dm, IntPtr.Zero, CDS_UPDATEREGISTRY, IntPtr.Zero);
        }
    }
}
