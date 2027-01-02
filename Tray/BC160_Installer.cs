// BC160_Installer.exe — AMD Software: Adrenalin Edition Styled Graphical Installer
// Strictly flat dark Adrenalin UI (#121212 / #1C1C1C / #ED1C24), zero rounded AI chrome.
// Auto-detects hardware topology (Mini-DP / AM5 / AM4 Vega / RX 500 Polaris / Intel / NVIDIA),
// warns if internet is active, drives Data\Install_BC160_WHQL_v3.0.ps1 with live progress & log.
// by @Ex1zeQuat

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Management;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using BC160Readiness;
using BC160I18n;

namespace BC160Installer
{
    internal static class Theme
    {
        public static readonly Color BgWindow      = Color.FromArgb(18, 18, 18);     // #121212
        public static readonly Color BgHeader      = Color.FromArgb(26, 26, 26);     // #1A1A1A
        public static readonly Color BgPanel       = Color.FromArgb(28, 28, 28);     // #1C1C1C
        public static readonly Color BgInput       = Color.FromArgb(17, 17, 17);     // #111111
        public static readonly Color BgSelected    = Color.FromArgb(46, 20, 22);     // #2E1416
        public static readonly Color Border        = Color.FromArgb(46, 46, 46);     // #2E2E2E
        public static readonly Color BorderLight   = Color.FromArgb(68, 68, 68);     // #444444
        public static readonly Color Divider       = Color.FromArgb(38, 38, 38);     // #262626

        public static readonly Color AmdRed        = Color.FromArgb(237, 28, 36);    // #ED1C24
        public static readonly Color AmdRedHover   = Color.FromArgb(255, 48, 56);
        public static readonly Color AmdRedDown    = Color.FromArgb(196, 20, 27);

        public static readonly Color BtnSec        = Color.FromArgb(38, 38, 38);
        public static readonly Color BtnSecHover   = Color.FromArgb(52, 52, 52);
        public static readonly Color BtnSecDown    = Color.FromArgb(30, 30, 30);
        public static readonly Color BtnDisabled   = Color.FromArgb(32, 32, 32);

        public static readonly Color TextPrimary   = Color.FromArgb(242, 242, 242);
        public static readonly Color TextSecondary = Color.FromArgb(158, 158, 158);
        public static readonly Color TextMuted     = Color.FromArgb(105, 105, 105);
        public static readonly Color OkGreen       = Color.FromArgb(52, 199, 89);
        public static readonly Color WarnAmber     = Color.FromArgb(235, 175, 45);

        public static readonly PrivateFontCollection CustomFonts = new PrivateFontCollection();
        public static readonly Font FontBrand, FontTab, FontSection, FontTitle, FontBody, FontBodyBold, FontSmall;
        public static readonly Font FontMono = new Font("Consolas", 8.5f, FontStyle.Regular);

        static Theme()
        {
            string[] dirs = {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Fonts"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"Data\Fonts"),
                @"C:\AMD_UMD_Custom\Fonts"
            };
            foreach (var d in dirs)
            {
                if (!Directory.Exists(d)) continue;
                foreach (var f in Directory.GetFiles(d, "*.*"))
                    if (f.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".otf", StringComparison.OrdinalIgnoreCase))
                        try { CustomFonts.AddFontFile(f); } catch { }
            }
            string hFam = PickFont(new[] { "Klavika", "Klavika Medium", "Klavika Bold", "Effra", "Segoe UI" });
            string bFam = PickFont(new[] { "Effra", "Effra Medium", "Klavika", "Segoe UI" });

            FontBrand    = MakeFont(hFam, 11.0f, FontStyle.Bold);
            FontTab      = MakeFont(hFam, 9.25f, FontStyle.Bold);
            FontSection  = MakeFont(hFam, 8.5f,  FontStyle.Bold);
            FontTitle    = MakeFont(hFam, 12.5f, FontStyle.Bold);
            FontBody     = MakeFont(bFam, 9.0f,  FontStyle.Regular);
            FontBodyBold = MakeFont(bFam, 9.0f,  FontStyle.Bold);
            FontSmall    = MakeFont(bFam, 8.25f, FontStyle.Regular);
        }

        private static string PickFont(string[] prefs)
        {
            foreach (var p in prefs)
            {
                foreach (var fam in CustomFonts.Families)
                    if (fam.Name.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0) return fam.Name;
                using (var inst = new InstalledFontCollection())
                    foreach (var fam in inst.Families)
                        if (fam.Name.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0) return fam.Name;
            }
            return "Segoe UI";
        }

