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
            Color track = !Enabled ? Color.FromArgb(44, 44, 44) : (_checked ? Theme.AmdRed : Color.FromArgb(62, 62, 62));
            using (var br = new SolidBrush(track)) g.FillRectangle(br, 0, 0, Width, Height);
            using (var pen = new Pen(!Enabled ? Theme.Border : (_checked ? Theme.AmdRed : Theme.BorderLight), 1)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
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
        public string RecommendedKmd  = "26.11.2";
        public bool   RecommendIgpu;
        public string TopologySummary = "BC-160 Mini-DP";
    }

    internal static class HwProbe
    {
        private const string ClassRegSub = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
        private static readonly HashSet<string> Native26Am5Ids = new HashSet<string>(new[] { "164E","13C0" });
        private static readonly HashSet<string> Am5Rdna3Ids    = new HashSet<string>(new[] { "15BF","15C8","1900","1901","150E","1114","1681","1506" });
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
                                    if (u != null && u.IndexOf(@"AMD_UMD_Custom\26.11.2", StringComparison.OrdinalIgnoreCase) >= 0)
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
                foreach (var svc in new[] { @"SYSTEM\CurrentControlSet\Services\amduw23g-206089-9b4af6e9", @"SYSTEM\CurrentControlSet\Services\amduw23g", @"SYSTEM\CurrentControlSet\Services\amdwddmg" })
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

            // Routing recommendation (always Native WHQL 26.11.2 for BC-160; non-native 2nd AMD via MS Catalog)
            s.RecommendedKmd = "26.11.2";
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
            string ffx = @"C:\AMD_UMD_Custom\26.11.2\amdxcffx64.dll";
            string xc  = @"C:\AMD_UMD_Custom\26.11.2\amdxc64.dll";
            bool isNative26 = false;
            try
            {
                using (var svc = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\amduw23g-206089-9b4af6e9", false))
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
                        }
                    }
                }
            }
            catch { }
            if (!File.Exists(xc)) return isNative26 ? "stock" : "none";
            byte[] xcPatched = { 0x8D,0x41,0xDC,0x83,0xF8,0x03,0xEB,0x0F };
            byte[] litePat   = { 0x32,0xC9,0x81,0xFA,0x8F,0x00,0x00,0x00,0x75,0xE0,0xFF,0xC8,0x83,0xF8,0x7E,0x77,0xD9 };
            byte[] fullPat   = { 0x81,0x7C,0x24,0x34,0x8F,0x00,0x00,0x00,0x75,0x10,0x8B,0x4C,0x24,0x30,0x83,0xC1,0xD8,0x83,0xF9,0x27,0x90,0x90 };
            if (!MatchBytesAt(xc, 0x26B7E2, xcPatched)) return "stock";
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
        private string _lang;
        private readonly List<Action> _i18n = new List<Action>();
        private int _activeTab;
        private bool _isBusy;
        private Process _activeProc;

        private Panel _header, _tabUnderline;
        private Label _lblBrand, _tabInstall, _tabReady, _tabTools, _tabVerify, _lblLangRu, _lblLangEn;
        private Panel _pageInstall, _pageReady, _pageTools, _pageVerify;

        private bool IsRu { get { return _lang == "ru"; } }
        private string T(string ru, string en) { return IsRu ? ru : en; }
        private TCtrl L<TCtrl>(TCtrl c, string ru, string en) where TCtrl : Control
        {
            var lbl = c as Label;
            if (lbl != null) lbl.UseMnemonic = false;
            _i18n.Add(() => c.Text = T(ru, en));
            c.Text = T(ru, en);
            return c;
        }
        private static string LoadSavedLang()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\BC160_FSR4_Tray", false))
                {
                    string v = k != null ? (k.GetValue("UiLang") as string) : null;
                    if (v == "ru" || v == "en") return v;
                }
            }
            catch { }
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("ru", StringComparison.OrdinalIgnoreCase) ? "ru" : "en";
        }
        private void SetLanguage(string lang)
        {
            _lang = lang;
            try { using (var k = Registry.CurrentUser.CreateSubKey(@"Software\BC160_FSR4_Tray")) if (k != null) k.SetValue("UiLang", lang, RegistryValueKind.String); } catch { }
            if (_lblLangRu != null) _lblLangRu.ForeColor = IsRu ? Theme.AmdRed : Theme.TextSecondary;
            if (_lblLangEn != null) _lblLangEn.ForeColor = !IsRu ? Theme.AmdRed : Theme.TextSecondary;
            Text = T("AMD BC-160 — Установщик драйвера WHQL v4.0.6", "AMD BC-160 — WHQL Driver Installer v4.0.6");
            foreach (var a in _i18n) a();
            LayoutHeaderTabs();
            UpdateNetWarnText();
            PopulateHwCard();
            SyncDynamicStates();
            RenderReadinessReport();
            ApplyForcedMajorBanner();
            SwitchTab(_activeTab);
        }

        // Install tab controls
        private Panel _kvHwPanel;
        private SharpPanel _netWarnPanel;
        private Label _lblNetWarn;
        private FlatButton _btnKmd2451, _btnKmd22103;
        private FlatButton _btnSpptSafe, _btnSpptOc, _btnSpptNone;
        private FlatButton _btnFsrLite, _btnFsrFull, _btnFsrStock;
        private AdrenalinToggle _togCleanInstall, _togIgpu, _togUmd, _togOd8, _togAutoReboot;
        private FlatProgressBar _pbInstall;
        private Label _lblStatus;
        private TextBox _txtLog;
        private FlatButton _btnStartInstall, _btnReboot;
        private System.Windows.Forms.Timer _rebootTimer;
        private int _rebootCountdown;

        // Tools tab dynamic controls
        private AdrenalinToggle _dtUmd, _dtOd8, _dtHybrid, _dtMpo, _dtBootWake;
        private Label _stUmd, _stOd8, _stHybrid, _stMpo, _stBootWake;
        private FlatButton _btnToolFsrLite, _btnToolFsrFull, _btnToolFsrStock;
        private Label _lblFsrHeader, _lblToolsStatus;

        // Selected options
        private string _selKmd  = "26.11.2";
        private string _selSppt = "safe";
        private string _selFsr4 = "lite";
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
            _lang = LoadSavedLang();
            _hw = HwProbe.Collect();
            _selKmd = _hw.RecommendedKmd;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition   = FormStartPosition.CenterScreen;
            Size            = new Size(960, 650);
            BackColor       = Theme.BgWindow;
            ForeColor       = Theme.TextPrimary;
            Font            = Theme.FontBody;
            Text            = T("AMD BC-160 — Установщик драйвера WHQL v4.0.6", "AMD BC-160 — WHQL Driver Installer v4.0.6");
            DoubleBuffered  = true;

            BuildHeader();
            BuildInstallPage();
            BuildReadinessPage();
            BuildToolsPage();
            BuildVerifyPage();

            if (_forceCleanInstall && _togCleanInstall != null)
            {
                _togCleanInstall.SetCheckedSilent(true);
                _togCleanInstall.Enabled = false;
            }
            if (_resetSppt && _btnSpptSafe != null)
            {
                _selSppt = "safe";
                _btnSpptSafe.IsSelected = true; _btnSpptOc.IsSelected = false; _btnSpptNone.IsSelected = false;
            }

            SetLanguage(_lang);
            SwitchTab(0);
        }

        private void ApplyForcedMajorBanner()
        {
            if (!_forceCleanInstall || _txtLog == null || _isBusy) return;
            _lblStatus.ForeColor = Theme.WarnAmber;
            _lblStatus.Text = T("КРУПНЫЙ РЕЛИЗ: принудительная чистая переустановка", "MAJOR RELEASE: forced Clean Install active");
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
                Text = "BC-160  |  v4.0.6",
                Font = Theme.FontBrand, ForeColor = Theme.TextPrimary, AutoSize = true, Location = new Point(62, 15), BackColor = Color.Transparent
            };
            _lblBrand.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0); } };

            _tabInstall = L(MakeTab("УСТАНОВКА", 216, 0), "УСТАНОВКА", "INSTALL");
            _tabReady   = L(MakeTab("СОВМЕСТИМОСТЬ", 320, 1), "СОВМЕСТИМОСТЬ", "READINESS");
            _tabTools   = L(MakeTab("ИНСТРУМЕНТЫ", 460, 2), "ИНСТРУМЕНТЫ", "TOOLS");
            _tabVerify  = L(MakeTab("ПРОВЕРКА И ЛОГИ", 585, 3), "ПРОВЕРКА И ЛОГИ", "VERIFY & LOGS");

            _tabUnderline = new Panel { Height = 2, BackColor = Theme.AmdRed, Location = new Point(216, 46) };

            _lblLangRu = new Label { Text = "RU", Font = Theme.FontSection, Location = new Point(Width - 166, 17), AutoSize = true, Cursor = Cursors.Hand, BackColor = Color.Transparent };
            var lblLangSep = new Label { Text = "|", Font = Theme.FontSection, ForeColor = Theme.TextMuted, Location = new Point(Width - 144, 17), AutoSize = true, BackColor = Color.Transparent };
            _lblLangEn = new Label { Text = "EN", Font = Theme.FontSection, Location = new Point(Width - 132, 17), AutoSize = true, Cursor = Cursors.Hand, BackColor = Color.Transparent };
            _lblLangRu.Click += (s, e) => SetLanguage("ru");
            _lblLangEn.Click += (s, e) => SetLanguage("en");

            var btnMin = MakeCapBtn("—", Width - 94);
            btnMin.Click += (s, e) => WindowState = FormWindowState.Minimized;
            var btnClose = MakeCapBtn("×", Width - 48);
            btnClose.Font = new Font("Segoe UI", 13f);
            btnClose.MouseEnter += (s, e) => btnClose.BackColor = Theme.AmdRed;
            btnClose.MouseLeave += (s, e) => btnClose.BackColor = Theme.BgHeader;
            btnClose.Click += (s, e) => { if (!_isBusy) Close(); else MessageBox.Show(T("Дождитесь завершения операции.", "Please wait for the current operation to finish."), T("Выполняется", "Busy"), MessageBoxButtons.OK, MessageBoxIcon.Information); };

            _header.Controls.AddRange(new Control[] { _lblBrand, _tabInstall, _tabReady, _tabTools, _tabVerify, _tabUnderline, _lblLangRu, lblLangSep, _lblLangEn, btnMin, btnClose });
            Controls.Add(_header);
            LayoutHeaderTabs();
        }

        private void LayoutHeaderTabs()
        {
            if (_tabInstall == null || _lblBrand == null) return;
            int x = _lblBrand.Left + _lblBrand.PreferredWidth + 24;
            Label[] tabs = { _tabInstall, _tabReady, _tabTools, _tabVerify };
            foreach (var tb in tabs)
            {
                if (tb == null) continue;
                tb.Location = new Point(x, 16);
                x += tb.PreferredWidth + 20;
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
            _pageInstall.Visible = (idx == 0);
            _pageReady.Visible   = (idx == 1);
            _pageTools.Visible   = (idx == 2);
            _pageVerify.Visible  = (idx == 3);
            _tabInstall.ForeColor = idx == 0 ? Color.White : Theme.TextSecondary;
            _tabReady.ForeColor   = idx == 1 ? Color.White : Theme.TextSecondary;
            _tabTools.ForeColor   = idx == 2 ? Color.White : Theme.TextSecondary;
            _tabVerify.ForeColor  = idx == 3 ? Color.White : Theme.TextSecondary;
            Label c = idx == 0 ? _tabInstall : (idx == 1 ? _tabReady : (idx == 2 ? _tabTools : _tabVerify));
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

            // Left column: Hardware summary + Network warning
            var cardHw = new SharpPanel { Location = new Point(20, 16), Size = new Size(310, 278) };
            cardHw.Controls.Add(L(new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(14, 12), AutoSize = true }, "ОБНАРУЖЕННАЯ КОНФИГУРАЦИЯ", "DETECTED CONFIGURATION"));
            _kvHwPanel = new Panel { Location = new Point(14, 38), Size = new Size(282, 228), BackColor = Theme.BgPanel };
            cardHw.Controls.Add(_kvHwPanel);

            _netWarnPanel = new SharpPanel
            {
                Location = new Point(20, 306), Size = new Size(310, 86),
                LeftAccent = _hw.IsOnline ? Theme.WarnAmber : Theme.OkGreen
            };
            _lblNetWarn = new Label
            {
                Location = new Point(14, 10), Size = new Size(284, 68),
                Font = Theme.FontSmall,
                ForeColor = _hw.IsOnline ? Theme.WarnAmber : Theme.OkGreen
            };
            _netWarnPanel.Controls.Add(_lblNetWarn);

            // Right column: Installation options
            var cardOpt = new SharpPanel { Location = new Point(344, 16), Size = new Size(594, 376) };
            cardOpt.Controls.Add(L(new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(18, 12), AutoSize = true }, "ПАРАМЕТРЫ УСТАНОВКИ", "INSTALLATION OPTIONS"));

            // Kernel display (single Native WHQL 26.11.2 + parallel MS Catalog for any 2nd AMD GPU)
            cardOpt.Controls.Add(L(new Label { Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, Location = new Point(18, 38), AutoSize = true }, "Ядро Microsoft WHQL (для BC-160):", "Microsoft WHQL Kernel (for BC-160):"));
            _btnKmd2451 = L(new FlatButton { Location = new Point(18, 58), Size = new Size(558, 34), IsSelected = true },
                "WHQL 26.11.2 Native (32.0.21045.29003 — Mini-DP / AM5 / Intel / NV + MS Catalog GPU2)",
                "WHQL 26.11.2 Native (32.0.21045.29003 — Mini-DP / AM5 / Intel / NV + MS Catalog GPU2)");
            _btnKmd22103 = new FlatButton { Visible = false, Location = new Point(0, 0), Size = new Size(1, 1) };
            _btnKmd2451.Click += (s, e) => { _selKmd = "26.11.2"; _btnKmd2451.IsSelected = true; _btnKmd2451.Invalidate(); };

            // SPPT selector
            cardOpt.Controls.Add(L(new Label { Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, Location = new Point(18, 102), AutoSize = true }, "Профиль частот / SPPT (Tuning):", "Clock & Voltage Profile / SPPT (Tuning):"));
            _btnSpptSafe = L(new FlatButton { Location = new Point(18, 122),  Size = new Size(182, 32), IsSelected = true },  "Safe Stock 1570 МГц", "Safe Stock 1570 MHz");
            _btnSpptOc   = L(new FlatButton { Location = new Point(206, 122), Size = new Size(182, 32), IsSelected = false }, "OC Unlock 1800 МГц",  "OC Unlock 1800 MHz");
            _btnSpptNone = L(new FlatButton { Location = new Point(394, 122), Size = new Size(182, 32), IsSelected = false }, "Без SPPT (VBIOS)",    "No SPPT (Stock VBIOS)");
            Action<string> setSppt = m =>
            {
                _selSppt = m;
                _btnSpptSafe.IsSelected = (m == "safe"); _btnSpptOc.IsSelected = (m == "oc"); _btnSpptNone.IsSelected = (m == "none");
                _btnSpptSafe.Invalidate(); _btnSpptOc.Invalidate(); _btnSpptNone.Invalidate();
            };
            _btnSpptSafe.Click += (s, e) => setSppt("safe");
            _btnSpptOc.Click   += (s, e) => setSppt("oc");
            _btnSpptNone.Click += (s, e) => setSppt("none");

            // Toggles (function FIRST, technical name AFTER — 5 crisp rows at 28px step)
            int ty = 162;
            _togCleanInstall = AddOptToggle(cardOpt, "Удалить старые дрова AMD и кэш перед установкой (Clean Install)", "Wipe old AMD display drivers & shader cache first (Clean Install)", ty, true);
            _togIgpu         = AddOptToggle(cardOpt, "Драйвер на 2-ю AMD / встройку (AM5 встроен / Vega, RX 500, R7-R9 с MS Catalog)", "Install driver for 2nd AMD GPU / iGPU (AM5 built-in / Vega, RX 500, R7-R9 via MS Catalog)", ty + 28, _hw.RecommendIgpu);
            _togUmd          = AddOptToggle(cardOpt, "Установить MorePowerTool (патченный под BC-160 — частоты / вольтаж / кулер)", "Install MorePowerTool (patched for BC-160 — clocks / voltage / fan curve)", ty + 56, true);
            _togOd8          = AddOptToggle(cardOpt, "Разблокировка разгона, вольтажа и кулера в Adrenalin (Tuning / SPPT)", "Unlock overclock, voltage & fan sliders in Adrenalin (Tuning / SPPT)", ty + 84, true);
            _togAutoReboot   = AddOptToggle(cardOpt, "Автоперезагрузка ПК после установки (при белом экране — ждите)", "Auto-reboot PC after install (if screen turns white — just wait)", ty + 112, true);

            cardOpt.Controls.AddRange(new Control[] { _btnKmd2451, _btnKmd22103, _btnSpptSafe, _btnSpptOc, _btnSpptNone });

            // FSR 4 selector (unified build: Lite / Full / Skip FSR 4 for 100% clean anti-cheat install)
            if (_hw.IsFsr4Edition)
            {
                cardOpt.Controls.Add(L(new Label { Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, Location = new Point(18, 306), AutoSize = true }, "Масштабирование FSR 4 (можно не ставить — чистый драйвер для античитов):", "FSR 4 Upscaling (or skip for 100% clean stock anti-cheat driver):"));
                _btnFsrLite  = new FlatButton { Text = "FSR 4.1.2 Lite (4L)", Location = new Point(18, 326),  Size = new Size(182, 32), IsSelected = true };
                _btnFsrFull  = new FlatButton { Text = "FSR 4.1.2 Full (4F)", Location = new Point(206, 326), Size = new Size(182, 32), IsSelected = false };
                _btnFsrStock = L(new FlatButton { Location = new Point(394, 326), Size = new Size(182, 32), IsSelected = false }, "Не ставить FSR 4 (Чистый)", "Skip FSR 4 (Clean / EAC)");
                Action<string> setFsr = m =>
                {
                    _selFsr4 = m;
                    _btnFsrLite.IsSelected = (m == "lite"); _btnFsrFull.IsSelected = (m == "full"); _btnFsrStock.IsSelected = (m == "off");
                    _btnFsrLite.Invalidate(); _btnFsrFull.Invalidate(); _btnFsrStock.Invalidate();
                };
                _btnFsrLite.Click  += (s, e) => setFsr("lite");
                _btnFsrFull.Click  += (s, e) => setFsr("full");
                _btnFsrStock.Click += (s, e) => setFsr("off");
                cardOpt.Controls.AddRange(new Control[] { _btnFsrLite, _btnFsrFull, _btnFsrStock });
            }

            // Bottom: Live Log + Progress + Action Buttons
            var logBox = new SharpPanel { Location = new Point(20, 404), Size = new Size(918, 126), BackColor = Theme.BgInput };
            _txtLog = L(new TextBox
            {
                Location = new Point(10, 8), Size = new Size(898, 110),
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                BackColor = Theme.BgInput, ForeColor = Color.FromArgb(204, 204, 204),
                BorderStyle = BorderStyle.None, Font = Theme.FontMono
            }, "Готов к установке. Проверьте выбранное ядро и нажмите «УСТАНОВИТЬ ДРАЙВЕР».\r\nПримечание: если при установке (особенно вместе со встройкой) экран на BC-160 станет белым — не пугайтесь, просто дождитесь автоперезагрузки (или перезагрузите ПК вручную), после ребута изображение появится.",
               "Ready to install. Verify kernel selection and click INSTALL DRIVER.\r\nNote: if the BC-160 screen turns white during install (especially with an active iGPU), do not panic — just wait for auto-reboot (or reboot manually); display output appears right after reboot.");
            ApplyDarkTheme(_txtLog);
            logBox.Controls.Add(_txtLog);

            _pbInstall = new FlatProgressBar { Location = new Point(20, 538), Size = new Size(918, 6), Value = 0 };
            _lblStatus = L(new Label { Font = Theme.FontMono, ForeColor = Theme.TextSecondary, Location = new Point(456, 563), Size = new Size(482, 22), TextAlign = ContentAlignment.MiddleRight }, "Ожидание запуска...", "Waiting to start...");

            _btnStartInstall = L(new FlatButton { IsPrimary = true, Location = new Point(20, 554), Size = new Size(235, 38) }, "УСТАНОВИТЬ ДРАЙВЕР", "INSTALL DRIVER");
            _btnStartInstall.Click += async (s, e) => await RunInstallAsync();

            _btnReboot = L(new FlatButton { IsPrimary = false, Location = new Point(267, 554), Size = new Size(175, 38) }, "ПЕРЕЗАГРУЗИТЬ ПК", "REBOOT PC");
            _btnReboot.Click += (s, e) =>
            {
                if (_rebootTimer != null && _rebootTimer.Enabled)
                {
                    CancelAutoReboot();
                    return;
                }
                if (MessageBox.Show(T("Перезагрузить компьютер сейчас?", "Reboot your PC now?"), T("Перезагрузка", "Reboot"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    Process.Start("shutdown.exe", "/r /t 2");
            };

            _rebootTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _rebootTimer.Tick += (s, e) =>
            {
                _rebootCountdown--;
                if (_rebootCountdown <= 0)
                {
                    _rebootTimer.Stop();
                    _lblStatus.Text = T("Перезагрузка ПК...", "Rebooting PC...");
                    try { Process.Start("shutdown.exe", "/r /t 1"); } catch { }
                    return;
                }
                _lblStatus.ForeColor = Theme.WarnAmber;
                _lblStatus.Text = T("Автоперезагрузка через " + _rebootCountdown + " с... (нажмите «ОТМЕНИТЬ»)", "Auto-reboot in " + _rebootCountdown + "s... (click CANCEL)");
            };

            _pageInstall.Controls.AddRange(new Control[] { cardHw, _netWarnPanel, cardOpt, logBox, _pbInstall, _btnStartInstall, _btnReboot, _lblStatus });
            Controls.Add(_pageInstall);
        }

        private void UpdateNetWarnText()
        {
            if (_lblNetWarn == null) return;
            _netWarnPanel.LeftAccent = _hw.IsOnline ? Theme.WarnAmber : Theme.OkGreen;
            _lblNetWarn.ForeColor = _hw.IsOnline ? Theme.WarnAmber : Theme.OkGreen;
            _lblNetWarn.Text = _hw.IsOnline
                ? T("ИНТЕРНЕТ ПОДКЛЮЧЁН\r\nРекомендуется отключить LAN / Wi-Fi перед установкой, чтобы Windows Update не перезаписал драйвер в фоне.",
                    "INTERNET IS CONNECTED\r\nDisconnect LAN / Wi-Fi before installing so Windows Update does not overwrite the driver in background.")
                : T("ОФЛАЙН-РЕЖИМ (ОТЛИЧНО)\r\nИнтернет отключён — Windows Update не вмешается в установку WHQL-ядра.",
                    "OFFLINE MODE (OPTIMAL)\r\nInternet is disconnected — Windows Update will not interfere with WHQL kernel install.");
            _netWarnPanel.Invalidate();
        }

        private AdrenalinToggle AddOptToggle(Control parent, string ru, string en, int y, bool init)
        {
            var l = L(new Label { Font = Theme.FontBody, ForeColor = Theme.TextPrimary, Location = new Point(18, y), Size = new Size(510, 22) }, ru, en);
            var t = new AdrenalinToggle { Location = new Point(538, y + 1), Checked = init };
            parent.Controls.Add(l);
            parent.Controls.Add(t);
            return t;
        }

        private void PopulateHwCard()
        {
            _kvHwPanel.Controls.Clear();
            string curVer = (_hw.ActiveDriverVer == "Не установлен") ? T("Не установлен", "Not installed") : _hw.ActiveDriverVer;
            AddKv(_kvHwPanel, T("Видеокарта", "GPU Adapter"), string.IsNullOrEmpty(_hw.BcKeyIndex) ? T("BC-160 (новая)", "BC-160 (new)") : ("BC-160 [" + _hw.BcKeyIndex + "]"), 0);
            AddKv(_kvHwPanel, T("Текущее ядро", "Active Kernel"), curVer, 1);
            AddKv(_kvHwPanel, T("Схема вывода", "Display Path"), _hw.TopologySummary, 2, string.IsNullOrEmpty(_hw.LegacyNvidia) ? (Color?)null : Theme.WarnAmber);
            AddKv(_kvHwPanel, T("Авто-ядро", "Auto Kernel"), "WHQL " + _hw.RecommendedKmd, 3, Theme.OkGreen);
            AddKv(_kvHwPanel, T("Звук Mini-DP", "Mini-DP Audio"), _hw.DpAudioUnlocked ? T("Разблокирован (AB38)", "Unlocked (AB38)") : T("Скрыт VBIOS", "Hidden by VBIOS"), 4, _hw.DpAudioUnlocked ? Theme.OkGreen : Theme.TextSecondary);
            AddKv(_kvHwPanel, "Windows MPO", _hw.MpoDisabled ? T("Отключён (AM5 OK)", "Disabled (AM5 OK)") : T("Сток Windows", "Stock Windows"), 5);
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
                Text = T("Проверка совместимости платформы...", "Checking platform readiness..."),
                UseMnemonic = false
            };
            _lblReadyStats = new Label
            {
                Location = new Point(18, 41), Size = new Size(490, 18),
                Font = Theme.FontMono, ForeColor = Theme.TextSecondary,
                Text = T("Оценка видеокарты вывода, WDDM, PCIe, ОЗУ, файла подкачки, BIOS и драйверов...", "Checking display GPU, WDDM, PCIe, RAM, pagefile, BIOS and drivers..."),
                UseMnemonic = false
            };

            _btnReadyFix = L(new FlatButton { IsPrimary = true, Location = new Point(518, 18), Size = new Size(166, 34), Enabled = false }, "ИСПРАВИТЬ НАСТРОЙКИ", "FIX SETTINGS");
            _btnReadyFix.Click += async (s, e) => await FixReadinessSettingsAsync();

            _btnReadyRecheck = L(new FlatButton { Location = new Point(692, 18), Size = new Size(116, 34) }, "ПРОВЕРИТЬ", "RE-CHECK");
            _btnReadyRecheck.Click += async (s, e) => await RunReadinessCheckAsync();

            _btnReadyCopy = L(new FlatButton { Location = new Point(816, 18), Size = new Size(88, 34) }, "КОПИЯ", "COPY");
            _btnReadyCopy.Click += (s, e) =>
            {
                if (_readyReport == null) return;
                try
                {
                    Clipboard.SetText(_readyReport.BuildTextReport(IsRu));
                    _lblReadyStats.Text = T("[OK] Отчёт скопирован в буфер обмена.", "[OK] Report copied to clipboard.");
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
                if (it.CanAutoFix) curStr = (IsRu ? "[авто] " : "[auto] ") + curStr;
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
            if (_lblReadyVerdict != null) { _lblReadyVerdict.ForeColor = Theme.TextPrimary; _lblReadyVerdict.Text = T("Выполняется проверка платформы...", "Scanning platform compatibility..."); }
            try
            {
                _readyReport = await Task.Run(() => ReadinessChecker.RunLiveCheck());
                RenderReadinessReport();
            }
            catch (Exception ex)
            {
                if (_lblReadyVerdict != null) { _lblReadyVerdict.ForeColor = Theme.WarnAmber; _lblReadyVerdict.Text = T("Ошибка проверки", "Check failed"); }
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
            Color vc = _readyReport.FailCount > 0 ? Theme.AmdRed : (_readyReport.WarnCount > 0 ? Theme.WarnAmber : Theme.OkGreen);
            _readyBanner.LeftAccent = vc;
            _readyBanner.Invalidate();
            _lblReadyVerdict.ForeColor = vc;
            _lblReadyVerdict.Text = IsRu ? _readyReport.VerdictRu() : _readyReport.VerdictEn();
            _lblReadyStats.ForeColor = Theme.TextSecondary;
            _lblReadyStats.Text = string.Format("OK: {0}  |  WARN: {1}  |  FAIL: {2}  |  {3}: {4}",
                _readyReport.OkCount, _readyReport.WarnCount, _readyReport.FailCount,
                T("Авто-исправление", "Auto-fixable"), _readyReport.FixableCount);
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
            _lblReadyStats.Text = T("Применяются настройки реестра, Fast Startup, ASPM и стабильности...", "Applying registry, Fast Startup, ASPM and stability fixes...");
            _btnReadyFix.Enabled = false;
            _btnReadyRecheck.Enabled = false;
            string args = "-NoProfile -ExecutionPolicy Bypass -File \"" + _hw.ScriptPath + "\" -Lang " + _lang + " -GuiAction ApplyHotfix";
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
            c1.Controls.Add(L(new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(16, 14), AutoSize = true }, "ОБСЛУЖИВАНИЕ И УТИЛИТЫ", "MAINTENANCE & UTILITIES"));

            AddToolRow(c1,
                "Починить панель и ползунки разгона\r\n(Adrenalin 26.11.2 / Tuning / OpenCL)",
                "Repair Adrenalin UI, Tuning & OpenCL\r\n(Adrenalin 26.11.2 / OpenCL.dll)",
                "ПОЧИНИТЬ ADRENALIN", "REPAIR ADRENALIN", 52, true, async () => await RunActionAsync("RepairAdrenalin", switchToInstall: true));
            AddToolRow(c1,
                "Включить звук по Mini-DP / HDMI\r\n(UEFI Audio Unlocker, Secure Boot ON)",
                "Enable Mini-DP / HDMI audio\r\n(UEFI Audio Unlocker, Secure Boot ON)",
                "АНЛОКЕР ЗВУКА", "AUDIO UNLOCKER", 122, false, () => LaunchAudioTool());
            AddToolRow(c1,
                "Удалить старые дрова AMD и кэш\r\n(Полная очистка без установки)",
                "Wipe old AMD drivers & shader cache\r\n(Clean uninstall only)",
                "УДАЛИТЬ ДРАЙВЕРЫ", "WIPE AMD DRIVERS", 192, false, async () =>
            {
                if (MessageBox.Show(
                    T("Удалить все видеодрайверы AMD, Adrenalin и кэш шейдеров?\n(Intel, NVIDIA и чипсет AMD не затрагиваются.)",
                      "Remove all AMD display drivers, Adrenalin and shader caches?\n(Intel, NVIDIA and AMD Chipset drivers are untouched.)"),
                    T("Полная очистка AMD", "Clean AMD Driver Wipe"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                    await RunActionAsync("CleanAmdOnly", switchToInstall: true);
            });

            // Card 2: Dynamic Real-Time Switches (right — function FIRST, technical name AFTER)
            var c2 = new SharpPanel { Location = new Point(446, 16), Size = new Size(492, 268) };
            c2.Controls.Add(L(new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(16, 14), AutoSize = true }, "ДИНАМИЧЕСКИЕ ПЕРЕКЛЮЧАТЕЛИ РЕЖИМОВ", "DYNAMIC LIVE MODE TOGGLES"));

            AddDynamicToggleRow(c2,
                "Новые игры DX12 / Vulkan / OpenGL", "Modern DX12 / Vulkan / OpenGL",
                "(Стек UMD 26.11.2)", "(UMD 26.11.2 Stack)", 44, out _dtUmd, out _stUmd,
                async on => await RunActionAsync(on ? "ToggleUmdOn" : "ToggleUmdOff", switchToInstall: false));
            AddDynamicToggleRow(c2,
                "Разгон и кулер в Adrenalin (выкл. для EAC)", "Adrenalin OC & fan sliders (off for strict EAC)",
                "(OD8 Tuning Bridge)", "(OD8 Tuning Bridge)", 88, out _dtOd8, out _stOd8,
                async on => await RunActionAsync(on ? "ToggleOd8On" : "ToggleOd8Off", switchToInstall: false));
            AddDynamicToggleRow(c2,
                "Режим слепой карты без монитора в BC-160", "Headless BC-160 render-offload mode",
                "(Hybrid Mode)", "(Hybrid Mode)", 132, out _dtHybrid, out _stHybrid,
                async on => await RunActionAsync(on ? "ToggleHybridOn" : "ToggleHybridOff", switchToInstall: false));
            AddDynamicToggleRow(c2,
                "Фикс полос и зависаний 2D-окон на AM5", "Fix 2D window stripes & freezes on AM5",
                "(Откл. Windows MPO)", "(Disable Windows MPO)", 176, out _dtMpo, out _stMpo,
                async on => await RunActionAsync(on ? "ToggleMpoOff" : "ToggleMpoOn", switchToInstall: false));
            AddDynamicToggleRow(c2,
                "Авто-снятие Кода 43 при старте ПК на AM5", "Auto-clear cold-boot Code 43 on AM5",
                "(AM5 BootWake)", "(AM5 BootWake)", 220, out _dtBootWake, out _stBootWake,
                async on => await RunActionAsync(on ? "InstallBootWake" : "RemoveBootWake", switchToInstall: false));

            // Card 3: Dynamic FSR 4 + Updater & Backup launcher
            var c3 = new SharpPanel { Location = new Point(20, 298), Size = new Size(918, 114) };
            _lblFsrHeader = new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(16, 14), AutoSize = true };
            c3.Controls.Add(_lblFsrHeader);

            int bx = 16;
            if (_hw.IsFsr4Edition)
            {
                _btnToolFsrLite  = new FlatButton { Text = "FSR 4.1.2 LITE (4L)", Location = new Point(bx, 48), Size = new Size(165, 38) };
                _btnToolFsrLite.Click  += async (s, e) => await RunActionAsync("SetFsr4Lite", switchToInstall: false);
                _btnToolFsrFull  = new FlatButton { Text = "FSR 4.1.2 FULL (4F)", Location = new Point(bx + 175, 48), Size = new Size(165, 38) };
                _btnToolFsrFull.Click  += async (s, e) => await RunActionAsync("SetFsr4Full", switchToInstall: false);
                _btnToolFsrStock = L(new FlatButton { Location = new Point(bx + 350, 48), Size = new Size(175, 38) }, "STOCK AMD (АНТИЧИТ)", "STOCK AMD (ANTI-CHEAT)");
                _btnToolFsrStock.Click += async (s, e) => await RunActionAsync("SetFsr4Stock", switchToInstall: false);
                var bT = L(new FlatButton { Location = new Point(bx + 535, 48), Size = new Size(120, 38) }, "ТРЕЙ FSR 4", "FSR 4 TRAY");
                bT.Click += async (s, e) => await RunActionAsync("LaunchTray", switchToInstall: false);
                c3.Controls.AddRange(new Control[] { _btnToolFsrLite, _btnToolFsrFull, _btnToolFsrStock, bT });
                bx = 681;
            }
            var bUpd = L(new FlatButton { IsPrimary = !_hw.IsFsr4Edition, Location = new Point(bx, 48), Size = new Size(221, 38) }, "ОБНОВЛЕНИЯ И БЭКАПЫ", "UPDATES & BACKUPS");
            bUpd.Click += (s, e) => LaunchUpdater();
            c3.Controls.Add(bUpd);

            // Live status strip + Hint card
            _lblToolsStatus = L(new Label
            {
                Location = new Point(20, 420), Size = new Size(918, 20),
                Font = Theme.FontMono, ForeColor = Theme.TextSecondary
            }, "Переключатели показывают актуальное состояние системы. Клик применяет изменение сразу.",
               "Toggles reflect live system state. Click any switch to apply immediately.");

            var c4 = new SharpPanel { Location = new Point(20, 446), Size = new Size(918, 140), LeftAccent = Theme.AmdRed };
            c4.Controls.Add(L(new Label { Location = new Point(20, 14), Size = new Size(880, 114), Font = Theme.FontBody, ForeColor = Theme.TextSecondary },
                "СОВЕТЫ ПО НАСТРОЙКЕ:\r\n\r\n" +
                "• После смены UMD, Hybrid Mode или Windows MPO обязательно перезагрузите ПК.\r\n" +
                "• Для систем с AM5 iGPU + слепой BC-160: в BIOS включите Above 4G Decoding = ON, CSM = OFF, ReBAR = OFF.\r\n" +
                "• Вторая AMD GPU (AM4 Vega, RX Vega, RX 400/500, R7/R9, AM5 8000G) ставится параллельно из Microsoft Update Catalog (нужен интернет).\r\n" +
                "• Перед запуском онлайн-игр с античитами (PUBG / Fortnite / EAC / BattlEye) выберите Stock AMD (Античит).",
                "CONFIGURATION TIPS:\r\n\r\n" +
                "• Always reboot your PC after switching UMD, Hybrid Mode, or Windows MPO.\r\n" +
                "• For AM5 iGPU + headless BC-160: set Above 4G Decoding = ON, CSM = OFF, ReBAR = OFF in BIOS.\r\n" +
                "• Secondary AMD GPUs (AM4 Vega, RX Vega, RX 400/500, R7/R9, AM5 8000G) install side-by-side from Microsoft Update Catalog (internet required).\r\n" +
                "• Before launching online anti-cheat games (PUBG / Fortnite / EAC / BattlEye), switch to Stock AMD (Anti-Cheat)."));

            _pageTools.Controls.AddRange(new Control[] { c1, c2, c3, _lblToolsStatus, c4 });
            Controls.Add(_pageTools);
        }

        private void AddToolRow(Control parent, string descRu, string descEn, string btnRu, string btnEn, int y, bool primary, Action onClick)
        {
            parent.Controls.Add(L(new Label { Font = Theme.FontSmall, ForeColor = Theme.TextPrimary, Location = new Point(16, y + 4), Size = new Size(222, 38) }, descRu, descEn));
            var b = L(new FlatButton { IsPrimary = primary, Location = new Point(242, y + 4), Size = new Size(154, 34) }, btnRu, btnEn);
            b.Click += (s, e) => onClick();
            parent.Controls.Add(b);
        }

        private void AddDynamicToggleRow(Control parent, string funcRu, string funcEn, string techRu, string techEn, int y, out AdrenalinToggle tog, out Label statusLbl, Action<bool> onToggle)
        {
            parent.Controls.Add(L(new Label { Font = Theme.FontBody, ForeColor = Theme.TextPrimary, Location = new Point(16, y), Size = new Size(344, 18) }, funcRu, funcEn));
            parent.Controls.Add(L(new Label { Font = Theme.FontSmall, ForeColor = Theme.TextMuted, Location = new Point(16, y + 18), Size = new Size(280, 16) }, techRu, techEn));
            statusLbl = new Label { Text = "OFF", Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, Location = new Point(362, y + 10), Size = new Size(68, 16), TextAlign = ContentAlignment.MiddleRight };
            tog = new AdrenalinToggle { Location = new Point(438, y + 9) };
            AdrenalinToggle captured = tog;
            tog.CheckedChanged += (s, e) => onToggle(captured.Checked);
            parent.Controls.Add(statusLbl);
            parent.Controls.Add(tog);
            if (y < 210)
                parent.Controls.Add(new Panel { Location = new Point(16, y + 38), Size = new Size(460, 1), BackColor = Theme.Divider });
        }

        private void SyncDynamicStates()
        {
            if (_hw.IsNative26)
            {
                SetToggleVisual(_dtUmd, _stUmd, true, T("ВСТРОЕН", "BUILT-IN"), T("СТОК", "STOCK"));
                SetToggleVisual(_dtOd8, _stOd8, true, T("НАТИВ", "NATIVE"), "EAC");
                if (_dtUmd != null) _dtUmd.Enabled = false;
                if (_dtOd8 != null) _dtOd8.Enabled = false;
            }
            else
            {
                SetToggleVisual(_dtUmd, _stUmd, _hw.Umd26112Active,  T("ВКЛ", "ON"), T("СТОК", "STOCK"));
                SetToggleVisual(_dtOd8, _stOd8, _hw.Od8BridgeActive, T("ВКЛ", "ON"), "EAC");
                if (_dtUmd != null) _dtUmd.Enabled = !_isBusy;
                if (_dtOd8 != null) _dtOd8.Enabled = !_isBusy;
            }
            SetToggleVisual(_dtHybrid,   _stHybrid,   _hw.HybridModeActive, T("ВКЛ", "ON"), T("ВЫКЛ", "OFF"));
            SetToggleVisual(_dtMpo,      _stMpo,      _hw.MpoDisabled,      T("ВЫКЛ MPO", "MPO OFF"), T("СТОК", "STOCK"));
            SetToggleVisual(_dtBootWake, _stBootWake, _hw.BootWakeActive,   T("ВКЛ", "ON"), T("ВЫКЛ", "OFF"));

            if (_hw.IsFsr4Edition && _btnToolFsrLite != null)
            {
                string m = _hw.Fsr4ActiveMode ?? "none";
                _btnToolFsrLite.IsPrimary  = (m == "lite");  _btnToolFsrLite.IsSelected  = false; _btnToolFsrLite.Invalidate();
                _btnToolFsrFull.IsPrimary  = (m == "full");  _btnToolFsrFull.IsSelected  = false; _btnToolFsrFull.Invalidate();
                _btnToolFsrStock.IsPrimary = (m == "stock"); _btnToolFsrStock.IsSelected = false; _btnToolFsrStock.Invalidate();

                string labelState = m == "lite" ? "FSR 4.1.2 LITE (4L)"
                    : (m == "full" ? "FSR 4.1.2 FULL (4F)"
                    : (m == "stock" ? T("STOCK AMD (АНТИЧИТ)", "STOCK AMD (ANTI-CHEAT)") : T("НЕ УСТАНОВЛЕН", "NOT INSTALLED")));
                _lblFsrHeader.Text = T("МАСШТАБИРОВАНИЕ FSR 4.1.2 / АНТИЧИТ  —  АКТИВНО: ", "FSR 4.1.2 UPSCALING / ANTI-CHEAT  —  ACTIVE: ") + labelState;
            }
            else if (_lblFsrHeader != null)
            {
                _lblFsrHeader.Text = T("ЦЕНТР ОБНОВЛЕНИЙ И БЭКАПОВ", "UPDATE & BACKUP CENTER");
            }
        }

        private static void SetToggleVisual(AdrenalinToggle t, Label st, bool active, string onText, string offText)
        {
            if (t == null || st == null) return;
            t.SetCheckedSilent(active);
            st.Text = active ? onText : offText;
            st.ForeColor = active ? Theme.OkGreen : Theme.TextMuted;
        }

        private void SetToolsEnabled(bool enabled)
        {
            if (_dtUmd != null) _dtUmd.Enabled = enabled && !_hw.IsNative26;
            if (_dtOd8 != null) _dtOd8.Enabled = enabled && !_hw.IsNative26;
            foreach (var t in new[] { _dtHybrid, _dtMpo, _dtBootWake })
                if (t != null) t.Enabled = enabled;
            foreach (var b in new[] { _btnToolFsrLite, _btnToolFsrFull, _btnToolFsrStock })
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
            var bVer = L(new FlatButton { IsPrimary = true, Location = new Point(14, 12), Size = new Size(218, 34) }, "ПРОВЕРИТЬ ПОДПИСИ И EAC", "VERIFY SIGNATURES & EAC");
            bVer.Click += async (s, e) => await RunVerifyIntoBoxAsync("VerifyEac");

            var bDiag = L(new FlatButton { Location = new Point(244, 12), Size = new Size(220, 34) }, "СОБРАТЬ ДИАГНОСТИКУ (.TXT)", "COLLECT DIAGNOSTICS (.TXT)");
            bDiag.Click += async (s, e) => await RunVerifyIntoBoxAsync("CollectDiag");

            var bSend = L(new FlatButton { Location = new Point(476, 12), Size = new Size(225, 34) }, "ОТПРАВИТЬ ЛОГ / ОБНОВЛЕНИЯ", "SEND LOG / UPDATES");
            bSend.Click += (s, e) => LaunchUpdater();

            var bCli = L(new FlatButton { Location = new Point(774, 12), Size = new Size(130, 34) }, "КОНСОЛЬ (.BAT)", "CONSOLE (.BAT)");
            bCli.Click += (s, e) =>
            {
                string bat = Path.Combine(_hw.PackRoot, "Install_BC160_WHQL_v4.0.bat");
                if (!File.Exists(bat)) bat = Path.Combine(_hw.PackRoot, "Install_BC160_WHQL_v3.0.bat");
                if (File.Exists(bat)) Process.Start(new ProcessStartInfo(bat, "--cli") { WorkingDirectory = _hw.PackRoot, UseShellExecute = true });
            };
            bar.Controls.AddRange(new Control[] { bVer, bDiag, bSend, bCli });

            var box = new SharpPanel { Location = new Point(20, 86), Size = new Size(918, 500), BackColor = Theme.BgInput };
            _txtVerifyLog = new TextBox
            {
                Location = new Point(12, 10), Size = new Size(894, 480),
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                BackColor = Theme.BgInput, ForeColor = Theme.TextPrimary,
                BorderStyle = BorderStyle.None, Font = Theme.FontMono,
                Text = T("Нажмите «ПРОВЕРИТЬ ПОДПИСИ И EAC» для аудита драйвера и античитов,\r\nили «СОБРАТЬ ДИАГНОСТИКУ (.TXT)» для сохранения полного отчёта.",
                         "Click VERIFY SIGNATURES & EAC for a plain-language driver and anti-cheat audit,\r\nor COLLECT DIAGNOSTICS (.TXT) to save a full system report.")
            };
            ApplyDarkTheme(_txtVerifyLog);
            box.Controls.Add(_txtVerifyLog);

            _pageVerify.Controls.AddRange(new Control[] { bar, box });
            Controls.Add(_pageVerify);
        }

        // =====================================================================
        // PowerShell Backend Execution
        // =====================================================================
        private async Task RunInstallAsync()
        {
            if (_isBusy) return;
            if (!File.Exists(_hw.ScriptPath))
            {
                MessageBox.Show(T("Не найден скрипт установщика:\n", "Installer script not found:\n") + _hw.ScriptPath, T("Ошибка", "Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (_hw.IsOnline)
            {
                var r = MessageBox.Show(
                    T("Интернет сейчас подключён.\nWindows Update может в фоне перебить ядро драйвера во время установки.\n\nПродолжить установку всё равно?",
                      "Internet is currently connected.\nWindows Update may overwrite the driver kernel in background.\n\nContinue installation anyway?"),
                    T("Предупреждение — Интернет включён", "Warning — Internet Connected"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (r != DialogResult.Yes) return;
            }

            var sbArgs = new StringBuilder();
            sbArgs.Append("-NoProfile -ExecutionPolicy Bypass -File \"" + _hw.ScriptPath + "\"");
            sbArgs.Append(" -Lang " + _lang + " -GuiAction Install");
            sbArgs.Append(" -KernelChoice " + _selKmd);
            sbArgs.Append(" -InstallIgpuChoice " + (_togIgpu.Checked ? "yes" : "no"));
            sbArgs.Append(" -SpptChoice " + _selSppt);
            sbArgs.Append(" -EnableUmdChoice yes");
            sbArgs.Append(" -InstallMptChoice " + (_togUmd.Checked ? "yes" : "no"));
            sbArgs.Append(" -EnableOd8Choice " + (_togOd8.Checked ? "yes" : "no"));
            if (_hw.IsFsr4Edition) sbArgs.Append(" -Fsr4Choice " + _selFsr4);
            if (_togCleanInstall.Checked || _forceCleanInstall) sbArgs.Append(" -CleanInstall");

            _txtLog.Clear();
            _pbInstall.Value = 5;
            _lblStatus.ForeColor = Theme.TextSecondary;
            _lblStatus.Text = _togCleanInstall.Checked
                ? T("Очистка старых драйверов и установка...", "Wiping old AMD drivers & installing...")
                : T("Установка драйвера BC-160...", "Installing BC-160 driver...");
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
            _btnReboot.Text = T("ОТМЕНИТЬ РЕБУТ", "CANCEL REBOOT");
            _btnReboot.Invalidate();
            _lblStatus.ForeColor = Theme.WarnAmber;
            _lblStatus.Text = T("Автоперезагрузка через 10 с... (нажмите «ОТМЕНИТЬ»)", "Auto-reboot in 10s... (click CANCEL)");
            _rebootTimer.Start();
        }

        private void CancelAutoReboot()
        {
            if (_rebootTimer != null) _rebootTimer.Stop();
            _btnReboot.IsPrimary = false;
            _btnReboot.Text = T("ПЕРЕЗАГРУЗИТЬ ПК", "REBOOT PC");
            _btnReboot.Invalidate();
            _lblStatus.ForeColor = Theme.OkGreen;
            _lblStatus.Text = T("Автоперезагрузка отменена. Перезагрузите ПК вручную.", "Auto-reboot cancelled. Reboot your PC manually.");
        }

        private async Task RunActionAsync(string actionName, bool switchToInstall = true)
        {
            if (_isBusy) { SyncDynamicStates(); return; }
            if (switchToInstall) SwitchTab(0);
            _txtLog.Clear();
            _pbInstall.Value = 10;
            _lblStatus.ForeColor = Theme.TextSecondary;
            _lblStatus.Text = T("Выполняется: ", "Running: ") + actionName + "...";
            if (_lblToolsStatus != null)
            {
                _lblToolsStatus.ForeColor = Theme.WarnAmber;
                _lblToolsStatus.Text = T("Применяется изменение (", "Applying change (") + actionName + ")...";
            }
            string args = "-NoProfile -ExecutionPolicy Bypass -File \"" + _hw.ScriptPath + "\" -Lang " + _lang + " -GuiAction " + actionName;
            int code = await RunPsBackendAsync(args, _txtLog, updateProgress: true);
            _hw = HwProbe.Collect();
            PopulateHwCard();
            SyncDynamicStates();
            if (_lblToolsStatus != null)
            {
                _lblToolsStatus.ForeColor = (code == 0) ? Theme.OkGreen : Theme.WarnAmber;
                _lblToolsStatus.Text = (code == 0)
                    ? T("[OK] Изменение применено (" + actionName + "). Подробности в логе на вкладке «УСТАНОВКА».",
                        "[OK] Change applied (" + actionName + "). Details logged on the INSTALL tab.")
                    : T("[ВНИМАНИЕ] Операция завершилась с кодом " + code + " — см. лог на вкладке «УСТАНОВКА».",
                        "[WARN] Finished with exit code " + code + " — see INSTALL tab log.");
            }
        }

        private async Task RunVerifyIntoBoxAsync(string actionName)
        {
            if (_isBusy) return;
            _txtVerifyLog.Clear();
            _txtVerifyLog.AppendText(T("Запуск проверки...\r\n", "Running audit...\r\n"));
            string args = "-NoProfile -ExecutionPolicy Bypass -File \"" + _hw.ScriptPath + "\" -Lang " + _lang + " -GuiAction " + actionName;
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
                    _lblStatus.Text = (exitCode == 0)
                        ? T("Готово! Перезагрузите ПК для применения изменений.", "Done! Reboot your PC to apply changes.")
                        : (T("Завершено с кодом ", "Finished with exit code ") + exitCode);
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