        private static Font MakeFont(string family, float size, FontStyle style)
        {
            foreach (var fam in CustomFonts.Families)
                if (string.Equals(fam.Name, family, StringComparison.OrdinalIgnoreCase))
                    return new Font(fam, size, fam.IsStyleAvailable(style) ? style : FontStyle.Regular);
            return new Font(family, size, style);
        }
    }

    internal sealed class SharpPanel : Panel
    {
        public Color BorderColor { get; set; }
        public Color LeftAccent  { get; set; }
        public SharpPanel()
        {
            BorderColor = Theme.Border;
            LeftAccent = Color.Empty;
            BackColor = Theme.BgPanel;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(BorderColor, 1))
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            if (LeftAccent != Color.Empty)
                using (var br = new SolidBrush(LeftAccent))
                    e.Graphics.FillRectangle(br, 0, 0, 3, Height);
        }
    }

    internal sealed class FlatButton : Control
    {
        public bool IsPrimary { get; set; }
        public bool IsSelected { get; set; }
        private bool _hover, _down;

        public FlatButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = Theme.FontSection;
            Height = 34;
        }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Color bg, fg, bd;
            if (!Enabled)
            {
                bg = Theme.BtnDisabled; fg = Theme.TextMuted; bd = Theme.Border;
            }
            else if (IsPrimary)
            {
                bg = _down ? Theme.AmdRedDown : (_hover ? Theme.AmdRedHover : Theme.AmdRed);
                fg = Color.White; bd = bg;
            }
            else if (IsSelected)
            {
                bg = Theme.BgSelected; fg = Color.White; bd = Theme.AmdRed;
            }
            else
            {
                bg = _down ? Theme.BtnSecDown : (_hover ? Theme.BtnSecHover : Theme.BtnSec);
                fg = Theme.TextPrimary; bd = _hover ? Color.FromArgb(95, 95, 95) : Theme.BorderLight;
            }

            using (var br = new SolidBrush(bg)) g.FillRectangle(br, ClientRectangle);
            using (var pen = new Pen(bd, 1)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            if (IsSelected && !IsPrimary)
                using (var ab = new SolidBrush(Theme.AmdRed)) g.FillRectangle(ab, 0, 0, 3, Height);

            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class AdrenalinToggle : Control
    {
        private bool _checked;
        public event EventHandler CheckedChanged;
        public bool Checked
        {
            get { return _checked; }
            set { if (_checked != value) { _checked = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } }
        }
        public void SetCheckedSilent(bool value)
        {
            if (_checked != value) { _checked = value; Invalidate(); }
        }
        public AdrenalinToggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Size = new Size(38, 18);
            Cursor = Cursors.Hand;
        }
        protected override void OnClick(EventArgs e) { if (!Enabled) return; Checked = !Checked; base.OnClick(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Color onCol = Theme.OkGreen;
            Color offCol = Color.FromArgb(204, 46, 52);
            Color track = !Enabled ? Color.FromArgb(44, 44, 44) : (_checked ? onCol : offCol);
            using (var br = new SolidBrush(track)) g.FillRectangle(br, 0, 0, Width, Height);
            using (var pen = new Pen(!Enabled ? Theme.Border : track, 1)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            int tx = _checked ? (Width - 16) : 2;
            using (var tb = new SolidBrush(Enabled ? Color.White : Theme.TextMuted)) g.FillRectangle(tb, tx, 2, 14, Height - 4);
        }
    }

    internal sealed class FlatProgressBar : Control
    {
        private int _value;
        public int Value
        {
            get { return _value; }
            set { int v = Math.Max(0, Math.Min(100, value)); if (_value != v) { _value = v; Invalidate(); } }
        }
        public FlatProgressBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Height = 6;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            using (var bg = new SolidBrush(Color.FromArgb(40, 40, 40))) e.Graphics.FillRectangle(bg, ClientRectangle);
            if (_value > 0)
            {
                int w = (int)Math.Round(Width * (_value / 100.0));
                using (var fg = new SolidBrush(Theme.AmdRed)) e.Graphics.FillRectangle(fg, 0, 0, w, Height);
            }
        }
    }

    // =========================================================================
    // Hardware & Package Inspector
    // =========================================================================
    internal sealed class HwSnapshot
    {
        public bool   IsFsr4Edition;
        public string PackRoot;
        public string ScriptPath;
        public string BcKeyIndex      = "";
        public string ActiveDriverVer = "Не установлен";
        public string SecondAmdKind   = "None"; // AM5, AM4_VEGA, POLARIS, None
        public string SecondAmdDev    = "";
        public bool   HasIntelOrNv;
        public string LegacyNvidia    = "";
        public bool   IsNative26;
        public bool   IsOnline;
        public bool   DpAudioUnlocked;
        public bool   MpoDisabled;
        public bool   Umd26112Active;
        public bool   Od8BridgeActive;
        public bool   HybridModeActive;
        public bool   BootWakeActive;
        public string Fsr4ActiveMode  = "none"; // lite, full, stock, none
        public string RecommendedKmd  = "26.12.1";
        public bool   RecommendIgpu;
        public string TopologySummary = "BC-160 Mini-DP";
    }

    internal static class HwProbe
    {
        private const string ClassRegSub = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
        private static readonly HashSet<string> Native26Am5Ids = new HashSet<string>(new[] { "164E","13C0","1681","1506" });
        private static readonly HashSet<string> Am5Rdna3Ids    = new HashSet<string>(new[] { "15BF","15C8","1900","1901","150E","1114" });
        private static readonly HashSet<string> Am4VegaIds     = new HashSet<string>(new[] { "15D8","15DD","15E7","1636","1638","164C","694C","694E","694F","164D" });
        private static readonly HashSet<string> PolarisIds     = new HashSet<string>(new[] { "67DF","67FF","699F","6FDF","67EF" });

        public static bool IsAdministrator()
        {
            try { using (var id = WindowsIdentity.GetCurrent()) return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator); }
            catch { return false; }
        }

        public static HwSnapshot Collect()
        {
            var s = new HwSnapshot();
            string asmLoc = null;
            try { asmLoc = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location); } catch { }
            s.PackRoot = (!string.IsNullOrEmpty(asmLoc) ? asmLoc : AppDomain.CurrentDomain.BaseDirectory).TrimEnd('\\');
            s.ScriptPath = Path.Combine(s.PackRoot, @"Data\Install_BC160_WHQL_v3.0.ps1");
            s.IsFsr4Edition = Directory.Exists(Path.Combine(s.PackRoot, @"Data\FSR4_Lite")) || File.Exists(Path.Combine(s.PackRoot, "Toggle_FSR4.bat"));

            // 1) Query PRESENT GPUs via Win32_VideoController (never picks up ghost/removed GPUs)
            var presentNvDevs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool wmiOk = false;
            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT PNPDeviceID, DriverVersion FROM Win32_VideoController"))
                using (var results = searcher.Get())
                {
                    foreach (ManagementObject mo in results)
                    {
                        string pnp = (mo["PNPDeviceID"] as string) ?? "";
                        var m = Regex.Match(pnp, @"VEN_([0-9A-Fa-f]{4})&DEV_([0-9A-Fa-f]{4})");
                        if (!m.Success) continue;
                        wmiOk = true;
                        string ven = m.Groups[1].Value.ToUpperInvariant();
                        string dev = m.Groups[2].Value.ToUpperInvariant();
                        if (ven == "1002" && dev == "7360")
                        {
                            string dv = mo["DriverVersion"] as string;
                            if (!string.IsNullOrEmpty(dv)) s.ActiveDriverVer = dv;
                        }
                        else if (ven == "1002")
                        {
                            if (Native26Am5Ids.Contains(dev)) { s.SecondAmdKind = "AM5"; s.SecondAmdDev = dev; }
                            else if (Am5Rdna3Ids.Contains(dev) && s.SecondAmdKind == "None") { s.SecondAmdKind = "AM5_RDNA3"; s.SecondAmdDev = dev; }
                            else if (Am4VegaIds.Contains(dev) && s.SecondAmdKind == "None") { s.SecondAmdKind = "AM4_VEGA"; s.SecondAmdDev = dev; }
                            else if (PolarisIds.Contains(dev) && s.SecondAmdKind == "None") { s.SecondAmdKind = "POLARIS"; s.SecondAmdDev = dev; }
                            else if (s.SecondAmdKind == "None") { s.SecondAmdKind = "LEGACY_AMD"; s.SecondAmdDev = dev; }
                        }
                        else if (ven == "8086" || ven == "10DE")
                        {
                            s.HasIntelOrNv = true;
                            if (ven == "10DE")
                            {
                                presentNvDevs.Add(dev);
                                string ndv = (mo["DriverVersion"] as string) ?? "";
                                int nvNum = ReadinessChecker.ParseNvidiaShortVer(ndv);
                                if (nvNum > 0 && nvNum < 47000)
                                    s.LegacyNvidia = "NVIDIA DEV_" + dev + " (" + (nvNum / 100.0).ToString("0.00", CultureInfo.InvariantCulture) + ")";
                            }
                        }
                    }
                }
            }
            catch { }

            // 2) Scan PCI Enum for BC-160 class index, AB38 Mini-DP audio, and fallback if WMI unavailable
            try
            {
                using (var pci = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\PCI", false))
                {
                    if (pci != null)
                    {
                        foreach (var dk in pci.GetSubKeyNames())
                        {
                            var m = Regex.Match(dk, @"VEN_([0-9A-Fa-f]{4})&DEV_([0-9A-Fa-f]{4})");
                            if (!m.Success) continue;
                            string ven = m.Groups[1].Value.ToUpperInvariant();
                            string dev = m.Groups[2].Value.ToUpperInvariant();

                            if (ven == "1002" && dev == "AB38") s.DpAudioUnlocked = true;
                            if (ven == "1002" && dev == "7360")
                            {
                                using (var sub = pci.OpenSubKey(dk, false))
                                {
                                    if (sub != null)
                                    {
                                        foreach (var inst in sub.GetSubKeyNames())
                                        {
                                            using (var ik = sub.OpenSubKey(inst, false))
                                            {
                                                var drv = ik != null ? (ik.GetValue("Driver") as string) : null;
                                                if (!string.IsNullOrEmpty(drv) && drv.IndexOf("4d36e968-e325-11ce-bfc1-08002be10318", StringComparison.OrdinalIgnoreCase) >= 0 && drv.LastIndexOf('\\') >= 0)
                                                {
                                                    string idx = drv.Substring(drv.LastIndexOf('\\') + 1);
                                                    if (idx.Length == 4) s.BcKeyIndex = idx;
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                            else if (!wmiOk && ven == "1002")
                            {
                                if (Native26Am5Ids.Contains(dev)) { s.SecondAmdKind = "AM5"; s.SecondAmdDev = dev; }
                                else if (Am5Rdna3Ids.Contains(dev) && s.SecondAmdKind == "None") { s.SecondAmdKind = "AM5_RDNA3"; s.SecondAmdDev = dev; }
                                else if (Am4VegaIds.Contains(dev) && s.SecondAmdKind == "None") { s.SecondAmdKind = "AM4_VEGA"; s.SecondAmdDev = dev; }
                                else if (PolarisIds.Contains(dev) && s.SecondAmdKind == "None") { s.SecondAmdKind = "POLARIS"; s.SecondAmdDev = dev; }
                            }
                            else if (!wmiOk && (ven == "8086" || ven == "10DE"))
                            {
                                using (var sub = pci.OpenSubKey(dk, false))
                                {
                                    if (sub != null)
                                    {
                                        foreach (var inst in sub.GetSubKeyNames())
                                        {
                                            using (var ik = sub.OpenSubKey(inst, false))
                                            {
                                                string cls = ik != null ? ((ik.GetValue("Class") as string) ?? "") : "";
                                                if (cls.Equals("Display", StringComparison.OrdinalIgnoreCase)) s.HasIntelOrNv = true;
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch { }

            if (!string.IsNullOrEmpty(s.BcKeyIndex))
            {
                try
                {
                    using (var k = Registry.LocalMachine.OpenSubKey(ClassRegSub + "\\" + s.BcKeyIndex, false))
                    {
                        if (k != null)
                        {
                            s.ActiveDriverVer = (k.GetValue("DriverVersion") as string) ?? "Не установлен";
                            if (s.ActiveDriverVer.StartsWith("32.0.21045.", StringComparison.OrdinalIgnoreCase))
                            {
                                s.IsNative26 = true;
                                s.Umd26112Active = true;
                            }
                            var umd = k.GetValue("UserModeDriverName") as string[];
                            if (umd != null)
                            {
                                foreach (var u in umd)
                                    if (u != null && (u.IndexOf(@"AMD_UMD_Custom\26.12.1", StringComparison.OrdinalIgnoreCase) >= 0 || u.IndexOf(@"AMD_UMD_Custom\26.11.2", StringComparison.OrdinalIgnoreCase) >= 0))
                                        s.Umd26112Active = true;
                            }
                            object hyb = k.GetValue("KMD_HybridGraphicsSupport");
                            if (hyb is int && (int)hyb == 1) s.HybridModeActive = true;
                        }
                    }
                }
                catch { }
            }

            if (!s.HybridModeActive)
            {
                foreach (var svc in new[] { @"SYSTEM\CurrentControlSet\Services\amduw23g-206915-0f6fb46c", @"SYSTEM\CurrentControlSet\Services\amduw23g-206089-9b4af6e9", @"SYSTEM\CurrentControlSet\Services\amduw23g", @"SYSTEM\CurrentControlSet\Services\amdwddmg" })
                {
                    try
                    {
                        using (var sk = Registry.LocalMachine.OpenSubKey(svc, false))
                            if (sk != null) { object hv = sk.GetValue("KMD_HybridGraphicsSupport"); if (hv is int && (int)hv == 1) { s.HybridModeActive = true; break; } }
                    }
                    catch { }
                }
            }

            s.Od8BridgeActive = s.IsNative26 || File.Exists(@"C:\Program Files\AMD\CNext\CNext\atiadlxx.dll");
            s.BootWakeActive  = File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"System32\Tasks\BC160_AM5_BootWake"))
                             || File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "BC160_AM5_BootWake.ps1"));
            s.Fsr4ActiveMode  = DetectFsr4Mode();
            if (!wmiOk)
            {
                try
                {
                    using (var cls = Registry.LocalMachine.OpenSubKey(ClassRegSub, false))
                    {
                        if (cls != null)
                            foreach (var sub in cls.GetSubKeyNames())
                            {
                                if (sub.Length != 4) continue;
                                using (var k = cls.OpenSubKey(sub, false))
                                {
                                    if (k == null) continue;
                                    string mid = (k.GetValue("MatchingDeviceId") as string) ?? "";
                                    string dv  = (k.GetValue("DriverVersion") as string) ?? "";
                                    if (mid.IndexOf("ven_10de", StringComparison.OrdinalIgnoreCase) >= 0 && dv.Length >= 6)
                                    {
                                        int nvNum = ReadinessChecker.ParseNvidiaShortVer(dv);
                                        if (nvNum > 0 && nvNum < 47000)
                                        {
                                            s.LegacyNvidia = ((k.GetValue("DriverDesc") as string) ?? "NVIDIA") + " (" + dv + ")";
                                            break;
                                        }
                                    }
                                }
                            }
                    }
                }
                catch { }
            }

            try
            {
                using (var dwm = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\Dwm", false))
                    if (dwm != null) { object v = dwm.GetValue("OverlayTestMode"); s.MpoDisabled = (v is int && (int)v == 5); }
            }
            catch { }

            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus == OperationalStatus.Up &&
                        ni.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                        ni.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
                    { s.IsOnline = true; break; }
                }
            }
            catch { }

            // Routing recommendation (always Native WHQL 26.12.1 for BC-160; non-native 2nd AMD via MS Catalog)
            s.RecommendedKmd = "26.12.1";
            if (s.SecondAmdKind == "AM4_VEGA")
            {
                s.RecommendIgpu   = true;
                s.TopologySummary = "AM4 Vega (" + s.SecondAmdDev + ") + BC-160";
            }
            else if (s.SecondAmdKind == "POLARIS")
            {
                s.RecommendIgpu   = true;
                s.TopologySummary = "RX 400/500 (" + s.SecondAmdDev + ") + BC-160";
            }
            else if (s.SecondAmdKind == "AM5_RDNA3")
            {
                s.RecommendIgpu   = true;
                s.TopologySummary = "AM5 8000G (" + s.SecondAmdDev + ") + BC-160";
            }
            else if (s.SecondAmdKind == "LEGACY_AMD")
            {
                s.RecommendIgpu   = true;
                s.TopologySummary = "AMD GPU (" + s.SecondAmdDev + ") + BC-160";
            }
            else if (s.SecondAmdKind == "AM5")
            {
                s.RecommendIgpu   = true;
                s.TopologySummary = "AM5 iGPU (" + s.SecondAmdDev + ") + BC-160";
            }
            else if (s.HasIntelOrNv)
            {
                s.RecommendIgpu   = false;
                s.TopologySummary = string.IsNullOrEmpty(s.LegacyNvidia)
                    ? "Intel / NVIDIA + BC-160"
                    : ("! " + s.LegacyNvidia);
            }
            else
            {
                s.RecommendIgpu   = false;
                s.TopologySummary = "BC-160 Mini-DP";
            }

            return s;
        }

        private static bool MatchBytesAt(string path, int offset, byte[] pat)
        {
            if (!File.Exists(path)) return false;
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (fs.Length < offset + pat.Length) return false;
                    var buf = new byte[pat.Length];
                    fs.Seek(offset, SeekOrigin.Begin);
                    if (fs.Read(buf, 0, buf.Length) != buf.Length) return false;
                    for (int i = 0; i < pat.Length; i++) if (buf[i] != pat[i]) return false;
                    return true;
                }
            }
            catch { return false; }
        }

        private static string DetectFsr4Mode()
        {
            string ffx = @"C:\AMD_UMD_Custom\26.12.1\amdxcffx64.dll";
            string xc  = @"C:\AMD_UMD_Custom\26.12.1\amdxc64.dll";
            bool isNative26 = false;
            try
            {
                foreach (var sn in new[] { @"SYSTEM\CurrentControlSet\Services\amduw23g-206915-0f6fb46c", @"SYSTEM\CurrentControlSet\Services\amduw23g-206089-9b4af6e9" })
                {
                    using (var svc = Registry.LocalMachine.OpenSubKey(sn, false))
                    {
                        string img = svc != null ? (svc.GetValue("ImagePath") as string) : null;
                        if (!string.IsNullOrEmpty(img))
                        {
                            if (img.StartsWith(@"\SystemRoot\", StringComparison.OrdinalIgnoreCase))
                                img = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), img.Substring(12));
                            string dir = Path.GetDirectoryName(img);
                            if (!string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, "amdxc64.dll")))
                            {
                                isNative26 = true;
                                xc  = Path.Combine(dir, "amdxc64.dll");
                                ffx = Path.Combine(dir, "amdxcffx64.dll");
                                break;
                            }
                        }
                    }
                }
            }
            catch { }

            byte[] xcPatched = { 0x8D,0x41,0xDC,0x83,0xF8,0x03,0xEB,0x0F };
            byte[] litePat   = { 0x32,0xC9,0x81,0xFA,0x8F,0x00,0x00,0x00,0x75,0xE0,0xFF,0xC8,0x83,0xF8,0x7E,0x77,0xD9 };
            byte[] fullPat   = { 0x81,0x7C,0x24,0x34,0x8F,0x00,0x00,0x00,0x75,0x10,0x8B,0x4C,0x24,0x30,0x83,0xC1,0xD8,0x83,0xF9,0x27,0x90,0x90 };
            bool xcIsPatched = File.Exists(xc) && (MatchBytesAt(xc, 0x26B9E2, xcPatched) || MatchBytesAt(xc, 0x26B7E2, xcPatched));

            // Zero-Tray Auto-Proxy mode (clean WHQL DriverStore + BC160_FSR4_Auto.exe)
            if (File.Exists(@"C:\AMD_UMD_Custom\BC160_FSR4_Auto.exe") && !xcIsPatched)
            {
                int m = -1;
                try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\BC160_FSR4", false)) if (k != null && k.GetValue("Mode") is int) m = (int)k.GetValue("Mode"); } catch { }
                if (m < 0) try { using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\BC160_FSR4", false)) if (k != null && k.GetValue("Mode") is int) m = (int)k.GetValue("Mode"); } catch { }
                if (m == 3) return "navi12";
                if (m == 1) return "lite";
                if (m == 2) return "full";
                return "stock";
            }

            if (!File.Exists(xc)) return isNative26 ? "stock" : "none";
            if (!xcIsPatched) return "stock";
            if (MatchBytesAt(ffx, 0x111F14, litePat)) return "lite";
            if (MatchBytesAt(ffx, 0x112949, fullPat)) return "full";
            return "lite";
        }
    }

    // =========================================================================
    // Main Adrenalin Installer Window
    // =========================================================================
    internal sealed class InstallerForm : Form
    {
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wp, int lp);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr hWnd, string app, string id);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;

        private HwSnapshot _hw;
        private readonly List<Action> _i18n = new List<Action>();
        private readonly List<FlatButton> _langBtns = new List<FlatButton>();
        private Label _lblLangActive;
        private int _activeTab;
        private bool _isBusy;
        private Process _activeProc;

        private Panel _header, _tabUnderline;
        private Label _lblBrand, _tabInstall, _tabReady, _tabTools, _tabVerify, _tabSettings;
        private Panel _pageInstall, _pageReady, _pageTools, _pageVerify, _pageSettings;

        private bool IsRu { get { return Loc.Current == "ru" || Loc.Current == "uk"; } }
        private string PsLang { get { return IsRu ? "ru" : "en"; } }
        private string T(string ru, string en) { return IsRu ? ru : en; }
        private TCtrl K<TCtrl>(TCtrl c, string key) where TCtrl : Control
        {
            var lbl = c as Label;
            if (lbl != null) lbl.UseMnemonic = false;
            _i18n.Add(() => c.Text = Loc.T(key));
            c.Text = Loc.T(key);
            return c;
        }
        private TCtrl L<TCtrl>(TCtrl c, string ru, string en) where TCtrl : Control
        {
            var lbl = c as Label;
            if (lbl != null) lbl.UseMnemonic = false;
            _i18n.Add(() => c.Text = T(ru, en));
            c.Text = T(ru, en);
            return c;
        }
        private void SetLanguage(string code)
        {
            Loc.SetLanguage(code);
            Text = Loc.T("inst_title");
            foreach (var a in _i18n) a();
            UpdateLangButtons();
            LayoutHeaderTabs();
            PopulateHwCard();
            SyncDynamicStates();
            RenderReadinessReport();
            ApplyForcedMajorBanner();
            SwitchTab(_activeTab);
        }

        // Install tab controls
        private Panel _kvHwPanel;
        private FlatButton _btnKmd2451, _btnKmd22103;
        private FlatButton _btnSpptSafe, _btnSpptUv, _btnSpptOc;
        private FlatButton _btnFsrNavi12, _btnFsrLite, _btnFsrFull, _btnFsrStock;
        private AdrenalinToggle _togCleanInstall, _togIgpu, _togUmd, _togAutoReboot;
        private FlatProgressBar _pbInstall;
        private Label _lblStatus;
        private TextBox _txtLog;
        private FlatButton _btnStartInstall, _btnReboot;
        private System.Windows.Forms.Timer _rebootTimer;
        private int _rebootCountdown;

        // Tools tab dynamic controls
        private AdrenalinToggle _dtHybrid, _dtMpo, _dtBootWake;
        private Label _stHybrid, _stMpo, _stBootWake;
        private FlatButton _btnToolFsrNavi12, _btnToolFsrLite, _btnToolFsrFull, _btnToolFsrStock;
        private Label _lblFsrHeader, _lblToolsStatus;

        // Selected options
        private string _selKmd  = "26.12.1";
        private string _selSppt = "safe";
        private string _selFsr4 = "navi12";
        private readonly bool _forceCleanInstall;
        private readonly bool _fromUpdater;
        private readonly bool _resetSppt;

        // Verify tab
        private TextBox _txtVerifyLog;

        // Readiness tab
        private ReadinessReport _readyReport;
        private SharpPanel _readyBanner;
        private Label _lblReadyVerdict, _lblReadyStats;
        private FlatButton _btnReadyRecheck, _btnReadyFix, _btnReadyCopy;
        private ListBox _lbReady;
        private bool _readyLoading;

        public InstallerForm() : this(false, false, false) { }

        public InstallerForm(bool forceCleanInstall, bool fromUpdater, bool resetSppt)
        {
            _forceCleanInstall = forceCleanInstall;
            _fromUpdater       = fromUpdater;
            _resetSppt         = resetSppt;
            _hw = HwProbe.Collect();
            _selKmd = _hw.RecommendedKmd;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition   = FormStartPosition.CenterScreen;
            Size            = new Size(960, 650);
            BackColor       = Theme.BgWindow;
            ForeColor       = Theme.TextPrimary;
            Font            = Theme.FontBody;
            Text            = Loc.T("inst_title");
            DoubleBuffered  = true;

            BuildHeader();
            BuildInstallPage();
            BuildReadinessPage();
            BuildToolsPage();
            BuildVerifyPage();
            BuildSettingsPage();

            if (_forceCleanInstall && _togCleanInstall != null)
            {
                _togCleanInstall.SetCheckedSilent(true);
                _togCleanInstall.Enabled = false;
            }
            if (_resetSppt && _btnSpptSafe != null)
            {
                _selSppt = "safe";
                _btnSpptSafe.IsSelected = true;
                if (_btnSpptUv != null) _btnSpptUv.IsSelected = false;
                _btnSpptOc.IsSelected = false;
            }

            SetLanguage(Loc.Current);
            SwitchTab(0);
        }

        private void ApplyForcedMajorBanner()
        {
            if (!_forceCleanInstall || _txtLog == null || _isBusy) return;
            _lblStatus.ForeColor = Theme.WarnAmber;
            _lblStatus.Text = RLoc.T("st_major");
            if (_txtLog.Text.IndexOf("MAJOR RELEASE", StringComparison.OrdinalIgnoreCase) < 0 &&
                _txtLog.Text.IndexOf("КРУПНЫЙ РЕЛИЗ", StringComparison.OrdinalIgnoreCase) < 0)
            {
                string warn = T(
                    "[КРУПНЫЙ РЕЛИЗ] Обнаружено кардинальное обновление пакета.\r\nВключена обязательная чистая переустановка (Clean Install): старый видеодрайвер AMD, Adrenalin и кэш шейдеров будут удалены подчистую перед установкой новой версии.\r\n" +
                    (_resetSppt ? "Профиль SPPT сброшен на Safe Stock 1570 МГц.\r\n" : "") +
                    (_fromUpdater ? "Резервная копия старой версии уже сохранена в BC160_Updater.\r\n" : "") +
                    "--------------------------------------------------------------------------------\r\n",
                    "[MAJOR RELEASE] Breaking/major package update detected.\r\nMandatory Clean Install is locked ON: previous AMD display drivers, Adrenalin and shader cache will be completely wiped before installing the new version.\r\n" +
                    (_resetSppt ? "SPPT profile reset to Safe Stock 1570 MHz.\r\n" : "") +
                    (_fromUpdater ? "A backup of your previous version was saved by BC160_Updater.\r\n" : "") +
                    "--------------------------------------------------------------------------------\r\n");
                _txtLog.Text = warn + _txtLog.Text;
            }
        }

        private static void ApplyDarkTheme(Control c)
        {
            if (c == null) return;
            c.HandleCreated += (s, e) => { try { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); } catch { } };
            if (c.IsHandleCreated) { try { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); } catch { } }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(Theme.BorderLight, 1))
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        private void BuildHeader()
        {
            _header = new Panel { Location = new Point(1, 1), Size = new Size(Width - 2, 48), BackColor = Theme.BgHeader };
            _header.Paint += (s, e) =>
            {
                using (var br = new SolidBrush(Theme.AmdRed)) e.Graphics.FillRectangle(br, 0, 0, 48, 48);
                using (var wb = new SolidBrush(Color.White))
                {
                    Point[] tr = { new Point(15, 14), new Point(34, 14), new Point(34, 33), new Point(28, 27), new Point(28, 20), new Point(21, 20) };
                    Point[] bl = { new Point(14, 23), new Point(21, 23), new Point(21, 28), new Point(26, 28), new Point(26, 34), new Point(14, 34) };
                    e.Graphics.FillPolygon(wb, tr);
                    e.Graphics.FillPolygon(wb, bl);
                }
                using (var pen = new Pen(Theme.Border, 1)) e.Graphics.DrawLine(pen, 0, 47, _header.Width, 47);
            };
            _header.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0); } };

            _lblBrand = new Label
            {
                Text = "BC-160  |  v4.2.8",
                Font = Theme.FontBrand, ForeColor = Theme.TextPrimary, AutoSize = true, Location = new Point(62, 15), BackColor = Color.Transparent
            };
            _lblBrand.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0); } };

            _tabInstall  = K(MakeTab("УСТАНОВКА", 216, 0), "tab_install");
            _tabReady    = K(MakeTab("ПРОВЕРКА ПК", 320, 1), "tab_ready");
            _tabTools    = K(MakeTab("ИНСТРУМЕНТЫ", 460, 2), "tab_tools");
            _tabVerify   = K(MakeTab("АУДИТ", 585, 3), "tab_verify");
            _tabSettings = K(MakeTab("НАСТРОЙКИ", 670, 4), "tab_settings");

            _tabUnderline = new Panel { Height = 2, BackColor = Theme.AmdRed, Location = new Point(216, 46) };

            var btnMin = MakeCapBtn("—", Width - 94);
            btnMin.Click += (s, e) => WindowState = FormWindowState.Minimized;
            var btnClose = MakeCapBtn("×", Width - 48);
            btnClose.Font = new Font("Segoe UI", 13f);
            btnClose.MouseEnter += (s, e) => btnClose.BackColor = Theme.AmdRed;
            btnClose.MouseLeave += (s, e) => btnClose.BackColor = Theme.BgHeader;
            btnClose.Click += (s, e) => { if (!_isBusy) Close(); else MessageBox.Show(RLoc.T("st_busy"), "BC-160", MessageBoxButtons.OK, MessageBoxIcon.Information); };

            _header.Controls.AddRange(new Control[] { _lblBrand, _tabInstall, _tabReady, _tabTools, _tabVerify, _tabSettings, _tabUnderline, btnMin, btnClose });
            Controls.Add(_header);
            LayoutHeaderTabs();
        }

        private void LayoutHeaderTabs()
        {
            if (_tabInstall == null || _lblBrand == null) return;
            int x = _lblBrand.Left + _lblBrand.PreferredWidth + 24;
            Label[] tabs = { _tabInstall, _tabReady, _tabTools, _tabVerify, _tabSettings };
            int maxRight = Width - 104;
            foreach (var tb in tabs) if (tb != null) tb.Font = Theme.FontTab;
            int gap = 22;
            int totalW = 0;
            foreach (var tb in tabs) if (tb != null) totalW += tb.PreferredWidth;
            if (x + totalW + gap * (tabs.Length - 1) > maxRight) gap = 14;
            if (x + totalW + gap * (tabs.Length - 1) > maxRight)
            {
                foreach (var tb in tabs) if (tb != null) tb.Font = Theme.FontSection;
                totalW = 0;
                foreach (var tb in tabs) if (tb != null) totalW += tb.PreferredWidth;
                gap = 10;
            }
            foreach (var tb in tabs)
            {
                if (tb == null) continue;
                tb.Location = new Point(x, 16);
                x += tb.PreferredWidth + gap;
            }
            if (_activeTab >= 0 && _activeTab < tabs.Length && tabs[_activeTab] != null && _tabUnderline != null)
            {
                _tabUnderline.Location = new Point(tabs[_activeTab].Left, 46);
                _tabUnderline.Width = tabs[_activeTab].PreferredWidth;
            }
        }

        private Label MakeTab(string text, int x, int idx)
        {
            var l = new Label { Text = text, Font = Theme.FontTab, ForeColor = Theme.TextSecondary, AutoSize = true, Location = new Point(x, 16), Cursor = Cursors.Hand, BackColor = Color.Transparent };
            l.Click += (s, e) => SwitchTab(idx);
            l.MouseEnter += (s, e) => { if (_activeTab != idx) l.ForeColor = Theme.TextPrimary; };
            l.MouseLeave += (s, e) => { if (_activeTab != idx) l.ForeColor = Theme.TextSecondary; };
            return l;
        }

        private Button MakeCapBtn(string text, int x)
        {
            var b = new Button { Text = text, Location = new Point(x, 0), Size = new Size(46, 47), FlatStyle = FlatStyle.Flat, BackColor = Theme.BgHeader, ForeColor = Theme.TextPrimary, TabStop = false, Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Theme.BtnSecHover;
            return b;
        }

        private void SwitchTab(int idx)
        {
            _activeTab = idx;
            _pageInstall.Visible  = (idx == 0);
            _pageReady.Visible    = (idx == 1);
            _pageTools.Visible    = (idx == 2);
            _pageVerify.Visible   = (idx == 3);
            _pageSettings.Visible = (idx == 4);
            _tabInstall.ForeColor  = idx == 0 ? Color.White : Theme.TextSecondary;
            _tabReady.ForeColor    = idx == 1 ? Color.White : Theme.TextSecondary;
            _tabTools.ForeColor    = idx == 2 ? Color.White : Theme.TextSecondary;
            _tabVerify.ForeColor   = idx == 3 ? Color.White : Theme.TextSecondary;
            _tabSettings.ForeColor = idx == 4 ? Color.White : Theme.TextSecondary;
            Label[] tabs = { _tabInstall, _tabReady, _tabTools, _tabVerify, _tabSettings };
            Label c = tabs[Math.Max(0, Math.Min(tabs.Length - 1, idx))];
            _tabUnderline.Location = new Point(c.Left, 46);
            _tabUnderline.Width = c.PreferredWidth;
            if (idx == 1 && _readyReport == null && !_readyLoading)
            {
                var _ = RunReadinessCheckAsync();
            }
        }

        // =====================================================================
        // TAB 1: УСТАНОВКА
        // =====================================================================
        private void BuildInstallPage()
        {
            _pageInstall = new Panel { Location = new Point(1, 49), Size = new Size(Width - 2, Height - 50), BackColor = Theme.BgWindow };

            // Left column: Hardware summary
            var cardHw = new SharpPanel { Location = new Point(20, 16), Size = new Size(310, 376) };
            cardHw.Controls.Add(K(new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(14, 12), AutoSize = true }, "hw_cfg"));
            _kvHwPanel = new Panel { Location = new Point(14, 42), Size = new Size(282, 260), BackColor = Theme.BgPanel };
            cardHw.Controls.Add(_kvHwPanel);

            // Right column: Installation options
            var cardOpt = new SharpPanel { Location = new Point(344, 16), Size = new Size(594, 376) };
            cardOpt.Controls.Add(K(new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(18, 12), AutoSize = true }, "inst_opts"));

            // Kernel display
            cardOpt.Controls.Add(K(new Label { Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, Location = new Point(18, 38), AutoSize = true }, "lbl_kernel"));
            _btnKmd2451 = new FlatButton { Location = new Point(18, 58), Size = new Size(558, 34), IsSelected = true, Text = "WHQL 26.12.1 Native (32.0.21045.35002)" };
            _btnKmd22103 = new FlatButton { Visible = false, Location = new Point(0, 0), Size = new Size(1, 1) };
            _btnKmd2451.Click += (s, e) => { _selKmd = "26.12.1"; _btnKmd2451.IsSelected = true; _btnKmd2451.Invalidate(); };

            // SPPT selector (Stock 1570 / 1000mV | Undervolt 1570 / 850mV | OC 1800 / 1100mV)
            cardOpt.Controls.Add(K(new Label { Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, Location = new Point(18, 102), AutoSize = true }, "lbl_sppt"));
            _btnSpptSafe = new FlatButton { Location = new Point(18, 122),  Size = new Size(181, 32), IsSelected = true,  Text = "Stock 1570 / 1000mV" };
            _btnSpptUv   = new FlatButton { Location = new Point(207, 122), Size = new Size(181, 32), IsSelected = false, Text = "UV 1570 / 850mV" };
            _btnSpptOc   = new FlatButton { Location = new Point(396, 122), Size = new Size(180, 32), IsSelected = false, Text = "OC 1800 / 1100mV" };
            Action<string> setSppt = m =>
            {
                _selSppt = m;
                _btnSpptSafe.IsSelected = (m == "safe");
                _btnSpptUv.IsSelected   = (m == "undervolt");
                _btnSpptOc.IsSelected   = (m == "oc");
                _btnSpptSafe.Invalidate(); _btnSpptUv.Invalidate(); _btnSpptOc.Invalidate();
            };
            _btnSpptSafe.Click += (s, e) => setSppt("safe");
            _btnSpptUv.Click   += (s, e) => setSppt("undervolt");
            _btnSpptOc.Click   += (s, e) => setSppt("oc");

            // Toggles
            int ty = 170;
            _togCleanInstall = AddOptToggleK(cardOpt, "opt_clean",  ty,      true);
            _togIgpu         = AddOptToggleK(cardOpt, "opt_igpu",   ty + 32, _hw.RecommendIgpu);
            _togUmd          = AddOptToggleK(cardOpt, "opt_mpt",    ty + 64, true);
            _togAutoReboot   = AddOptToggleK(cardOpt, "opt_reboot", ty + 96, true);

            cardOpt.Controls.AddRange(new Control[] { _btnKmd2451, _btnKmd22103, _btnSpptSafe, _btnSpptUv, _btnSpptOc });

            // FSR 4 selector
            if (_hw.IsFsr4Edition)
            {
                cardOpt.Controls.Add(K(new Label { Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, Location = new Point(18, 306), AutoSize = true }, "lbl_fsr4"));
                _btnFsrNavi12 = new FlatButton { Text = "FSR 4.1.2 Navi 12", Location = new Point(18, 326),  Size = new Size(150, 32), IsSelected = true };
                _btnFsrLite   = K(new FlatButton { Location = new Point(174, 326), Size = new Size(130, 32), IsSelected = false }, "fsr_lite");
                _btnFsrFull   = K(new FlatButton { Location = new Point(310, 326), Size = new Size(130, 32), IsSelected = false }, "fsr_full");
                _btnFsrStock  = K(new FlatButton { Location = new Point(446, 326), Size = new Size(130, 32), IsSelected = false }, "fsr_off");
                Action<string> setFsr = m =>
                {
                    _selFsr4 = m;
                    _btnFsrNavi12.IsSelected = (m == "navi12"); _btnFsrLite.IsSelected = (m == "lite"); _btnFsrFull.IsSelected = (m == "full"); _btnFsrStock.IsSelected = (m == "off");
                    _btnFsrNavi12.Invalidate(); _btnFsrLite.Invalidate(); _btnFsrFull.Invalidate(); _btnFsrStock.Invalidate();
                };
                _btnFsrNavi12.Click += (s, e) => setFsr("navi12");
                _btnFsrLite.Click   += (s, e) => setFsr("lite");
                _btnFsrFull.Click   += (s, e) => setFsr("full");
                _btnFsrStock.Click  += (s, e) => setFsr("off");
                cardOpt.Controls.AddRange(new Control[] { _btnFsrNavi12, _btnFsrLite, _btnFsrFull, _btnFsrStock });
            }

            // Bottom: Live Log + Progress + Action Buttons
            var logBox = new SharpPanel { Location = new Point(20, 404), Size = new Size(918, 126), BackColor = Theme.BgInput };
            _txtLog = K(new TextBox
            {
                Location = new Point(10, 8), Size = new Size(898, 110),
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                BackColor = Theme.BgInput, ForeColor = Color.FromArgb(204, 204, 204),
                BorderStyle = BorderStyle.None, Font = Theme.FontMono
            }, "log_ready");
            ApplyDarkTheme(_txtLog);
            logBox.Controls.Add(_txtLog);

            _pbInstall = new FlatProgressBar { Location = new Point(20, 538), Size = new Size(918, 6), Value = 0 };
            _lblStatus = K(new Label { Font = Theme.FontMono, ForeColor = Theme.TextSecondary, Location = new Point(456, 563), Size = new Size(482, 22), TextAlign = ContentAlignment.MiddleRight }, "status_wait");

            _btnStartInstall = K(new FlatButton { IsPrimary = true, Location = new Point(20, 554), Size = new Size(235, 38) }, "btn_install");
            _btnStartInstall.Click += async (s, e) => await RunInstallAsync();

            _btnReboot = K(new FlatButton { IsPrimary = false, Location = new Point(267, 554), Size = new Size(175, 38) }, "btn_reboot");
            _btnReboot.Click += (s, e) =>
            {
                if (_rebootTimer != null && _rebootTimer.Enabled)
                {
                    CancelAutoReboot();
                    return;
                }
                if (MessageBox.Show(RLoc.T("msg_reboot_q"), Loc.T("btn_reboot"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    Process.Start("shutdown.exe", "/r /t 2");
            };

            _rebootTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _rebootTimer.Tick += (s, e) =>
            {
                _rebootCountdown--;
                if (_rebootCountdown <= 0)
                {
                    _rebootTimer.Stop();
                    _lblStatus.Text = RLoc.T("st_reboot_now");
                    try { Process.Start("shutdown.exe", "/r /t 1"); } catch { }
                    return;
                }
                _lblStatus.ForeColor = Theme.WarnAmber;
                _lblStatus.Text = RLoc.F("st_reboot_in", _rebootCountdown);
            };

            _pageInstall.Controls.AddRange(new Control[] { cardHw, cardOpt, logBox, _pbInstall, _btnStartInstall, _btnReboot, _lblStatus });
            Controls.Add(_pageInstall);
        }

        private AdrenalinToggle AddOptToggleK(Control parent, string key, int y, bool init)
        {
            var l = K(new Label { Font = Theme.FontBody, ForeColor = Theme.TextPrimary, Location = new Point(18, y), Size = new Size(510, 22) }, key);
            var t = new AdrenalinToggle { Location = new Point(538, y + 1), Checked = init };
            parent.Controls.Add(l);
            parent.Controls.Add(t);
            return t;
        }

        private void PopulateHwCard()
        {
            _kvHwPanel.Controls.Clear();
            string curVer = (_hw.ActiveDriverVer == "Не установлен") ? Loc.T("val_notinst") : _hw.ActiveDriverVer;
            AddKv(_kvHwPanel, Loc.T("kv_gpu"), string.IsNullOrEmpty(_hw.BcKeyIndex) ? "BC-160" : ("BC-160 [" + _hw.BcKeyIndex + "]"), 0);
            AddKv(_kvHwPanel, Loc.T("kv_kmd"), curVer, 1);
            AddKv(_kvHwPanel, Loc.T("kv_path"), _hw.TopologySummary, 2, string.IsNullOrEmpty(_hw.LegacyNvidia) ? (Color?)null : Theme.WarnAmber);
            AddKv(_kvHwPanel, Loc.T("kv_auto"), "WHQL " + _hw.RecommendedKmd, 3, Theme.OkGreen);
            AddKv(_kvHwPanel, Loc.T("kv_audio"), _hw.DpAudioUnlocked ? Loc.T("val_unlocked") : Loc.T("val_hidden"), 4, _hw.DpAudioUnlocked ? Theme.OkGreen : Theme.TextSecondary);
            AddKv(_kvHwPanel, Loc.T("kv_mpo"), _hw.MpoDisabled ? Loc.T("val_mpo_off") : Loc.T("val_stock"), 5);
        }

        private void AddKv(Panel host, string k, string v, int row, Color? vc = null)
        {
            int y = row * 36;
            host.Controls.Add(new Label { Text = k, Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, Location = new Point(0, y + 7), Size = new Size(92, 18) });
            host.Controls.Add(new Label { Text = v, Font = Theme.FontBodyBold, ForeColor = vc ?? Theme.TextPrimary, Location = new Point(94, y + 6), Size = new Size(188, 20), TextAlign = ContentAlignment.TopRight });
            host.Controls.Add(new Panel { Location = new Point(0, y + 34), Size = new Size(host.Width, 1), BackColor = Theme.Divider });
        }

        // =====================================================================
        // TAB 2: СОВМЕСТИМОСТЬ / READINESS
        // =====================================================================
        private void BuildReadinessPage()
        {
            _pageReady = new Panel { Location = new Point(1, 49), Size = new Size(Width - 2, Height - 50), BackColor = Theme.BgWindow, Visible = false };

            _readyBanner = new SharpPanel { Location = new Point(20, 16), Size = new Size(918, 70), LeftAccent = Theme.BorderLight };
            _lblReadyVerdict = new Label
            {
                Location = new Point(18, 12), Size = new Size(490, 26),
                Font = Theme.FontTitle, ForeColor = Theme.TextPrimary,
                Text = Loc.T("ready_scanning"),
                UseMnemonic = false
            };
            _lblReadyStats = new Label
            {
                Location = new Point(18, 41), Size = new Size(490, 18),
                Font = Theme.FontMono, ForeColor = Theme.TextSecondary,
                Text = Loc.T("ready_sub"),
                UseMnemonic = false
            };

            _btnReadyFix = K(new FlatButton { IsPrimary = true, Location = new Point(518, 18), Size = new Size(166, 34), Enabled = false }, "btn_fix");
            _btnReadyFix.Click += async (s, e) => await FixReadinessSettingsAsync();

            _btnReadyRecheck = K(new FlatButton { Location = new Point(692, 18), Size = new Size(116, 34) }, "btn_recheck");
            _btnReadyRecheck.Click += async (s, e) => await RunReadinessCheckAsync();

            _btnReadyCopy = K(new FlatButton { Location = new Point(816, 18), Size = new Size(88, 34) }, "btn_copy");
            _btnReadyCopy.Click += (s, e) =>
            {
                if (_readyReport == null) return;
                try
                {
                    Clipboard.SetText(_readyReport.BuildTextReport(IsRu));
                    _lblReadyStats.Text = Loc.T("copied_ok");
                }
                catch { }
            };

            _readyBanner.Controls.AddRange(new Control[] { _lblReadyVerdict, _lblReadyStats, _btnReadyFix, _btnReadyRecheck, _btnReadyCopy });

            var listHost = new SharpPanel { Location = new Point(20, 98), Size = new Size(918, 488), BackColor = Theme.BgInput };
            _lbReady = new ListBox
            {
                Location = new Point(2, 2), Size = new Size(914, 484),
                BackColor = Theme.BgInput, ForeColor = Theme.TextPrimary,
                BorderStyle = BorderStyle.None,
                DrawMode = DrawMode.OwnerDrawVariable,
                IntegralHeight = false,
                HorizontalScrollbar = false
            };
            ApplyDarkTheme(_lbReady);
            _lbReady.MeasureItem += (s, e) =>
            {
                if (e.Index < 0 || e.Index >= _lbReady.Items.Count) { e.ItemHeight = 48; return; }
                var it = _lbReady.Items[e.Index] as CheckItem;
                if (it == null) { e.ItemHeight = 48; return; }
                int availW = Math.Max(260, _lbReady.ClientSize.Width - 96);
                string det = it.Detail(IsRu) ?? "";
                Size sz = TextRenderer.MeasureText(e.Graphics, det, Theme.FontSmall, new Size(availW, 500), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                e.ItemHeight = Math.Max(50, 32 + sz.Height + 8);
            };
            _lbReady.DrawItem += (s, e) =>
            {
                if (e.Index < 0 || e.Index >= _lbReady.Items.Count) return;
                var it = _lbReady.Items[e.Index] as CheckItem;
                if (it == null) return;
                var g = e.Graphics;
                bool alt = (e.Index % 2 == 1);
                Color rowBg = (e.State & DrawItemState.Selected) != 0 ? Theme.BgSelected : (alt ? Color.FromArgb(24, 24, 24) : Color.FromArgb(19, 19, 19));
                using (var br = new SolidBrush(rowBg)) g.FillRectangle(br, e.Bounds);

                Color accent = it.Status == CheckStatus.Ok ? Theme.OkGreen
                    : (it.Status == CheckStatus.Warn ? Theme.WarnAmber
                    : (it.Status == CheckStatus.Fail ? Theme.AmdRed : Color.FromArgb(74, 158, 255)));
                string badge = it.Status == CheckStatus.Ok ? "OK"
                    : (it.Status == CheckStatus.Warn ? "WARN"
                    : (it.Status == CheckStatus.Fail ? "FAIL" : "INFO"));

                using (var sb = new SolidBrush(accent)) g.FillRectangle(sb, e.Bounds.X, e.Bounds.Y, 3, e.Bounds.Height);
                var pillRect = new Rectangle(e.Bounds.X + 12, e.Bounds.Y + 10, 48, 18);
                using (var pb = new SolidBrush(Color.FromArgb(32, accent.R, accent.G, accent.B))) g.FillRectangle(pb, pillRect);
                using (var pp = new Pen(accent, 1)) g.DrawRectangle(pp, pillRect.X, pillRect.Y, pillRect.Width - 1, pillRect.Height - 1);
                TextRenderer.DrawText(g, badge, Theme.FontSection, pillRect, accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                int tx = e.Bounds.X + 70;
                int rightW = 290;
                int titleMaxW = Math.Max(140, e.Bounds.Width - 78 - rightW - 8);
                string titleStr = "[" + it.Category + "] " + it.Title(IsRu);
                TextRenderer.DrawText(g, titleStr, Theme.FontBodyBold, new Rectangle(tx, e.Bounds.Y + 8, titleMaxW, 20), Theme.TextPrimary, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                string curStr = it.Current(IsRu) ?? "";
                if (it.CanAutoFix) curStr = RLoc.T("r_auto_tag") + curStr;
                var valRect = new Rectangle(e.Bounds.Right - rightW - 14, e.Bounds.Y + 8, rightW, 20);
                TextRenderer.DrawText(g, curStr, Theme.FontBodyBold, valRect, accent, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                string det = it.Detail(IsRu) ?? "";
                var detRect = new Rectangle(tx, e.Bounds.Y + 30, Math.Max(220, e.Bounds.Width - 88), e.Bounds.Height - 34);
                TextRenderer.DrawText(g, det, Theme.FontSmall, detRect, Color.FromArgb(182, 182, 182), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);

                using (var dp = new Pen(Theme.Divider, 1)) g.DrawLine(dp, e.Bounds.X, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            };
            listHost.Controls.Add(_lbReady);

            _pageReady.Controls.AddRange(new Control[] { _readyBanner, listHost });
            Controls.Add(_pageReady);
        }

        public void SetReadinessReportForRender(ReadinessReport report)
        {
            _readyReport = report;
            RenderReadinessReport();
        }

        private async Task RunReadinessCheckAsync()
        {
            if (_readyLoading) return;
            _readyLoading = true;
            if (_btnReadyRecheck != null) _btnReadyRecheck.Enabled = false;
            if (_btnReadyFix != null) _btnReadyFix.Enabled = false;
            if (_lblReadyVerdict != null) { _lblReadyVerdict.ForeColor = Theme.TextPrimary; _lblReadyVerdict.Text = Loc.T("ready_scanning"); }
            try
            {
                _readyReport = await Task.Run(() => ReadinessChecker.RunLiveCheck());
                RenderReadinessReport();
            }
            catch (Exception ex)
            {
                if (_lblReadyVerdict != null) { _lblReadyVerdict.ForeColor = Theme.WarnAmber; _lblReadyVerdict.Text = RLoc.T("st_ready_err"); }
                if (_lblReadyStats != null) _lblReadyStats.Text = ex.Message;
            }
            finally
            {
                _readyLoading = false;
                if (_btnReadyRecheck != null) _btnReadyRecheck.Enabled = true;
            }
        }

        private void RenderReadinessReport()
        {
            if (_readyReport == null || _lbReady == null) return;
            if (_readyReport.Snapshot != null) _readyReport = ReadinessChecker.Evaluate(_readyReport.Snapshot);
            Color vc = _readyReport.FailCount > 0 ? Theme.AmdRed : (_readyReport.WarnCount > 0 ? Theme.WarnAmber : Theme.OkGreen);
            _readyBanner.LeftAccent = vc;
            _readyBanner.Invalidate();
            _lblReadyVerdict.ForeColor = vc;
            _lblReadyVerdict.Text = _readyReport.Verdict();
            _lblReadyStats.ForeColor = Theme.TextSecondary;
            _lblReadyStats.Text = string.Format("OK: {0}  |  WARN: {1}  |  FAIL: {2}  |  {3}: {4}",
                _readyReport.OkCount, _readyReport.WarnCount, _readyReport.FailCount,
                RLoc.T("r_autofix"), _readyReport.FixableCount);
            _btnReadyFix.Enabled = !_isBusy && _readyReport.FixableCount > 0 && File.Exists(_hw.ScriptPath);

            // Sort FAIL first, then WARN, then INFO, then OK for instant readability!
            var sorted = new List<CheckItem>(_readyReport.Items);
            sorted.Sort((a, b) =>
            {
                int oa = a.Status == CheckStatus.Fail ? 0 : (a.Status == CheckStatus.Warn ? 1 : (a.Status == CheckStatus.Info ? 2 : 3));
                int ob = b.Status == CheckStatus.Fail ? 0 : (b.Status == CheckStatus.Warn ? 1 : (b.Status == CheckStatus.Info ? 2 : 3));
                return oa.CompareTo(ob);
            });
            _lbReady.BeginUpdate();
            _lbReady.Items.Clear();
            foreach (var it in sorted) _lbReady.Items.Add(it);
            _lbReady.EndUpdate();
        }

        private async Task FixReadinessSettingsAsync()
        {
            if (_isBusy || !File.Exists(_hw.ScriptPath)) return;
            _lblReadyStats.Text = RLoc.T("st_ready_fix");
            _btnReadyFix.Enabled = false;
            _btnReadyRecheck.Enabled = false;
            string args = "-NoProfile -ExecutionPolicy Bypass -File \"" + _hw.ScriptPath + "\" -Lang " + PsLang + " -GuiAction ApplyHotfix";
            await RunPsBackendAsync(args, _txtLog, updateProgress: true);
            _hw = HwProbe.Collect();
            PopulateHwCard();
            SyncDynamicStates();
            await RunReadinessCheckAsync();
        }

        // =====================================================================
        // TAB 3: ИНСТРУМЕНТЫ
        // =====================================================================
        private void BuildToolsPage()
        {
            _pageTools = new Panel { Location = new Point(1, 49), Size = new Size(Width - 2, Height - 50), BackColor = Theme.BgWindow, Visible = false };

            // Card 1: Maintenance & Utilities (left)
            var c1 = new SharpPanel { Location = new Point(20, 16), Size = new Size(412, 268) };
            c1.Controls.Add(K(new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(16, 14), AutoSize = true }, "card_maint"));

            AddToolRowK(c1, "tool_repair_desc", "tool_repair_btn", 52, true, async () => await RunActionAsync("RepairAdrenalin", switchToInstall: true));
            AddToolRowK(c1, "tool_audio_desc",  "tool_audio_btn",  122, false, () => LaunchAudioTool());
            AddToolRowK(c1, "tool_wipe_desc",   "tool_wipe_btn",   192, false, async () =>
            {
                if (MessageBox.Show(RLoc.T("msg_wipe_q"), Loc.T("tool_wipe_btn"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                    await RunActionAsync("CleanAmdOnly", switchToInstall: true);
            });

            // Card 2: Dynamic Real-Time Switches
            var c2 = new SharpPanel { Location = new Point(446, 16), Size = new Size(492, 268) };
            c2.Controls.Add(K(new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(16, 14), AutoSize = true }, "card_toggles"));

            AddDynamicToggleRowK(c2, "tog_hybrid", "(Hybrid Mode)", 64, out _dtHybrid, out _stHybrid,
                async on => await RunActionAsync(on ? "ToggleHybridOn" : "ToggleHybridOff", switchToInstall: false));
            AddDynamicToggleRowK(c2, "tog_mpo", "(Windows MPO)", 128, out _dtMpo, out _stMpo,
                async on => await RunActionAsync(on ? "ToggleMpoOff" : "ToggleMpoOn", switchToInstall: false));
            AddDynamicToggleRowK(c2, "tog_bootwake", "(AM5 BootWake)", 192, out _dtBootWake, out _stBootWake,
                async on => await RunActionAsync(on ? "InstallBootWake" : "RemoveBootWake", switchToInstall: false));

            // Card 3: FSR 4 + Updater
            var c3 = new SharpPanel { Location = new Point(20, 298), Size = new Size(918, 114) };
            _lblFsrHeader = new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(16, 14), AutoSize = true };
            c3.Controls.Add(_lblFsrHeader);

            int bx = 16;
            if (_hw.IsFsr4Edition)
            {
                _btnToolFsrNavi12 = new FlatButton { Text = "FSR 4.1.2 NAVI 12", Location = new Point(bx, 48), Size = new Size(148, 38) };
                _btnToolFsrNavi12.Click += async (s, e) => await RunActionAsync("SetFsr4Navi12", switchToInstall: false);
                _btnToolFsrLite   = new FlatButton { Text = "FSR 4.1.2 LITE", Location = new Point(bx + 156, 48), Size = new Size(128, 38) };
                _btnToolFsrLite.Click   += async (s, e) => await RunActionAsync("SetFsr4Lite", switchToInstall: false);
                _btnToolFsrFull   = new FlatButton { Text = "FSR 4.1.2 FULL", Location = new Point(bx + 292, 48), Size = new Size(128, 38) };
                _btnToolFsrFull.Click   += async (s, e) => await RunActionAsync("SetFsr4Full", switchToInstall: false);
                _btnToolFsrStock  = K(new FlatButton { Location = new Point(bx + 428, 48), Size = new Size(112, 38) }, "btn_fsr_off");
                _btnToolFsrStock.Click  += async (s, e) => await RunActionAsync("SetFsr4Stock", switchToInstall: false);
                var bT = K(new FlatButton { Location = new Point(bx + 548, 48), Size = new Size(158, 38) }, "btn_scan_games");
                bT.Click += async (s, e) => await RunActionAsync("ScanFsr4Games", switchToInstall: false);
                c3.Controls.AddRange(new Control[] { _btnToolFsrNavi12, _btnToolFsrLite, _btnToolFsrFull, _btnToolFsrStock, bT });
                bx = 730;
            }
            var bUpd = K(new FlatButton { IsPrimary = !_hw.IsFsr4Edition, Location = new Point(bx, 48), Size = new Size(_hw.IsFsr4Edition ? 172 : 221, 38) }, "btn_updater");
            bUpd.Click += (s, e) => LaunchUpdater();
            c3.Controls.Add(bUpd);

            // Live status strip + Hint card
            _lblToolsStatus = K(new Label
            {
                Location = new Point(20, 420), Size = new Size(918, 20),
                Font = Theme.FontMono, ForeColor = Theme.TextSecondary
            }, "tools_log_ready");

            var c4 = new SharpPanel { Location = new Point(20, 446), Size = new Size(918, 140), LeftAccent = Theme.AmdRed };
            c4.Controls.Add(K(new Label { Location = new Point(20, 14), Size = new Size(880, 114), Font = Theme.FontBody, ForeColor = Theme.TextSecondary }, "tips_box"));

            _pageTools.Controls.AddRange(new Control[] { c1, c2, c3, _lblToolsStatus, c4 });
            Controls.Add(_pageTools);
        }

        private void AddToolRowK(Control parent, string descKey, string btnKey, int y, bool primary, Action onClick)
        {
            parent.Controls.Add(K(new Label { Font = Theme.FontSmall, ForeColor = Theme.TextPrimary, Location = new Point(16, y + 4), Size = new Size(222, 38) }, descKey));
            var b = K(new FlatButton { IsPrimary = primary, Location = new Point(242, y + 4), Size = new Size(154, 34) }, btnKey);
            b.Click += (s, e) => onClick();
            parent.Controls.Add(b);
        }

        private void AddDynamicToggleRowK(Control parent, string key, string tech, int y, out AdrenalinToggle tog, out Label statusLbl, Action<bool> onToggle)
        {
            parent.Controls.Add(K(new Label { Font = Theme.FontBody, ForeColor = Theme.TextPrimary, Location = new Point(16, y), Size = new Size(344, 18) }, key));
            parent.Controls.Add(new Label { Text = tech, Font = Theme.FontSmall, ForeColor = Theme.TextMuted, Location = new Point(16, y + 18), Size = new Size(280, 16), UseMnemonic = false });
            statusLbl = new Label { Text = "OFF", Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, Location = new Point(362, y + 10), Size = new Size(68, 16), TextAlign = ContentAlignment.MiddleRight };
            tog = new AdrenalinToggle { Location = new Point(438, y + 9) };
            AdrenalinToggle captured = tog;
            tog.CheckedChanged += (s, e) => onToggle(captured.Checked);
            parent.Controls.Add(statusLbl);
            parent.Controls.Add(tog);
            if (y < 180)
                parent.Controls.Add(new Panel { Location = new Point(16, y + 48), Size = new Size(460, 1), BackColor = Theme.Divider });
        }

        private void SyncDynamicStates()
        {
            SetToggleVisual(_dtHybrid,   _stHybrid,   _hw.HybridModeActive, Loc.T("on"), Loc.T("off"));
            SetToggleVisual(_dtMpo,      _stMpo,      _hw.MpoDisabled,      Loc.T("val_mpo_off"), Loc.T("val_stock"));
            SetToggleVisual(_dtBootWake, _stBootWake, _hw.BootWakeActive,   Loc.T("on"), Loc.T("off"));

            if (_hw.IsFsr4Edition && _btnToolFsrLite != null)
            {
                string m = _hw.Fsr4ActiveMode ?? "none";
                if (_btnToolFsrNavi12 != null) { _btnToolFsrNavi12.IsPrimary = (m == "navi12"); _btnToolFsrNavi12.IsSelected = false; _btnToolFsrNavi12.Invalidate(); }
                _btnToolFsrLite.IsPrimary  = (m == "lite");  _btnToolFsrLite.IsSelected  = false; _btnToolFsrLite.Invalidate();
                _btnToolFsrFull.IsPrimary  = (m == "full");  _btnToolFsrFull.IsSelected  = false; _btnToolFsrFull.Invalidate();
                _btnToolFsrStock.IsPrimary = (m == "stock"); _btnToolFsrStock.IsSelected = false; _btnToolFsrStock.Invalidate();

                string labelState = m == "navi12" ? "FSR 4.1.2 NAVI 12"
                    : (m == "lite" ? "FSR 4.1.2 LITE"
                    : (m == "full" ? "FSR 4.1.2 FULL"
                    : (m == "stock" ? Loc.T("off") : Loc.T("val_notinst"))));
                _lblFsrHeader.Text = Loc.T("fsr_hdr") + labelState;
            }
            else if (_lblFsrHeader != null)
            {
                _lblFsrHeader.Text = Loc.T("btn_updater");
            }
        }

        private static void SetToggleVisual(AdrenalinToggle t, Label st, bool active, string onText, string offText)
        {
            if (t == null || st == null) return;
            t.SetCheckedSilent(active);
            st.Text = active ? onText : offText;
            st.ForeColor = active ? Theme.OkGreen : Color.FromArgb(204, 46, 52);
        }

        private void SetToolsEnabled(bool enabled)
        {
            foreach (var t in new[] { _dtHybrid, _dtMpo, _dtBootWake })
                if (t != null) t.Enabled = enabled;
            foreach (var b in new[] { _btnToolFsrNavi12, _btnToolFsrLite, _btnToolFsrFull, _btnToolFsrStock })
                if (b != null) b.Enabled = enabled;
            if (_btnReadyRecheck != null) _btnReadyRecheck.Enabled = enabled && !_readyLoading;
            if (_btnReadyFix != null) _btnReadyFix.Enabled = enabled && _readyReport != null && _readyReport.FixableCount > 0 && File.Exists(_hw.ScriptPath);
        }

        // =====================================================================
        // TAB 3: ПРОВЕРКА И ЛОГИ
        // =====================================================================
        private void BuildVerifyPage()
        {
            _pageVerify = new Panel { Location = new Point(1, 49), Size = new Size(Width - 2, Height - 50), BackColor = Theme.BgWindow, Visible = false };

            var bar = new SharpPanel { Location = new Point(20, 16), Size = new Size(918, 58) };
            var bVer = K(new FlatButton { IsPrimary = true, Location = new Point(14, 12), Size = new Size(218, 34) }, "btn_verify_eac");
            bVer.Click += async (s, e) => await RunVerifyIntoBoxAsync("VerifyEac");

            var bDiag = K(new FlatButton { Location = new Point(244, 12), Size = new Size(220, 34) }, "btn_diag");
            bDiag.Click += async (s, e) => await RunVerifyIntoBoxAsync("CollectDiag");

            var bSend = K(new FlatButton { Location = new Point(476, 12), Size = new Size(225, 34) }, "btn_send_upd");
            bSend.Click += (s, e) => LaunchUpdater();

            var bCli = K(new FlatButton { Location = new Point(774, 12), Size = new Size(130, 34) }, "btn_cli");
            bCli.Click += (s, e) =>
            {
                string bat = Path.Combine(_hw.PackRoot, "Install_BC160_WHQL_v4.1.bat");
                if (!File.Exists(bat)) bat = Path.Combine(_hw.PackRoot, "Install_BC160_WHQL_v4.0.bat");
                if (!File.Exists(bat)) bat = Path.Combine(_hw.PackRoot, "Install_BC160_WHQL_v3.0.bat");
                if (File.Exists(bat)) Process.Start(new ProcessStartInfo(bat, "--cli") { WorkingDirectory = _hw.PackRoot, UseShellExecute = true });
            };
            bar.Controls.AddRange(new Control[] { bVer, bDiag, bSend, bCli });

            var box = new SharpPanel { Location = new Point(20, 86), Size = new Size(918, 500), BackColor = Theme.BgInput };
            _txtVerifyLog = K(new TextBox
            {
                Location = new Point(12, 10), Size = new Size(894, 480),
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                BackColor = Theme.BgInput, ForeColor = Theme.TextPrimary,
                BorderStyle = BorderStyle.None, Font = Theme.FontMono
            }, "verify_hint");
            ApplyDarkTheme(_txtVerifyLog);
            box.Controls.Add(_txtVerifyLog);

            _pageVerify.Controls.AddRange(new Control[] { bar, box });
            Controls.Add(_pageVerify);
        }

        // =====================================================================
        // TAB 5: НАСТРОЙКИ / ЯЗЫКИ
        // =====================================================================
        private void BuildSettingsPage()
        {
            _pageSettings = new Panel { Location = new Point(1, 49), Size = new Size(Width - 2, Height - 50), BackColor = Theme.BgWindow, Visible = false };

            var card = new SharpPanel { Location = new Point(20, 16), Size = new Size(918, 570) };
            card.Controls.Add(K(new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(20, 18), AutoSize = true }, "lang_header"));
            card.Controls.Add(K(new Label { Font = Theme.FontBody, ForeColor = Theme.TextSecondary, Location = new Point(20, 42), Size = new Size(878, 22) }, "lang_sub"));

            _lblLangActive = new Label { Font = Theme.FontBodyBold, ForeColor = Theme.OkGreen, Location = new Point(20, 72), Size = new Size(878, 22), UseMnemonic = false };
            card.Controls.Add(_lblLangActive);
            card.Controls.Add(new Panel { Location = new Point(20, 102), Size = new Size(878, 1), BackColor = Theme.Divider });

            int cols = 3;
            int btnW = 280;
            int btnH = 54;
            int gapX = 19;
            int gapY = 14;
            int startX = 20;
            int startY = 120;

            _langBtns.Clear();
            for (int i = 0; i < Loc.Languages.Length; i++)
            {
                var opt = Loc.Languages[i];
                int r = i / cols;
                int c = i % cols;
                var b = new FlatButton
                {
                    Text     = opt.Native + "  (" + opt.Code.ToUpperInvariant() + ")",
                    Tag      = opt.Code,
                    Location = new Point(startX + c * (btnW + gapX), startY + r * (btnH + gapY)),
                    Size     = new Size(btnW, btnH),
                    Font     = Theme.FontBodyBold
                };
                string code = opt.Code;
                b.Click += (s, e) => SetLanguage(code);
                _langBtns.Add(b);
                card.Controls.Add(b);
            }

            _pageSettings.Controls.Add(card);
            Controls.Add(_pageSettings);
        }

        private void UpdateLangButtons()
        {
            string activeLabel = Loc.Current.ToUpperInvariant();
            foreach (var opt in Loc.Languages)
                if (opt.Code == Loc.Current) { activeLabel = opt.Native + " — " + opt.English; break; }
            if (_lblLangActive != null)
                _lblLangActive.Text = Loc.T("lang_active") + ": " + activeLabel;
            foreach (var b in _langBtns)
            {
                bool sel = string.Equals(b.Tag as string, Loc.Current, StringComparison.OrdinalIgnoreCase);
                b.IsSelected = sel;
                b.Invalidate();
            }
        }

        // =====================================================================
        // PowerShell Backend Execution
        // =====================================================================
        private async Task RunInstallAsync()
        {
            if (_isBusy) return;
            if (!File.Exists(_hw.ScriptPath))
            {
                MessageBox.Show(RLoc.T("msg_no_ps1") + "\n" + _hw.ScriptPath, "BC-160", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            var sbArgs = new StringBuilder();
            sbArgs.Append("-NoProfile -ExecutionPolicy Bypass -File \"" + _hw.ScriptPath + "\"");
            sbArgs.Append(" -Lang " + PsLang + " -GuiAction Install");
            sbArgs.Append(" -KernelChoice " + _selKmd);
            sbArgs.Append(" -InstallIgpuChoice " + (_togIgpu.Checked ? "yes" : "no"));
            sbArgs.Append(" -SpptChoice " + _selSppt);
            sbArgs.Append(" -EnableUmdChoice yes");
            sbArgs.Append(" -InstallMptChoice " + (_togUmd.Checked ? "yes" : "no"));
            sbArgs.Append(" -EnableOd8Choice yes");
            if (_hw.IsFsr4Edition) sbArgs.Append(" -Fsr4Choice " + _selFsr4);
            if (_togCleanInstall.Checked || _forceCleanInstall) sbArgs.Append(" -CleanInstall");

            _txtLog.Clear();
            _pbInstall.Value = 5;
            _lblStatus.ForeColor = Theme.TextSecondary;
            _lblStatus.Text = _togCleanInstall.Checked ? RLoc.T("st_wiping") : RLoc.T("st_installing");
            int exitCode = await RunPsBackendAsync(sbArgs.ToString(), _txtLog, updateProgress: true);
            _hw = HwProbe.Collect();
            PopulateHwCard();
            SyncDynamicStates();

            if (exitCode == 0 && _togAutoReboot != null && _togAutoReboot.Checked)
            {
                StartAutoRebootCountdown();
            }
        }

        private void StartAutoRebootCountdown()
        {
            _rebootCountdown = 10;
            _btnReboot.IsPrimary = true;
            _btnReboot.Text = Loc.T("btn_cancel_reboot");
            _btnReboot.Invalidate();
            _lblStatus.ForeColor = Theme.WarnAmber;
            _lblStatus.Text = RLoc.F("st_reboot_in", 10);
            _rebootTimer.Start();
        }

        private void CancelAutoReboot()
        {
            if (_rebootTimer != null) _rebootTimer.Stop();
            _btnReboot.IsPrimary = false;
            _btnReboot.Text = Loc.T("btn_reboot");
            _btnReboot.Invalidate();
            _lblStatus.ForeColor = Theme.OkGreen;
            _lblStatus.Text = RLoc.T("st_reboot_cancel");
        }

        private async Task RunActionAsync(string actionName, bool switchToInstall = true)
        {
            if (_isBusy) { SyncDynamicStates(); return; }
            if (switchToInstall) SwitchTab(0);
            _txtLog.Clear();
            _pbInstall.Value = 10;
            _lblStatus.ForeColor = Theme.TextSecondary;
            _lblStatus.Text = RLoc.F("st_running", actionName);
            if (_lblToolsStatus != null)
            {
                _lblToolsStatus.ForeColor = Theme.WarnAmber;
                _lblToolsStatus.Text = RLoc.F("st_running", actionName);
            }
            string args = "-NoProfile -ExecutionPolicy Bypass -File \"" + _hw.ScriptPath + "\" -Lang " + PsLang + " -GuiAction " + actionName;
            int code = await RunPsBackendAsync(args, _txtLog, updateProgress: true);
            _hw = HwProbe.Collect();
            PopulateHwCard();
            SyncDynamicStates();
            if (_lblToolsStatus != null)
            {
                _lblToolsStatus.ForeColor = (code == 0) ? Theme.OkGreen : Theme.WarnAmber;
                _lblToolsStatus.Text = (code == 0) ? RLoc.F("st_applied", actionName) : RLoc.F("st_exit_code", code);
            }
        }

        private async Task RunVerifyIntoBoxAsync(string actionName)
        {
            if (_isBusy) return;
            _txtVerifyLog.Clear();
            _txtVerifyLog.AppendText(RLoc.T("st_audit_run") + "\r\n");
            string args = "-NoProfile -ExecutionPolicy Bypass -File \"" + _hw.ScriptPath + "\" -Lang " + PsLang + " -GuiAction " + actionName;
            await RunPsBackendAsync(args, _txtVerifyLog, updateProgress: false);
        }

        private async Task<int> RunPsBackendAsync(string psArgs, TextBox targetBox, bool updateProgress)
        {
            _isBusy = true;
            _btnStartInstall.Enabled = false;
            SetToolsEnabled(false);
            int exitCode = -1;
            try
            {
                exitCode = await Task.Run(() =>
                {
                    var psi = new ProcessStartInfo("powershell.exe", psArgs)
                    {
                        WorkingDirectory       = _hw.PackRoot,
                        UseShellExecute        = false,
                        CreateNoWindow         = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError  = true,
                        StandardOutputEncoding = Encoding.UTF8,
                        StandardErrorEncoding  = Encoding.UTF8
                    };
                    using (var p = Process.Start(psi))
                    {
                        _activeProc = p;
                        Action<string> onLine = line =>
                        {
                            if (line == null) return;
                            var pm = Regex.Match(line, @"\[PROGRESS:(\d+)\]");
                            if (pm.Success)
                            {
                                int pct;
                                if (updateProgress && int.TryParse(pm.Groups[1].Value, out pct))
                                    BeginInvoke(new Action(() => _pbInstall.Value = pct));
                                return;
                            }
                            BeginInvoke(new Action(() =>
                            {
                                targetBox.AppendText(line + "\r\n");
                                targetBox.SelectionStart = targetBox.TextLength;
                                targetBox.ScrollToCaret();
                            }));
                        };
                        p.OutputDataReceived += (s, e) => onLine(e.Data);
                        p.ErrorDataReceived  += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) onLine("[ERR] " + e.Data); };
                        p.BeginOutputReadLine();
                        p.BeginErrorReadLine();
                        p.WaitForExit();
                        _activeProc = null;
                        return p.ExitCode;
                    }
                });

                if (updateProgress)
                {
                    _pbInstall.Value = 100;
                    _lblStatus.ForeColor = (exitCode == 0) ? Theme.OkGreen : Theme.WarnAmber;
                    _lblStatus.Text = (exitCode == 0) ? RLoc.T("st_done_reboot") : RLoc.F("st_exit_code", exitCode);
                }
            }
            catch (Exception ex)
            {
                targetBox.AppendText("\r\n[ОШИБКА] " + ex.Message + "\r\n");
            }
            finally
            {
                _isBusy = false;
                _btnStartInstall.Enabled = true;
                SetToolsEnabled(true);
            }
            return exitCode;
        }

        private void LaunchAudioTool()
        {
            string bat = Path.Combine(_hw.PackRoot, @"Tools\BC160-Audio-Unlocker\Install_BC160_Audio_UEFI.bat");
            if (File.Exists(bat))
                Process.Start(new ProcessStartInfo(bat) { WorkingDirectory = Path.GetDirectoryName(bat), UseShellExecute = true, Verb = "runas" });
            else
                MessageBox.Show("Не найден анлокер звука:\n" + bat, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void LaunchUpdater()
        {
            string[] cands = {
                Path.Combine(_hw.PackRoot, "BC160_Updater.exe"),
                Path.Combine(_hw.PackRoot, @"Data\Updater\BC160_Updater.exe"),
                @"C:\AMD_UMD_Custom\BC160_Updater.exe"
            };
            foreach (var c in cands)
            {
                if (File.Exists(c))
                {
                    Process.Start(new ProcessStartInfo(c) { UseShellExecute = true, Verb = "runas" });
                    return;
                }
            }
            MessageBox.Show("BC160_Updater.exe не найден.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            if (!HwProbe.IsAdministrator())
            {
                try
                {
                    var argList = new List<string>();
                    if (args != null)
                        foreach (var a in args)
                            argList.Add(a.IndexOf(' ') >= 0 ? ("\"" + a.Replace("\"", "\\\"") + "\"") : a);
                    Process.Start(new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName)
                    {
                        Arguments       = string.Join(" ", argList.ToArray()),
                        UseShellExecute = true,
                        Verb            = "runas"
                    });
                }
                catch { }
                return;
            }
            bool forceClean  = false;
            bool fromUpdater = false;
            bool resetSppt   = false;
            if (args != null)
            {
                foreach (var raw in args)
                {
                    string a = (raw ?? "").Trim().ToLowerInvariant();
                    if (a == "--force-clean-install" || a == "-forceclean") forceClean = true;
                    else if (a == "--from-updater") fromUpdater = true;
                    else if (a == "--reset-sppt") resetSppt = true;
                }
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new InstallerForm(forceClean, fromUpdater, resetSppt));
        }
    }
}
