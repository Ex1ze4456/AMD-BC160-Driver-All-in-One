// BC160_Updater.exe — AMD Software: Adrenalin Edition Styled Updater + Backup & Rollback Manager
// Strictly flat dark Adrenalin UI (#121212 / #1C1C1C / #ED1C24), zero rounded AI chrome.
// Features:
//   - Optional background tray check + native Windows notifications (never forces updates)
//   - Delta/Hotfix ZIP & Full 7z download with live MB/s speed, ETA, SHA-256 verification
//   - Full System Backup & 1-Click Rollback (Registry, SPPT, UMD 26.11.2, FSR4, OD8 Bridge, System32 ADL, WHQL INF)
//   - Auto-backup before applying any update
// by @Ex1zeQuat

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;
using BC160Readiness;

namespace BC160Updater
{
    // =========================================================================
    // Exact AMD Software: Adrenalin Edition Palette & Flat Controls
    // =========================================================================
    internal static class Theme
    {
        public static readonly Color BgWindow      = Color.FromArgb(18, 18, 18);     // #121212
        public static readonly Color BgHeader      = Color.FromArgb(26, 26, 26);     // #1A1A1A
        public static readonly Color BgPanel       = Color.FromArgb(28, 28, 28);     // #1C1C1C
        public static readonly Color BgPanelAlt    = Color.FromArgb(22, 22, 22);     // #161616
        public static readonly Color BgInput       = Color.FromArgb(17, 17, 17);     // #111111
        public static readonly Color BgRowSel      = Color.FromArgb(46, 20, 22);     // #2E1416
        public static readonly Color Border        = Color.FromArgb(46, 46, 46);     // #2E2E2E
        public static readonly Color BorderLight   = Color.FromArgb(68, 68, 68);     // #444444
        public static readonly Color Divider       = Color.FromArgb(38, 38, 38);     // #262626

        public static readonly Color AmdRed        = Color.FromArgb(237, 28, 36);    // #ED1C24
        public static readonly Color AmdRedHover   = Color.FromArgb(255, 48, 56);    // #FF3038
        public static readonly Color AmdRedDown    = Color.FromArgb(196, 20, 27);    // #C4141B

        public static readonly Color BtnSec        = Color.FromArgb(38, 38, 38);     // #262626
        public static readonly Color BtnSecHover   = Color.FromArgb(52, 52, 52);     // #343434
        public static readonly Color BtnSecDown    = Color.FromArgb(30, 30, 30);     // #1E1E1E
        public static readonly Color BtnDisabled   = Color.FromArgb(32, 32, 32);

        public static readonly Color TextPrimary   = Color.FromArgb(242, 242, 242);  // #F2F2F2
        public static readonly Color TextSecondary = Color.FromArgb(158, 158, 158);  // #9E9E9E
        public static readonly Color TextMuted     = Color.FromArgb(105, 105, 105);  // #696969
        public static readonly Color OkGreen       = Color.FromArgb(52, 199, 89);    // #34C759
        public static readonly Color WarnAmber     = Color.FromArgb(235, 175, 45);   // #EBAF2D

        public static readonly PrivateFontCollection CustomFonts = new PrivateFontCollection();
        private static readonly string HeadingFamily;
        private static readonly string BodyFamily;

        public static readonly Font FontBrand;
        public static readonly Font FontTab;
        public static readonly Font FontSection;
        public static readonly Font FontTitle;
        public static readonly Font FontBody;
        public static readonly Font FontBodyBold;
        public static readonly Font FontSmall;
        public static readonly Font FontMono = new Font("Consolas", 8.5f, FontStyle.Regular);

        static Theme()
        {
            LoadLocalFonts();
            HeadingFamily = PickFontFamily(new[] { "Klavika", "Klavika Medium", "Klavika Bold", "Klavika Basic", "Effra", "Segoe UI" });
            BodyFamily    = PickFontFamily(new[] { "Effra", "Effra Medium", "Klavika", "Segoe UI" });

            FontBrand    = MakeFont(HeadingFamily, 11.0f, FontStyle.Bold);
            FontTab      = MakeFont(HeadingFamily, 9.25f, FontStyle.Bold);
            FontSection  = MakeFont(HeadingFamily, 8.75f, FontStyle.Bold);
            FontTitle    = MakeFont(HeadingFamily, 13.5f, FontStyle.Bold);
            FontBody     = MakeFont(BodyFamily,    9.0f,  FontStyle.Regular);
            FontBodyBold = MakeFont(BodyFamily,    9.0f,  FontStyle.Bold);
            FontSmall    = MakeFont(BodyFamily,    8.25f, FontStyle.Regular);
        }

        private static void LoadLocalFonts()
        {
            string[] dirs = {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Fonts"),
                Path.Combine(Engine.CustomRoot, "Fonts")
            };
            foreach (var d in dirs)
            {
                if (!Directory.Exists(d)) continue;
                foreach (var f in Directory.GetFiles(d, "*.*"))
                {
                    if (f.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".otf", StringComparison.OrdinalIgnoreCase))
                        try { CustomFonts.AddFontFile(f); } catch { }
                }
            }
        }

        private static string PickFontFamily(string[] preferred)
        {
            foreach (var pref in preferred)
            {
                foreach (var fam in CustomFonts.Families)
                    if (fam.Name.IndexOf(pref, StringComparison.OrdinalIgnoreCase) >= 0) return fam.Name;
                using (var inst = new InstalledFontCollection())
                    foreach (var fam in inst.Families)
                        if (fam.Name.IndexOf(pref, StringComparison.OrdinalIgnoreCase) >= 0) return fam.Name;
            }
            return "Segoe UI";
        }

        private static Font MakeFont(string family, float size, FontStyle style)
        {
            foreach (var fam in CustomFonts.Families)
            {
                if (string.Equals(fam.Name, family, StringComparison.OrdinalIgnoreCase))
                {
                    if (!fam.IsStyleAvailable(style)) style = FontStyle.Regular;
                    return new Font(fam, size, style);
                }
            }
            return new Font(family, size, style);
        }
    }

    // Sharp flat rectangular Adrenalin button (0px corner radius)
    internal sealed class FlatButton : Control
    {
        public bool IsPrimary { get; set; }
        private bool _hover;
        private bool _down;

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
            Color bg;
            Color fg;
            Color border;

            if (!Enabled)
            {
                bg = Theme.BtnDisabled;
                fg = Theme.TextMuted;
                border = Theme.Border;
            }
            else if (IsPrimary)
            {
                bg = _down ? Theme.AmdRedDown : (_hover ? Theme.AmdRedHover : Theme.AmdRed);
                fg = Color.White;
                border = bg;
            }
            else
            {
                bg = _down ? Theme.BtnSecDown : (_hover ? Theme.BtnSecHover : Theme.BtnSec);
                fg = Theme.TextPrimary;
                border = _hover ? Color.FromArgb(95, 95, 95) : Theme.BorderLight;
            }

            using (var br = new SolidBrush(bg))
                g.FillRectangle(br, ClientRectangle);
            using (var pen = new Pen(border, 1))
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);

            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    // Exact Adrenalin rectangular toggle switch (dark track -> #ED1C24 when ON, crisp white square thumb)
    internal sealed class AdrenalinToggle : Control
    {
        private bool _checked;
        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set { if (_checked != value) { _checked = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } }
        }

        public AdrenalinToggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Size = new Size(38, 18);
            Cursor = Cursors.Hand;
        }

        protected override void OnClick(EventArgs e)
        {
            if (!Enabled) return;
            Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.BgPanel);
            Color onCol = Theme.OkGreen;
            Color offCol = Color.FromArgb(204, 46, 52);
            Color track = !Enabled ? Color.FromArgb(44, 44, 44) : (_checked ? onCol : offCol);
            using (var br = new SolidBrush(track))
                g.FillRectangle(br, 0, 0, Width, Height);
            using (var pen = new Pen(!Enabled ? Theme.Border : track, 1))
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);

            int thumbW = 14;
            int thumbX = _checked ? (Width - thumbW - 2) : 2;
            using (var tbr = new SolidBrush(Enabled ? Color.White : Theme.TextMuted))
                g.FillRectangle(tbr, thumbX, 2, thumbW, Height - 4);
        }

        public void SetCheckedSilent(bool v)
        {
            if (_checked != v) { _checked = v; Invalidate(); }
        }
    }

    // Sharp flat 1px bordered panel
    internal sealed class SharpPanel : Panel
    {
        public Color BorderColor { get; set; }
        public Color LeftAccent { get; set; }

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
            {
                using (var br = new SolidBrush(LeftAccent))
                    e.Graphics.FillRectangle(br, 0, 0, 3, Height);
            }
        }
    }

    // Flat red progress bar (0px corners, no gloss)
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
            var g = e.Graphics;
            using (var bg = new SolidBrush(Color.FromArgb(40, 40, 40)))
                g.FillRectangle(bg, ClientRectangle);
            if (_value > 0)
            {
                int w = (int)Math.Round(Width * (_value / 100.0));
                using (var fg = new SolidBrush(Theme.AmdRed))
                    g.FillRectangle(fg, 0, 0, w, Height);
            }
        }
    }

    // =========================================================================
    // Data Models
    // =========================================================================
    internal sealed class LocalStatus
    {
        public string PackageVersion = "4.0.8";
        public string Edition        = "FSR4-Lite"; // "FSR4-Lite" or "Clean"
        public string BcKeyIndex     = "";
        public string BcKeyPath      = "";
        public string DriverDesc     = "Не найден";
        public string DriverVer      = "N/A";
        public string KernelLabel    = "N/A";
        public string InfPath        = "";
        public string DriverStoreDir = "";
        public string UmdVersion     = "N/A";
        public string UmdSignature   = "N/A";
        public string Fsr4Mode       = "OFF";
        public int    SpptBytes      = 0;
        public int    DceVm          = -1;
        public int    DisableWs      = -1;
        public string DpAudioStatus  = "Нет (1002:AB38 скрыт)";
        public bool   DpAudioUnlocked = false;
        public bool   HasOd8Bridge   = false;
        public bool   Umd26112Active = false;
        public bool   HybridModeActive = false;
        public bool   MpoDisabled    = false;
        public bool   BootWakeActive = false;
        public bool   HasFsr4Assets  = false;
        public bool   IsNative26     = false;
        public int    BacoSupport    = -1;
        public int    GfxOffControl  = -1;
        public int    BackingStore   = -1;
        public int    KmdTdrDelay    = -1;
        public string LegacyNvidia   = "";
        public string Fsr4ShortMode  = "none";
        public string InstallDir     = "";
    }

    internal sealed class RemoteManifest
    {
        public string LatestVersion   = "";
        public string UmdVersion      = "";
        public string KmdVersions     = "";
        public string ReleaseUrl      = "https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/latest";
        public string ChangelogRu     = "";
        public string ChangelogEn     = "";
        public string UpdateType        = "hotfix"; // "hotfix" | "full" | "major" | "breaking"
        public bool   IsDelta           = false;
        public bool   ForceCleanInstall = false;
        public bool   WipeOldPackage    = false;
        public bool   PreserveSppt      = true;
        public bool   RequiresOffline   = true;
        public string DownloadUrl     = "";
        public string ExpectedSha256  = "";
        public long   ExpectedSize    = 0;
        public List<string> LogUploadUrls = new List<string>();
        public string ErrorMessage    = "";
    }

    internal sealed class BackupMeta
    {
        public string Id             = "";
        public string FolderPath     = "";
        public string CreatedAt      = "";
        public string Label          = "";
        public string PackageVersion = "";
        public string Edition        = "";
        public string BcKeyIndex     = "";
        public string DriverVer      = "";
        public string InfName        = "";
        public string DriverStoreInf = "";
        public string UmdVersion     = "";
        public string Fsr4Mode       = "";
        public int    SpptBytes      = 0;
        public long   TotalBytes     = 0;
    }

    // =========================================================================
    // Core Driver Inspection, Manifest Fetch, Backup & Rollback Engine
    // =========================================================================
    internal static class Engine
    {
        public const string RepoSlug       = "Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper";
        public const string ManifestApiUrl = "https://api.github.com/repos/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/contents/update_manifest.json";
        public const string ManifestUrl    = "https://raw.githubusercontent.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/main/update_manifest.json";
        public const string ClassRegSub    = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
        public const string CustomRoot     = @"C:\AMD_UMD_Custom";
        public const string UmdDir         = @"C:\AMD_UMD_Custom\26.11.2";
        public const string Fsr4AssetsDir  = @"C:\AMD_UMD_Custom\FSR4_Assets";
        public const string BackupsRoot    = @"C:\AMD_UMD_Custom\Backups";
        public const string VersionFile    = @"C:\AMD_UMD_Custom\installed_version.json";
        public const string PrefsRegKey    = @"Software\BC160_Updater";
        public const string AutostartTask  = "BC160_Updater_Tray";
        public const string CNextDir       = @"C:\Program Files\AMD\CNext\CNext";

        private static readonly byte[] PatXcPatched = { 0x8D,0x41,0xDC,0x83,0xF8,0x03,0xEB,0x0F };
        private static readonly byte[] PatFfxLite   = { 0x32,0xC9,0x81,0xFA,0x8F,0x00,0x00,0x00 };
        private static readonly byte[] PatFfxFull   = { 0x90,0x90 };

        public static bool IsAdministrator()
        {
            try
            {
                using (var id = WindowsIdentity.GetCurrent())
                    return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        public static bool GetBoolPref(string name, bool defVal)
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(PrefsRegKey, false))
                {
                    if (k == null) return defVal;
                    object v = k.GetValue(name);
                    if (v is int) return ((int)v) != 0;
                }
            }
            catch { }
            return defVal;
        }

        public static void SetBoolPref(string name, bool val)
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(PrefsRegKey))
                    if (k != null) k.SetValue(name, val ? 1 : 0, RegistryValueKind.DWord);
            }
            catch { }
        }

        public static string GetStringPref(string name, string defVal)
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(PrefsRegKey, false))
                {
                    if (k == null) return defVal;
                    var v = k.GetValue(name) as string;
                    return string.IsNullOrEmpty(v) ? defVal : v;
                }
            }
            catch { return defVal; }
        }

        public static void SetStringPref(string name, string val)
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(PrefsRegKey))
                    if (k != null) k.SetValue(name, val ?? "", RegistryValueKind.String);
            }
            catch { }
        }

        public static int GetIntPref(string name, int defVal)
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(PrefsRegKey, false))
                {
                    if (k == null) return defVal;
                    object v = k.GetValue(name);
                    if (v is int) return (int)v;
                }
            }
            catch { }
            return defVal;
        }

        public static void SetIntPref(string name, int val)
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(PrefsRegKey))
                    if (k != null) k.SetValue(name, val, RegistryValueKind.DWord);
            }
            catch { }
        }

        public static string GetBackupsRoot()
        {
            string p = GetStringPref("BackupDir", BackupsRoot);
            return string.IsNullOrWhiteSpace(p) ? BackupsRoot : p.Trim();
        }

        public static void SetBackupsRoot(string dir)
        {
            if (!string.IsNullOrWhiteSpace(dir)) SetStringPref("BackupDir", dir.Trim());
        }

        public static int GetMaxBackups()
        {
            int v = GetIntPref("MaxBackups", 5);
            return Math.Max(0, Math.Min(50, v));
        }

        public static void SetMaxBackups(int val)
        {
            SetIntPref("MaxBackups", Math.Max(0, Math.Min(50, val)));
        }

        public static bool IsDesktopMenuEnabled()
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Classes\DesktopBackground\Shell\BC160Software", false))
                    return k != null;
            }
            catch { return false; }
        }

        public static void SetDesktopMenu(bool enable)
        {
            const string regPath = @"SOFTWARE\Classes\DesktopBackground\Shell\BC160Software";
            if (!enable)
            {
                try { Registry.LocalMachine.DeleteSubKeyTree(regPath, false); } catch { }
                return;
            }
            string targetExe = Path.Combine(CustomRoot, "BC160_Updater.exe");
            string curExe = Process.GetCurrentProcess().MainModule.FileName;
            try
            {
                Directory.CreateDirectory(CustomRoot);
                if (!File.Exists(targetExe) && File.Exists(curExe))
                    File.Copy(curExe, targetExe, true);
            }
            catch { targetExe = curExe; }
            if (!File.Exists(targetExe)) targetExe = curExe;

            try
            {
                using (var k = Registry.LocalMachine.CreateSubKey(regPath))
                {
                    if (k != null)
                    {
                        k.SetValue("", "AMD BC-160 Software", RegistryValueKind.String);
                        k.SetValue("MUIVerb", "AMD BC-160 Software", RegistryValueKind.String);
                        k.SetValue("Icon", targetExe + ",0", RegistryValueKind.String);
                        k.SetValue("Position", "Top", RegistryValueKind.String);
                        using (var cmd = k.CreateSubKey("command"))
                        {
                            if (cmd != null) cmd.SetValue("", "\"" + targetExe + "\"", RegistryValueKind.String);
                        }
                    }
                }
            }
            catch { }
        }

        public static string FindInstallerScript(LocalStatus st)
        {
            string exeDir = Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName) ?? CustomRoot;
            string savedDir = GetStringPref("InstallTargetDir", "");
            var cands = new List<string>();
            if (st != null && !string.IsNullOrEmpty(st.InstallDir))
                cands.Add(Path.Combine(st.InstallDir, @"Data\Install_BC160_WHQL_v3.0.ps1"));
            if (!string.IsNullOrEmpty(savedDir))
                cands.Add(Path.Combine(savedDir, @"Data\Install_BC160_WHQL_v3.0.ps1"));
            cands.Add(Path.Combine(CustomRoot, "Install_BC160_WHQL_v3.0.ps1"));
            cands.Add(Path.Combine(exeDir, @"Data\Install_BC160_WHQL_v3.0.ps1"));
            cands.Add(Path.Combine(exeDir, "Install_BC160_WHQL_v3.0.ps1"));
            foreach (var c in cands)
                if (!string.IsNullOrEmpty(c) && File.Exists(c)) return c;
            return "";
        }

        public static string FindAudioUnlockerBat(LocalStatus st)
        {
            string exeDir = Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName) ?? CustomRoot;
            string savedDir = GetStringPref("InstallTargetDir", "");
            var cands = new List<string>();
            if (st != null && !string.IsNullOrEmpty(st.InstallDir))
                cands.Add(Path.Combine(st.InstallDir, @"Tools\BC160-Audio-Unlocker\Install_BC160_Audio_UEFI.bat"));
            cands.Add(Path.Combine(CustomRoot, @"Tools\BC160-Audio-Unlocker\Install_BC160_Audio_UEFI.bat"));
            if (!string.IsNullOrEmpty(savedDir))
                cands.Add(Path.Combine(savedDir, @"Tools\BC160-Audio-Unlocker\Install_BC160_Audio_UEFI.bat"));
            cands.Add(Path.Combine(exeDir, @"Tools\BC160-Audio-Unlocker\Install_BC160_Audio_UEFI.bat"));
            foreach (var c in cands)
                if (!string.IsNullOrEmpty(c) && File.Exists(c)) return c;
            return "";
        }

        public static string FindInstallerExe(LocalStatus st)
        {
            string exeDir = Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName) ?? CustomRoot;
            string savedDir = GetStringPref("InstallTargetDir", "");
            var cands = new List<string>();
            if (st != null && !string.IsNullOrEmpty(st.InstallDir))
                cands.Add(Path.Combine(st.InstallDir, "BC160_Installer.exe"));
            if (!string.IsNullOrEmpty(savedDir))
                cands.Add(Path.Combine(savedDir, "BC160_Installer.exe"));
            cands.Add(Path.Combine(exeDir, "BC160_Installer.exe"));
            foreach (var c in cands)
                if (!string.IsNullOrEmpty(c) && File.Exists(c)) return c;
            return "";
        }

        public static bool IsAutostartEnabled()
        {
            try
            {
                var psi = new ProcessStartInfo("schtasks.exe", "/query /tn \"" + AutostartTask + "\"")
                {
                    CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true
                };
                using (var p = Process.Start(psi))
                {
                    p.WaitForExit(4000);
                    return p.ExitCode == 0;
                }
            }
            catch { return false; }
        }

        public static void SetAutostart(bool enable)
        {
            if (!enable)
            {
                RunHidden("schtasks.exe", "/delete /tn \"" + AutostartTask + "\" /f", 6000);
                return;
            }
            string targetExe = Path.Combine(CustomRoot, "BC160_Updater.exe");
            string curExe = Process.GetCurrentProcess().MainModule.FileName;
            try
            {
                Directory.CreateDirectory(CustomRoot);
                if (!string.Equals(curExe, targetExe, StringComparison.OrdinalIgnoreCase))
                    File.Copy(curExe, targetExe, true);
            }
            catch { targetExe = curExe; }
            RunHidden("schtasks.exe", "/create /tn \"" + AutostartTask + "\" /tr \"\\\"" + targetExe + "\\\" --tray\" /sc onlogon /rl highest /f", 8000);
        }

        public static int RunHidden(string exe, string args, int timeoutMs = 15000)
        {
            var psi = new ProcessStartInfo(exe, args)
            {
                CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden
            };
            using (var p = Process.Start(psi))
            {
                if (p == null) return -1;
                if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch { } return -2; }
                return p.ExitCode;
            }
        }

        public static string FindBc160ClassIndex()
        {
            try
            {
                using (var pci = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\PCI", false))
                {
                    if (pci != null)
                    {
                        foreach (var devKey in pci.GetSubKeyNames())
                        {
                            if (devKey.IndexOf("VEN_1002", StringComparison.OrdinalIgnoreCase) < 0 ||
                                devKey.IndexOf("DEV_7360", StringComparison.OrdinalIgnoreCase) < 0)
                                continue;
                            using (var dk = pci.OpenSubKey(devKey, false))
                            {
                                if (dk == null) continue;
                                foreach (var inst in dk.GetSubKeyNames())
                                {
                                    using (var ik = dk.OpenSubKey(inst, false))
                                    {
                                        var drv = ik != null ? (ik.GetValue("Driver") as string) : null;
                                        if (!string.IsNullOrEmpty(drv) &&
                                            drv.IndexOf("4d36e968-e325-11ce-bfc1-08002be10318", StringComparison.OrdinalIgnoreCase) >= 0 &&
                                            drv.LastIndexOf('\\') >= 0)
                                        {
                                            string idx = drv.Substring(drv.LastIndexOf('\\') + 1);
                                            if (idx.Length == 4)
                                            {
                                                using (var chk = Registry.LocalMachine.OpenSubKey(ClassRegSub + "\\" + idx, false))
                                                    if (chk != null) return idx;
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

            try
            {
                using (var root = Registry.LocalMachine.OpenSubKey(ClassRegSub, false))
                {
                    if (root != null)
                    {
                        foreach (var sub in root.GetSubKeyNames())
                        {
                            if (sub.Length != 4) continue;
                            using (var k = root.OpenSubKey(sub, false))
                            {
                                if (k == null) continue;
                                var mid = (k.GetValue("MatchingDeviceId") as string) ?? "";
                                if (mid.IndexOf("7360", StringComparison.OrdinalIgnoreCase) >= 0) return sub;
                            }
                        }
                    }
                }
            }
            catch { }
            return "";
        }

        private static bool CheckBytesAt(string path, int offset, byte[] pat)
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

        public static LocalStatus CollectLocalStatus()
        {
            var st = new LocalStatus();

            // 1. Read installed_version.json if present
            if (File.Exists(VersionFile))
            {
                try
                {
                    var js = new JavaScriptSerializer();
                    var d = js.Deserialize<Dictionary<string, object>>(File.ReadAllText(VersionFile, Encoding.UTF8));
                    if (d != null)
                    {
                        if (d.ContainsKey("version") && d["version"] != null) st.PackageVersion = d["version"].ToString();
                        if (d.ContainsKey("edition") && d["edition"] != null) st.Edition = d["edition"].ToString();
                        if (d.ContainsKey("install_dir") && d["install_dir"] != null)
                        {
                            string candDir = d["install_dir"].ToString();
                            st.InstallDir = IsValidPackDir(candDir) ? candDir : "";
                        }
                    }
                }
                catch { }
            }
            else
            {
                st.Edition = (File.Exists(Path.Combine(CustomRoot, "BC160_FSR4_Tray.exe")) || Directory.Exists(Fsr4AssetsDir))
                    ? "FSR4-Lite" : "Clean";
            }

            // 2. Inspect BC-160 Display Class registry
            st.BcKeyIndex = FindBc160ClassIndex();
            if (!string.IsNullOrEmpty(st.BcKeyIndex))
            {
                st.BcKeyPath = ClassRegSub + "\\" + st.BcKeyIndex;
                try
                {
                    using (var k = Registry.LocalMachine.OpenSubKey(st.BcKeyPath, false))
                    {
                        if (k != null)
                        {
                            st.DriverDesc = (k.GetValue("DriverDesc") as string) ?? "AMD BC-160";
                            st.DriverVer  = (k.GetValue("DriverVersion") as string) ?? "N/A";
                            st.InfPath    = (k.GetValue("InfPath") as string) ?? "";
                            var sppt      = k.GetValue("PP_PhmSoftPowerPlayTable") as byte[];
                            st.SpptBytes  = sppt != null ? sppt.Length : 0;
                            object dv     = k.GetValue("KMD_EnableDceVmSupport");
                            st.DceVm      = dv is int ? (int)dv : -1;
                            object dw     = k.GetValue("DisableWorkstation");
                            st.DisableWs  = dw is int ? (int)dw : -1;
                            var umdArr    = k.GetValue("UserModeDriverName") as string[];
                            if (st.DriverVer.StartsWith("32.0.21045.", StringComparison.OrdinalIgnoreCase))
                            {
                                st.UmdVersion = "26.11.2 (Native)";
                                st.Umd26112Active = true;
                            }
                            else if (umdArr != null && umdArr.Length >= 4 && umdArr[3].IndexOf("26.11.2", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                st.UmdVersion = "26.11.2";
                                st.Umd26112Active = true;
                            }
                            else
                            {
                                st.UmdVersion = "Stock KMD";
                                st.Umd26112Active = false;
                            }
                            object hyb = k.GetValue("KMD_HybridGraphicsSupport");
                            if (hyb is int && (int)hyb == 1) st.HybridModeActive = true;
                        }
                    }
                }
                catch { }
            }

            if (st.DriverVer.StartsWith("32.0.21045.")) st.KernelLabel = "WHQL 26.11.2 Native";
            else if (st.DriverVer.StartsWith("31.0.24033.")) st.KernelLabel = "WHQL 24.5.1";
            else if (st.DriverVer.StartsWith("31.0.12029.")) st.KernelLabel = "WHQL 22.10.3";
            else if (st.DriverVer.StartsWith("30.0.21020.")) st.KernelLabel = "WHQL 22.Q2";
            else if (st.DriverVer.StartsWith("32.0.13031.")) st.KernelLabel = "WHQL 25.3.1";
            else st.KernelLabel = st.DriverVer;

            // Active DriverStore folder
            string svcName = st.DriverVer.StartsWith("32.0.21045.") ? "amduw23g-206089-9b4af6e9"
                : ((st.DriverVer.StartsWith("31.0.24033.") || st.DriverVer.StartsWith("32.0.13031.")) ? "amduw23g" : "amdwddmg");
            try
            {
                using (var sv = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + svcName, false))
                {
                    string img = sv != null ? (sv.GetValue("ImagePath") as string) : null;
                    if (!string.IsNullOrEmpty(img))
                    {
                        if (img.StartsWith(@"\SystemRoot\", StringComparison.OrdinalIgnoreCase))
                            img = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), img.Substring(12));
                        st.DriverStoreDir = Path.GetDirectoryName(img) ?? "";
                    }
                }
            }
            catch { }

            // FSR 4 mode check (on Native 26.11.2, D3D12 loads amdxc64/amdxcffx64 directly from DriverStore)
            bool isNative26 = st.DriverVer.StartsWith("32.0.21045.");
            st.IsNative26 = isNative26;
            string xc  = (isNative26 && !string.IsNullOrEmpty(st.DriverStoreDir) && File.Exists(Path.Combine(st.DriverStoreDir, "amdxc64.dll")))
                ? Path.Combine(st.DriverStoreDir, "amdxc64.dll")
                : Path.Combine(UmdDir, "amdxc64.dll");
            string ffx = (isNative26 && !string.IsNullOrEmpty(st.DriverStoreDir) && File.Exists(Path.Combine(st.DriverStoreDir, "amdxcffx64.dll")))
                ? Path.Combine(st.DriverStoreDir, "amdxcffx64.dll")
                : Path.Combine(UmdDir, "amdxcffx64.dll");
            st.HasFsr4Assets = Directory.Exists(Fsr4AssetsDir) || File.Exists(Path.Combine(CustomRoot, "BC160_FSR4_Tray.exe"));
            if (File.Exists(xc))
            {
                if (CheckBytesAt(xc, 0x26B7E2, PatXcPatched))
                {
                    if (CheckBytesAt(ffx, 0x111F14, PatFfxLite)) { st.Fsr4Mode = "FSR 4.1.2 Lite (4L)"; st.Fsr4ShortMode = "lite"; }
                    else if (CheckBytesAt(ffx, 0x11295D, PatFfxFull)) { st.Fsr4Mode = "FSR 4.1.2 Full (4F)"; st.Fsr4ShortMode = "full"; }
                    else { st.Fsr4Mode = "FSR 4 Активен"; st.Fsr4ShortMode = "lite"; }
                }
                else { st.Fsr4Mode = "Stock AMD (Античит OK)"; st.Fsr4ShortMode = "stock"; }
            }
            else if (isNative26)
            {
                st.Fsr4Mode = "Stock AMD (Античит OK)"; st.Fsr4ShortMode = "stock";
            }

            st.HasOd8Bridge = isNative26 || File.Exists(Path.Combine(CNextDir, "atiadlxx.dll")) || File.Exists(Path.Combine(CNextDir, "atiadlxx_od8.dll"));
            if (!string.IsNullOrEmpty(st.BcKeyPath))
            {
                try
                {
                    using (var bk = Registry.LocalMachine.OpenSubKey(st.BcKeyPath, false))
                    {
                        if (bk != null)
                        {
                            object b1 = bk.GetValue("PP_EnableBACOSupportFeature");
                            if (b1 is int) st.BacoSupport = (int)b1;
                            object g1 = bk.GetValue("PP_GfxOffControl");
                            if (g1 is int) st.GfxOffControl = (int)g1;
                            object bs = bk.GetValue("KMD_BackingStoreMgrEnabled");
                            if (bs is int) st.BackingStore = (int)bs;
                            object td = bk.GetValue("KMD_TdrDelayInSeconds");
                            if (td is int) st.KmdTdrDelay = (int)td;
                        }
                    }
                }
                catch { }
            }
            // Detect legacy NVIDIA Tesla/Fermi (driver < 470.00 -> WDDM 1.2/2.3) on PRESENT adapters only
            try
            {
                using (var cls = Registry.LocalMachine.OpenSubKey(ClassRegSub, false))
                {
                    if (cls != null)
                    {
                        var presentIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        try
                        {
                            using (var searcher = new System.Management.ManagementObjectSearcher("SELECT PNPDeviceID FROM Win32_VideoController"))
                            using (var res = searcher.Get())
                                foreach (System.Management.ManagementObject mo in res)
                                {
                                    string pid = (mo["PNPDeviceID"] as string) ?? "";
                                    var mm = System.Text.RegularExpressions.Regex.Match(pid, @"VEN_10DE&DEV_([0-9A-Fa-f]{4})", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                                    if (mm.Success) presentIds.Add(mm.Groups[1].Value.ToUpperInvariant());
                                }
                        }
                        catch { }

                        foreach (var sub in cls.GetSubKeyNames())
                        {
                            if (sub.Length != 4) continue;
                            using (var k = cls.OpenSubKey(sub, false))
                            {
                                if (k == null) continue;
                                string mid = (k.GetValue("MatchingDeviceId") as string) ?? "";
                                string dv  = (k.GetValue("DriverVersion") as string) ?? "";
                                var mDev = System.Text.RegularExpressions.Regex.Match(mid, @"ven_10de&dev_([0-9a-f]{4})", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                                if (mDev.Success && dv.Length >= 6)
                                {
                                    string dHex = mDev.Groups[1].Value.ToUpperInvariant();
                                    if (presentIds.Count > 0 && !presentIds.Contains(dHex)) continue;
                                    int nvNum = ReadinessChecker.ParseNvidiaShortVer(dv);
                                    if (nvNum > 0 && nvNum < 47000)
                                    {
                                        string nd = (k.GetValue("DriverDesc") as string) ?? "NVIDIA GPU";
                                        st.LegacyNvidia = nd + " (" + (nvNum / 100.0).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ")";
                                        break;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch { }
            if (!st.HybridModeActive)
            {
                foreach (var svc in new[] { @"SYSTEM\CurrentControlSet\Services\amduw23g-206089-9b4af6e9", @"SYSTEM\CurrentControlSet\Services\amduw23g", @"SYSTEM\CurrentControlSet\Services\amdwddmg" })
                {
                    try
                    {
                        using (var sk = Registry.LocalMachine.OpenSubKey(svc, false))
                        {
                            if (sk != null) { object hv = sk.GetValue("KMD_HybridGraphicsSupport"); if (hv is int && (int)hv == 1) st.HybridModeActive = true; }
                        }
                    }
                    catch { }
                }
            }
            try
            {
                using (var dwm = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\Dwm", false))
                {
                    if (dwm != null) { object ov = dwm.GetValue("OverlayTestMode"); if (ov is int && (int)ov == 5) st.MpoDisabled = true; }
                }
            }
            catch { }
            st.BootWakeActive = File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "BC160_AM5_BootWake.ps1"));

            // Check PCI 1002:AB38 Mini-DP Audio
            try
            {
                using (var pci = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\PCI", false))
                {
                    if (pci != null)
                    {
                        foreach (var k in pci.GetSubKeyNames())
                        {
                            if (k.IndexOf("VEN_1002", StringComparison.OrdinalIgnoreCase) >= 0 &&
                                k.IndexOf("DEV_AB38", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                st.DpAudioUnlocked = true;
                                st.DpAudioStatus = "Разблокирован (1002:AB38)";
                                break;
                            }
                        }
                    }
                }
            }
            catch { }

            return st;
        }

        public static int CompareVersions(string a, string b)
        {
            if (string.IsNullOrWhiteSpace(a)) a = "0.0.0";
            if (string.IsNullOrWhiteSpace(b)) b = "0.0.0";
            a = a.Trim().TrimStart('v', 'V');
            b = b.Trim().TrimStart('v', 'V');
            var pa = a.Split('.');
            var pb = b.Split('.');
            int n = Math.Max(pa.Length, pb.Length);
            for (int i = 0; i < n; i++)
            {
                int va = 0, vb = 0;
                if (i < pa.Length) int.TryParse(pa[i].Split('-')[0], out va);
                if (i < pb.Length) int.TryParse(pb[i].Split('-')[0], out vb);
                if (va != vb) return va.CompareTo(vb);
            }
            return 0;
        }

        public static bool IsValidPackDir(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir)) return false;
            try
            {
                string full = Path.GetFullPath(dir).TrimEnd('\\');
                string root = (Path.GetPathRoot(full) ?? "").TrimEnd('\\');
                if (string.Equals(full, root, StringComparison.OrdinalIgnoreCase)) return false;
                return Directory.Exists(full)
                    && File.Exists(Path.Combine(full, "BC160_Installer.exe"))
                    && File.Exists(Path.Combine(full, @"Data\Install_BC160_WHQL_v3.0.ps1"));
            }
            catch { return false; }
        }

        public static RemoteManifest ParseManifestJson(string json, LocalStatus local)
        {
            var m = new RemoteManifest();
            try
            {
                var js = new JavaScriptSerializer();
                var root = js.Deserialize<Dictionary<string, object>>(json);
                if (root == null) { m.ErrorMessage = "Пустой ответ манифеста."; return m; }

                m.LatestVersion = Str(root, "latest_version");
                string updType  = Str(root, "update_type", "hotfix").Trim().ToLowerInvariant();
                m.UpdateType    = updType;
                string baseVer  = Str(root, "base_version");
                m.UmdVersion    = Str(root, "umd_version");
                m.KmdVersions   = Str(root, "kmd_versions");
                m.ReleaseUrl    = Str(root, "release_url", m.ReleaseUrl);
                m.ChangelogRu   = Str(root, "changelog_ru");
                m.ChangelogEn   = Str(root, "changelog_en");
                string singleLogUrl = Str(root, "log_upload_url");
                if (!string.IsNullOrWhiteSpace(singleLogUrl)) m.LogUploadUrls.Add(singleLogUrl.Trim());
                if (root.ContainsKey("log_upload_urls") && root["log_upload_urls"] is object[])
                {
                    foreach (var o in (object[])root["log_upload_urls"])
                    {
                        string u = o != null ? o.ToString().Trim() : "";
                        if (!string.IsNullOrEmpty(u) && !m.LogUploadUrls.Contains(u)) m.LogUploadUrls.Add(u);
                    }
                }

                bool isFsr4 = local.Edition.IndexOf("FSR4", StringComparison.OrdinalIgnoreCase) >= 0;
                var delta = root.ContainsKey("delta") ? root["delta"] as Dictionary<string, object> : null;
                var full  = root.ContainsKey("full")  ? root["full"]  as Dictionary<string, object> : null;

                bool isMajor        = (updType == "major" || updType == "breaking");
                bool forceFull      = isMajor || (updType == "full");
                m.ForceCleanInstall = Bool(root, "force_clean_install", isMajor);
                m.WipeOldPackage    = Bool(root, "wipe_old_package", isMajor);
                m.PreserveSppt      = Bool(root, "preserve_sppt", !isMajor);
                bool hasPackDir     = IsValidPackDir(local.InstallDir);

                if (!forceFull && !m.ForceCleanInstall && delta != null)
                {
                    string minFrom = Str(delta, "min_from_version");
                    if (string.IsNullOrEmpty(minFrom)) minFrom = baseVer;
                    string dUrl    = Str(delta, isFsr4 ? "fsr4_url" : "clean_url");
                    if (!string.IsNullOrEmpty(dUrl) && hasPackDir && (string.IsNullOrEmpty(minFrom) || CompareVersions(local.PackageVersion, minFrom) >= 0))
                    {
                        m.IsDelta         = true;
                        m.RequiresOffline = Bool(delta, "requires_offline", false);
                        m.DownloadUrl     = dUrl;
                        m.ExpectedSha256  = Str(delta, isFsr4 ? "fsr4_sha256" : "clean_sha256");
                        m.ExpectedSize    = Long(delta, isFsr4 ? "fsr4_size" : "clean_size");
                    }
                }

                if (string.IsNullOrEmpty(m.DownloadUrl) && full != null)
                {
                    m.IsDelta         = false;
                    m.RequiresOffline = Bool(full, "requires_offline", true);
                    m.DownloadUrl     = Str(full, isFsr4 ? "fsr4_url" : "clean_url");
                    m.ExpectedSha256  = Str(full, isFsr4 ? "fsr4_sha256" : "clean_sha256");
                    m.ExpectedSize    = Long(full, isFsr4 ? "fsr4_size" : "clean_size");
                }
            }
            catch (Exception ex) { m.ErrorMessage = ex.Message; }
            return m;
        }

        public static RemoteManifest FetchManifest(LocalStatus local)
        {
            var m = new RemoteManifest();
            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                using (var wc = new WebClient())
                {
                    wc.Encoding = Encoding.UTF8;
                    wc.Headers.Add("User-Agent", "BC160-Updater/3.1");
                    wc.Headers.Add("Cache-Control", "no-cache");
                    string json = null;
                    try
                    {
                        wc.Headers["Accept"] = "application/vnd.github.raw";
                        json = wc.DownloadString(ManifestApiUrl);
                    }
                    catch
                    {
                        wc.Headers.Remove("Accept");
                        json = wc.DownloadString(ManifestUrl + "?t=" + DateTime.UtcNow.Ticks);
                    }
                    return ParseManifestJson(json, local);
                }
            }
            catch (Exception ex)
            {
                m.ErrorMessage = ex.Message;
            }
            return m;
        }

        private static string Str(Dictionary<string, object> d, string k, string def = "")
        {
            object v; return (d != null && d.TryGetValue(k, out v) && v != null) ? v.ToString() : def;
        }
        private static bool Bool(Dictionary<string, object> d, string k, bool def = false)
        {
            object v; if (d != null && d.TryGetValue(k, out v) && v is bool) return (bool)v; return def;
        }
        private static long Long(Dictionary<string, object> d, string k)
        {
            object v; if (d != null && d.TryGetValue(k, out v) && v != null) { long r; if (long.TryParse(v.ToString(), out r)) return r; } return 0;
        }

        // =====================================================================
        // Backup & 1-Click Rollback Engine
        // =====================================================================
        private static void CopyDirSafe(string src, string dst)
        {
            if (!Directory.Exists(src)) return;
            Directory.CreateDirectory(dst);
            foreach (var f in Directory.GetFiles(src))
            {
                try { File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true); } catch { }
            }
            foreach (var d in Directory.GetDirectories(src))
            {
                CopyDirSafe(d, Path.Combine(dst, Path.GetFileName(d)));
            }
        }

        private static long DirSize(string path)
        {
            if (!Directory.Exists(path)) return 0;
            long sum = 0;
            try
            {
                foreach (var f in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
                    try { sum += new FileInfo(f).Length; } catch { }
            }
            catch { }
            return sum;
        }

        private static void SafeReplaceFile(string src, string dst)
        {
            if (!File.Exists(src)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            try
            {
                File.Copy(src, dst, true);
                return;
            }
            catch
            {
                try
                {
                    string old = dst + ".old_bak";
                    try { if (File.Exists(old)) File.Delete(old); } catch { }
                    if (File.Exists(dst)) File.Move(dst, old);
                    File.Copy(src, dst, true);
                    return;
                }
                catch
                {
                    RunHidden("takeown.exe", "/f \"" + dst + "\" /a", 5000);
                    RunHidden("icacls.exe", "\"" + dst + "\" /grant *S-1-5-32-544:F", 5000);
                    string old2 = dst + ".old_bak2";
                    try { if (File.Exists(old2)) File.Delete(old2); } catch { }
                    try { if (File.Exists(dst)) File.Move(dst, old2); } catch { }
                    File.Copy(src, dst, true);
                }
            }
        }

        private static string FindDriverStoreInfPath(string driverStoreDir)
        {
            if (string.IsNullOrEmpty(driverStoreDir)) return "";
            try
            {
                string parent = Directory.GetParent(driverStoreDir) != null ? Directory.GetParent(driverStoreDir).FullName : driverStoreDir;
                if (Directory.Exists(parent))
                {
                    var infs = Directory.GetFiles(parent, "*.inf");
                    if (infs.Length > 0) return infs[0];
                }
            }
            catch { }
            return "";
        }

        public static BackupMeta CreateBackup(string label, Action<string> log)
        {
            var st = CollectLocalStatus();
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string safeVer = (st.PackageVersion ?? "3.0").Replace(" ", "_");
            string id = stamp + "_v" + safeVer;
            string root = GetBackupsRoot();
            string dir = Path.Combine(root, id);
            Directory.CreateDirectory(dir);

            log("[1/5] Экспорт ветки реестра BC-160 и служб...");
            string regDir = Path.Combine(dir, "Registry");
            Directory.CreateDirectory(regDir);

            if (!string.IsNullOrEmpty(st.BcKeyIndex))
            {
                RunHidden("reg.exe", "export \"HKLM\\" + ClassRegSub + "\\" + st.BcKeyIndex + "\" \"" + Path.Combine(regDir, "bc160_class.reg") + "\" /y", 10000);
            }
            RunHidden("reg.exe", "export \"HKLM\\SYSTEM\\CurrentControlSet\\Services\\amduw23g-206089-9b4af6e9\" \"" + Path.Combine(regDir, "svc_amduw23g_26112.reg") + "\" /y", 10000);
            RunHidden("reg.exe", "export \"HKLM\\SYSTEM\\CurrentControlSet\\Services\\amduw23g\" \"" + Path.Combine(regDir, "svc_amduw23g.reg") + "\" /y", 10000);
            RunHidden("reg.exe", "export \"HKLM\\SYSTEM\\CurrentControlSet\\Services\\amdwddmg\" \"" + Path.Combine(regDir, "svc_amdwddmg.reg") + "\" /y", 10000);
            RunHidden("reg.exe", "export \"HKLM\\SOFTWARE\\AMD\\CN\" \"" + Path.Combine(regDir, "amd_cn.reg") + "\" /y", 10000);
            RunHidden("reg.exe", "export \"HKLM\\SOFTWARE\\AMD\\DVR\" \"" + Path.Combine(regDir, "amd_dvr.reg") + "\" /y", 10000);

            log("[2/5] Сохранение стека UMD (" + UmdDir + ")...");
            CopyDirSafe(UmdDir, Path.Combine(dir, "UMD_26.11.2"));

            log("[3/5] Сохранение ассетов FSR 4, amdgcf.dat и CNext OD8 Bridge...");
            CopyDirSafe(Fsr4AssetsDir, Path.Combine(dir, "FSR4_Assets"));
            if (!string.IsNullOrEmpty(st.DriverStoreDir))
            {
                string gcfSrc = Path.Combine(st.DriverStoreDir, "amdgcf.dat");
                if (File.Exists(gcfSrc))
                {
                    string dsBak = Path.Combine(dir, "DriverStore");
                    Directory.CreateDirectory(dsBak);
                    try { File.Copy(gcfSrc, Path.Combine(dsBak, "amdgcf.dat"), true); } catch { }
                }
            }
            string cnBak = Path.Combine(dir, "CNext");
            Directory.CreateDirectory(cnBak);
            foreach (var f in new[] { "atiadlxx.dll", "atiadlxx_real.dll", "atiadlxx_od8.dll", "amdadlx64.dll" })
            {
                string fp = Path.Combine(CNextDir, f);
                if (File.Exists(fp)) try { File.Copy(fp, Path.Combine(cnBak, f), true); } catch { }
            }

            log("[4/5] Сохранение системных ADL DLL (System32 / SysWOW64)...");
            string s32Bak = Path.Combine(dir, "System32");
            string sw64Bak = Path.Combine(dir, "SysWOW64");
            Directory.CreateDirectory(s32Bak);
            Directory.CreateDirectory(sw64Bak);
            string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            foreach (var f in new[] { "atiadlxx.dll", "amdadlx64.dll" })
            {
                string fp = Path.Combine(winDir, "System32", f);
                if (File.Exists(fp)) try { File.Copy(fp, Path.Combine(s32Bak, f), true); } catch { }
            }
            foreach (var f in new[] { "atiadlxx.dll", "atiadlxy.dll", "amdadlx32.dll" })
            {
                string fp = Path.Combine(winDir, "SysWOW64", f);
                if (File.Exists(fp)) try { File.Copy(fp, Path.Combine(sw64Bak, f), true); } catch { }
            }

            log("[5/5] Запись метаданных точки восстановления...");
            var meta = new BackupMeta
            {
                Id             = id,
                FolderPath     = dir,
                CreatedAt      = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                Label          = string.IsNullOrWhiteSpace(label) ? ("Ручной бэкап v" + st.PackageVersion) : label,
                PackageVersion = st.PackageVersion,
                Edition        = st.Edition,
                BcKeyIndex     = st.BcKeyIndex,
                DriverVer      = st.DriverVer,
                InfName        = st.InfPath,
                DriverStoreInf = FindDriverStoreInfPath(st.DriverStoreDir),
                UmdVersion     = st.UmdVersion,
                Fsr4Mode       = st.Fsr4Mode,
                SpptBytes      = st.SpptBytes,
                TotalBytes     = DirSize(dir)
            };

            var js = new JavaScriptSerializer();
            File.WriteAllText(Path.Combine(dir, "backup_meta.json"), js.Serialize(meta), Encoding.UTF8);
            log(string.Format("[OK] Бэкап создан: {0} ({1:N1} МБ)", meta.Id, meta.TotalBytes / (1024.0 * 1024.0)));
            PruneOldBackups(log);
            return meta;
        }

        public static void PruneOldBackups(Action<string> log)
        {
            int maxKeep = GetMaxBackups();
            if (maxKeep <= 0) return;
            var all = ListBackups(); // sorted newest first
            if (all.Count <= maxKeep) return;
            for (int i = maxKeep; i < all.Count; i++)
            {
                try
                {
                    if (Directory.Exists(all[i].FolderPath))
                    {
                        Directory.Delete(all[i].FolderPath, true);
                        if (log != null) log(string.Format("[Лимит {0}] Удалён старый бэкап: {1}", maxKeep, all[i].Id));
                    }
                }
                catch { }
            }
        }

        public static List<BackupMeta> ListBackups()
        {
            var list = new List<BackupMeta>();
            string root = GetBackupsRoot();
            if (!Directory.Exists(root)) return list;
            var js = new JavaScriptSerializer();
            foreach (var d in Directory.GetDirectories(root))
            {
                string mf = Path.Combine(d, "backup_meta.json");
                if (!File.Exists(mf)) continue;
                try
                {
                    var meta = js.Deserialize<BackupMeta>(File.ReadAllText(mf, Encoding.UTF8));
                    if (meta != null)
                    {
                        meta.FolderPath = d;
                        if (meta.TotalBytes <= 0) meta.TotalBytes = DirSize(d);
                        list.Add(meta);
                    }
                }
                catch { }
            }
            list.Sort((a, b) => string.Compare(b.Id, a.Id, StringComparison.OrdinalIgnoreCase));
            return list;
        }

        public static void RestoreBackup(BackupMeta meta, Action<string> log)
        {
            if (meta == null || !Directory.Exists(meta.FolderPath))
                throw new Exception("Папка бэкапа не найдена.");

            log("[1/5] Остановка процессов Adrenalin и трея...");
            foreach (var pname in new[] { "RadeonSoftware", "AMDRSServ", "AMDRSSrcExt", "cncmd", "AMDOW", "amddow", "BC160_FSR4_Tray" })
            {
                foreach (var p in Process.GetProcessesByName(pname))
                    try { p.Kill(); } catch { }
            }
            Thread.Sleep(500);

            log("[2/5] Восстановление файлов UMD 26.11.2 и ассетов FSR 4...");
            string umdBak = Path.Combine(meta.FolderPath, "UMD_26.11.2");
            if (Directory.Exists(umdBak))
            {
                Directory.CreateDirectory(UmdDir);
                foreach (var f in Directory.GetFiles(umdBak))
                    SafeReplaceFile(f, Path.Combine(UmdDir, Path.GetFileName(f)));
            }
            string fsrBak = Path.Combine(meta.FolderPath, "FSR4_Assets");
            if (Directory.Exists(fsrBak))
            {
                Directory.CreateDirectory(Fsr4AssetsDir);
                foreach (var f in Directory.GetFiles(fsrBak))
                    SafeReplaceFile(f, Path.Combine(Fsr4AssetsDir, Path.GetFileName(f)));
            }

            log("[3/5] Восстановление CNext OD8 Bridge и System32 / SysWOW64 ADL...");
            string cnBak = Path.Combine(meta.FolderPath, "CNext");
            if (Directory.Exists(cnBak) && Directory.Exists(CNextDir))
            {
                foreach (var f in Directory.GetFiles(cnBak))
                    SafeReplaceFile(f, Path.Combine(CNextDir, Path.GetFileName(f)));
            }
            string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string s32Bak = Path.Combine(meta.FolderPath, "System32");
            if (Directory.Exists(s32Bak))
            {
                foreach (var f in Directory.GetFiles(s32Bak))
                    try { SafeReplaceFile(f, Path.Combine(winDir, "System32", Path.GetFileName(f))); } catch { }
            }
            string sw64Bak = Path.Combine(meta.FolderPath, "SysWOW64");
            if (Directory.Exists(sw64Bak))
            {
                foreach (var f in Directory.GetFiles(sw64Bak))
                    try { SafeReplaceFile(f, Path.Combine(winDir, "SysWOW64", Path.GetFileName(f))); } catch { }
            }

            log("[4/5] Восстановление реестра BC-160 (SPPT, UMD, DCEVM, ReLive)...");
            string regDir = Path.Combine(meta.FolderPath, "Registry");
            foreach (var rf in new[] { "bc160_class.reg", "svc_amduw23g_26112.reg", "svc_amduw23g.reg", "svc_amdwddmg.reg", "amd_cn.reg", "amd_dvr.reg" })
            {
                string rp = Path.Combine(regDir, rf);
                if (File.Exists(rp))
                {
                    int rc = RunHidden("reg.exe", "import \"" + rp + "\"", 10000);
                    log(string.Format("  reg import {0} -> exit {1}", rf, rc));
                }
            }

            log("[5/5] Проверка версии WHQL-ядра, amdgcf.dat и метаданных...");
            var cur = CollectLocalStatus();
            string gcfBak = Path.Combine(meta.FolderPath, "DriverStore", "amdgcf.dat");
            if (File.Exists(gcfBak) && cur.IsNative26 && !string.IsNullOrEmpty(cur.DriverStoreDir))
            {
                try { SafeReplaceFile(gcfBak, Path.Combine(cur.DriverStoreDir, "amdgcf.dat")); log("  amdgcf.dat восстановлен."); } catch { }
            }
            if (!string.IsNullOrEmpty(meta.DriverVer) && cur.DriverVer != meta.DriverVer && !string.IsNullOrEmpty(meta.DriverStoreInf) && File.Exists(meta.DriverStoreInf))
            {
                log("  Обнаружена смена ядра (" + cur.DriverVer + " -> " + meta.DriverVer + "), перепривязка через pnputil...");
                RunHidden("pnputil.exe", "/add-driver \"" + meta.DriverStoreInf + "\" /install", 30000);
            }

            try
            {
                var js = new JavaScriptSerializer();
                var vInfo = new Dictionary<string, object>
                {
                    { "version", meta.PackageVersion },
                    { "edition", meta.Edition },
                    { "kernel", meta.DriverVer },
                    { "umd", meta.UmdVersion },
                    { "restored_from", meta.Id }
                };
                File.WriteAllText(VersionFile, js.Serialize(vInfo), Encoding.UTF8);
            }
            catch { }

            log("[OK] Откат к точке '" + meta.Label + "' завершён. Перезагрузите ПК!");
        }

        public static string ComputeSha256(string filePath)
        {
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(filePath))
            {
                byte[] hash = sha.ComputeHash(fs);
                return BitConverter.ToString(hash).Replace("-", "").ToUpperInvariant();
            }
        }

        public static string Find7zExe()
        {
            string[] cands = {
                Path.Combine(CNextDir, "7z.exe"),
                @"C:\Program Files\7-Zip\7z.exe",
                @"C:\Program Files (x86)\7-Zip\7z.exe",
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "7z.exe"),
                Path.Combine(CustomRoot, "7z.exe")
            };
            foreach (var c in cands) if (File.Exists(c)) return c;
            return null;
        }

        // =====================================================================
        // Built-in Sanitized Diagnostic Log Builder & Telegram Relay Uploader
        // =====================================================================
        public static string Sanitize(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string user = Environment.UserName;
            if (!string.IsNullOrWhiteSpace(user))
            {
                text = System.Text.RegularExpressions.Regex.Replace(
                    text,
                    @"(?i)(C:\\Users\\)" + System.Text.RegularExpressions.Regex.Escape(user),
                    "${1}<USER>");
            }
            return text;
        }

        public static string BuildDiagnosticReport(string category, string contact, string description, bool includeInstallLog, bool includeEvents)
        {
            var sb = new StringBuilder();
            var st = CollectLocalStatus();

            sb.AppendLine("================================================================================");
            sb.AppendLine("  AMD BC-160 DIAGNOSTIC REPORT (via BC160_Updater)");
            sb.AppendLine("  Timestamp  : " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("  Category   : " + (string.IsNullOrWhiteSpace(category) ? "Другое" : category));
            sb.AppendLine("  Contact    : " + (string.IsNullOrWhiteSpace(contact) ? "(не указан)" : contact.Trim()));
            sb.AppendLine("  Package    : v" + st.PackageVersion + " (" + st.Edition + ") | KMD: " + st.DriverVer + " | UMD: " + st.UmdVersion);
            sb.AppendLine("================================================================================");
            sb.AppendLine();
            sb.AppendLine("[ОПИСАНИЕ ПРОБЛЕМЫ ПОЛЬЗОВАТЕЛЕМ]");
            sb.AppendLine(string.IsNullOrWhiteSpace(description) ? "(не указано)" : description.Trim());
            sb.AppendLine();

            try
            {
                var ready = ReadinessChecker.RunLiveCheck();
                sb.AppendLine(ready.BuildTextReport(true));
                sb.AppendLine();
            }
            catch (Exception rex)
            {
                sb.AppendLine("[WARN] Readiness check error: " + rex.Message);
                sb.AppendLine();
            }

            // Run full Collect_BC160_Diagnostics.ps1 if available
            string[] diagCandidates = {
                Path.Combine(CustomRoot, "Collect_BC160_Diagnostics.ps1"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"Data\Collect_BC160_Diagnostics.ps1"),
                string.IsNullOrEmpty(st.InstallDir) ? "" : Path.Combine(st.InstallDir, @"Data\Collect_BC160_Diagnostics.ps1")
            };
            string diagScript = null;
            foreach (var c in diagCandidates)
                if (!string.IsNullOrEmpty(c) && File.Exists(c)) { diagScript = c; break; }

            if (diagScript != null)
            {
                string tmpOut = Path.Combine(Path.GetTempPath(), "bc160_diag_" + Guid.NewGuid().ToString("N") + ".txt");
                try
                {
                    int drc = RunHidden("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"" + diagScript + "\" -Silent -OutPath \"" + tmpOut + "\"", 120000);
                    if (File.Exists(tmpOut))
                    {
                        sb.AppendLine(File.ReadAllText(tmpOut, Encoding.UTF8));
                        try { File.Delete(tmpOut); } catch { }
                    }
                    else
                    {
                        sb.AppendLine("[WARN] Collect_BC160_Diagnostics.ps1 не создал файл отчёта (exit=" + drc + "). Включена краткая сводка:");
                        diagScript = null;
                    }
                }
                catch (Exception dex)
                {
                    sb.AppendLine("[WARN] Ошибка запуска Collect_BC160_Diagnostics.ps1: " + dex.Message);
                    diagScript = null;
                }
            }
            if (diagScript == null)
            {
                // Standalone fallback collector (pure C# + PowerShell one-shot)
                sb.AppendLine("[1. SYSTEM & BC-160 SUMMARY]");
                sb.AppendLine("  OS Version       : " + Environment.OSVersion);
                sb.AppendLine("  GPU              : " + st.DriverDesc + " [Key " + st.BcKeyIndex + "]");
                sb.AppendLine("  WHQL KMD         : " + st.DriverVer + " (" + st.KernelLabel + ") | INF: " + st.InfPath);
                sb.AppendLine("  DriverStore      : " + st.DriverStoreDir);
                sb.AppendLine("  UMD / FSR 4      : " + st.UmdVersion + " / " + st.Fsr4Mode);
                sb.AppendLine("  SPPT             : " + (st.SpptBytes >= 1000 ? (st.SpptBytes + " bytes") : "None"));
                sb.AppendLine("  DCE VM / DisWS   : KMD_EnableDceVmSupport=" + st.DceVm + " | DisableWorkstation=" + st.DisableWs);
                sb.AppendLine("  OD8 Bridge       : " + st.HasOd8Bridge);
                sb.AppendLine("  Mini-DP Audio    : " + st.DpAudioStatus);
                sb.AppendLine();

                // Dump all Display Class 000X keys
                sb.AppendLine("[2. DISPLAY CLASS REGISTRY KEYS]");
                try
                {
                    using (var root = Registry.LocalMachine.OpenSubKey(ClassRegSub, false))
                    {
                        if (root != null)
                        {
                            foreach (var sub in root.GetSubKeyNames())
                            {
                                if (sub.Length != 4) continue;
                                using (var k = root.OpenSubKey(sub, false))
                                {
                                    if (k == null) continue;
                                    string desc = k.GetValue("DriverDesc") as string;
                                    if (string.IsNullOrEmpty(desc)) continue;
                                    var sppt = k.GetValue("PP_PhmSoftPowerPlayTable") as byte[];
                                    var u64  = k.GetValue("UserModeDriverName") as string[];
                                    sb.AppendLine(string.Format("  [{0}] {1} | Ver={2} | Inf={3} | Match={4}",
                                        sub, desc, k.GetValue("DriverVersion"), k.GetValue("InfPath"), k.GetValue("MatchingDeviceId")));
                                    sb.AppendLine(string.Format("       SPPT={0}B | DCEVM={1} | DisWS={2} | ULPS={3} | Hybrid={4} | MultiAdp={5}",
                                        sppt != null ? sppt.Length : 0, k.GetValue("KMD_EnableDceVmSupport"), k.GetValue("DisableWorkstation"),
                                        k.GetValue("EnableUlps"), k.GetValue("KMD_HybridGraphicsSupport"), k.GetValue("KMD_EnableMultiadapter")));
                                    if (u64 != null && u64.Length >= 4)
                                        sb.AppendLine("       DX12 UMD=" + u64[3]);
                                }
                            }
                        }
                    }
                }
                catch { }

                if (includeEvents)
                {
                    sb.AppendLine();
                    sb.AppendLine("[3. RECENT DISPLAY / TDR / APP CRASH EVENTS (7 DAYS)]");
                    try
                    {
                        var psi = new ProcessStartInfo("powershell.exe",
                            "-NoProfile -Command \"$s=(Get-Date).AddDays(-7); Get-WinEvent -FilterHashtable @{LogName='System';Level=1,2,3;StartTime=$s} -MaxEvents 200 -EA 0 | ?{$_.Id -in 4101,4109,41,1001 -or $_.ProviderName -match 'Display|amduw23g|amdwddmg|DxgKrnl'} | Select -First 20 | %{'{0:yyyy-MM-dd HH:mm:ss} | ID={1} | {2} | {3}' -f $_.TimeCreated,$_.Id,$_.ProviderName,(($_.Message -replace '\\s+',' ').Substring(0,[Math]::Min(180,($_.Message -replace '\\s+',' ').Length)))}\"")
                        {
                            CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8
                        };
                        using (var p = Process.Start(psi))
                        {
                            string evOut = p.StandardOutput.ReadToEnd();
                            p.WaitForExit(10000);
                            sb.AppendLine(string.IsNullOrWhiteSpace(evOut) ? "  (None found)" : evOut.TrimEnd());
                        }
                    }
                    catch { }
                }
            }

            // Append latest Desktop install log if requested
            if (includeInstallLog)
            {
                try
                {
                    string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                    if (Directory.Exists(desktop))
                    {
                        var logs = Directory.GetFiles(desktop, "BC160_*Install*.log");
                        if (logs.Length > 0)
                        {
                            Array.Sort(logs, (a, b) => File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a)));
                            string latestLog = logs[0];
                            sb.AppendLine();
                            sb.AppendLine("================================================================================");
                            sb.AppendLine("  LATEST INSTALL LOG: " + Path.GetFileName(latestLog));
                            sb.AppendLine("================================================================================");
                            string txt = File.ReadAllText(latestLog, Encoding.UTF8);
                            if (txt.Length > 25000) txt = txt.Substring(txt.Length - 25000);
                            sb.AppendLine(txt);
                        }
                    }
                }
                catch { }
            }

            return Sanitize(sb.ToString());
        }

        public static string UploadLogToRelay(List<string> relayUrls, string category, string contact, string description, string filePath)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var st = CollectLocalStatus();
            string content = File.ReadAllText(filePath, Encoding.UTF8);
            if (content.Length > 1400000) content = content.Substring(0, 1400000) + "\r\n...[truncated]";

            var js = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 };
            var bodyObj = new Dictionary<string, object>
            {
                { "category",    category ?? "Другое" },
                { "contact",     contact ?? "" },
                { "description", description ?? "" },
                { "version",     st.PackageVersion + " (" + st.Edition + ")" },
                { "kernel",      st.DriverVer },
                { "filename",    Path.GetFileName(filePath) },
                { "content",     content }
            };
            byte[] payload = Encoding.UTF8.GetBytes(js.Serialize(bodyObj));

            Exception lastErr = null;
            foreach (var url in relayUrls)
            {
                if (string.IsNullOrWhiteSpace(url)) continue;
                try
                {
                    var req = (HttpWebRequest)WebRequest.Create(url.Trim());
                    req.Method = "POST";
                    req.UserAgent = "BC160-Updater/3.0";
                    req.ContentType = "application/json; charset=utf-8";
                    req.Timeout = 25000;
                    req.ContentLength = payload.Length;
                    using (var rs = req.GetRequestStream())
                        rs.Write(payload, 0, payload.Length);
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                        return sr.ReadToEnd();
                }
                catch (Exception ex) { lastErr = ex; }
            }
            throw (lastErr ?? new Exception("Нет доступных серверов приёма логов."));
        }

        public static void ApplyGameCompatFixesSilent()
        {
            try
            {
                if (Process.GetProcessesByName("re9").Length > 0) return;

                string re9Dir = FindRe9DirSilent();
                if (string.IsNullOrEmpty(re9Dir)) return;

                string slDll = Path.Combine(re9Dir, "sl.interposer.dll");
                string slBak = Path.Combine(re9Dir, "sl.interposer.dll.bc160_bak");
                if (File.Exists(slBak) && !File.Exists(slDll))
                {
                    try { File.Move(slBak, slDll); } catch { }
                }

                string cfg = Path.Combine(re9Dir, "config.ini");
                if (!File.Exists(cfg)) return;

                string cfgBak = Path.Combine(re9Dir, "config.ini.bc160_bak");
                bool isFirstRun = !File.Exists(cfgBak);
                if (isFirstRun)
                {
                    try { File.Copy(cfg, cfgBak, true); } catch { }
                }

                var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    { "AliasBarrierWorkaround",    "Enable" },
                    { "ForceAliasBarrier",         "Enable" },
                    { "UseComputeQueuePairing",    "Disable" },
                    { "UsingIndepentRenderWorker", "Disable" },
                    { "TightFitShaderCache",       "Disable" },
                    { "EcoShaderCache",            "False" }
                };
                if (isFirstRun)
                {
                    map["UpscalingAlgorithm"]   = "None";
                    map["FrameGeneration"]      = "Off";
                    map["RayTracingSetting"]    = "Off";
                    map["StrandsEnable"]        = "False";
                    map["TextureQuality"]       = "Normal";
                    map["VolumetricFogQuality"] = "Normal";
                    map["HDRMode"]              = "Off";
                }

                string[] lines = File.ReadAllLines(cfg, Encoding.UTF8);
                int changed = 0;
                for (int i = 0; i < lines.Length; i++)
                {
                    string ln = lines[i];
                    if (string.IsNullOrWhiteSpace(ln)) continue;
                    string trimmed = ln.TrimStart();
                    if (trimmed.StartsWith("[") || trimmed.StartsWith(";") || trimmed.StartsWith("#")) continue;
                    int eq = ln.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = ln.Substring(0, eq).Trim();
                    string v = ln.Substring(eq + 1).Trim();
                    string want;
                    if (map.TryGetValue(k, out want) && !string.Equals(v, want, StringComparison.OrdinalIgnoreCase))
                    {
                        lines[i] = k + "=" + want;
                        changed++;
                    }
                }

                if (changed > 0)
                {
                    File.WriteAllLines(cfg, lines, new UTF8Encoding(false));
                    string d3dCache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "D3DSCache");
                    if (Directory.Exists(d3dCache))
                    {
                        try
                        {
                            foreach (var f in Directory.GetFiles(d3dCache)) { try { File.Delete(f); } catch { } }
                            foreach (var d in Directory.GetDirectories(d3dCache)) { try { Directory.Delete(d, true); } catch { } }
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        private static string FindRe9DirSilent()
        {
            try
            {
                using (var ugp = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences"))
                {
                    if (ugp != null)
                    {
                        foreach (var name in ugp.GetValueNames())
                        {
                            if (name != null && name.EndsWith("re9.exe", StringComparison.OrdinalIgnoreCase) && File.Exists(name))
                                return Path.GetDirectoryName(name);
                        }
                    }
                }
            }
            catch { }

            var roots = new List<string>();
            string[] vdfs = {
                @"C:\Program Files (x86)\Steam\steamapps\libraryfolders.vdf",
                @"C:\Program Files\Steam\steamapps\libraryfolders.vdf"
            };
            foreach (var vdf in vdfs)
            {
                if (!File.Exists(vdf)) continue;
                try
                {
                    string txt = File.ReadAllText(vdf);
                    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(txt, "\"path\"\\s+\"([^\"]+)\""))
                    {
                        string lib = m.Groups[1].Value.Replace("\\\\", "\\");
                        string cmn = Path.Combine(lib, @"steamapps\common");
                        if (Directory.Exists(cmn) && !roots.Contains(cmn)) roots.Add(cmn);
                    }
                }
                catch { }
            }

            try
            {
                foreach (var dr in DriveInfo.GetDrives())
                {
                    if (!dr.IsReady || dr.DriveType != DriveType.Fixed) continue;
                    foreach (var sub in new[] { "Games", "torrent", @"SteamLibrary\steamapps\common" })
                    {
                        string cand = Path.Combine(dr.RootDirectory.FullName, sub);
                        if (Directory.Exists(cand) && !roots.Contains(cand)) roots.Add(cand);
                    }
                }
            }
            catch { }

            string[] names = { "Resident Evil Requiem", "RESIDENT EVIL requiem", "RESIDENT EVIL REQUIEM" };
            foreach (var r in roots)
            {
                foreach (var nm in names)
                {
                    string d = Path.Combine(r, nm);
                    if (File.Exists(Path.Combine(d, "re9.exe"))) return d;
                }
            }
            return null;
        }
    }

    // =========================================================================
    // Main Adrenalin-Styled Window + Background Tray Controller
    // =========================================================================
    internal sealed class MainForm : Form
    {
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wp, int lp);
        [DllImport("user32.dll", SetLastError = true)] static extern bool DestroyIcon(IntPtr hIcon);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        private static void ApplyDarkTheme(Control c)
        {
            if (c == null) return;
            c.HandleCreated += (s, e) => { try { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); } catch { } };
            if (c.IsHandleCreated) { try { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); } catch { } }
        }

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;

        private readonly bool _startInTray;
        private bool _forceExit;
        private int _activeTab;

        private NotifyIcon _tray;
        private Icon _icoIdle;
        private Icon _icoUpdate;
        private System.Windows.Forms.Timer _bgTimer;
        private System.Windows.Forms.Timer _compatTimer;

        // Top nav controls
        private Panel _header;
        private Label _lblBrand, _tabUpdates, _tabReady, _tabTools, _tabBackups, _tabVerify, _tabSystem, _tabSendLog;
        private Panel _tabUnderline;
        private Button _btnMin, _btnClose;

        // Pages
        private Panel _pageUpdates, _pageReady, _pageTools, _pageBackups, _pageVerify, _pageSystem, _pageSendLog;

        // Readiness tab controls
        private ReadinessReport _readyReport;
        private SharpPanel _readyBanner;
        private Label _lblReadyVerdict, _lblReadyStats;
        private FlatButton _btnReadyRecheck, _btnReadyFix, _btnReadyCopy;
        private ListBox _lbReady;
        private bool _readyLoading;

        // Send Log tab controls
        private ComboBox _cmbCategory;
        private TextBox _txtContact, _txtProblemDesc, _txtLogPreview;
        private AdrenalinToggle _togIncInstallLog, _togIncEvents;
        private FlatButton _btnSendLog, _btnSaveLog, _btnBuildPreview;
        private Label _lblSendStatus;
        private string _lastBuiltLogText = "";

        // Updates tab controls
        private Label _lblUpdBannerTitle, _lblUpdBannerSub, _lblUpdProgress;
        private SharpPanel _cardUpdate;
        private TextBox _txtChangelog, _txtInstallDir;
        private FlatProgressBar _pbDownload;
        private FlatButton _btnPrimaryAction, _btnCheckNow, _btnOpenGitHub, _btnBrowseDir;
        private Panel _kvConfigPanel;
        private AdrenalinToggle _togAutostart, _togNotify, _togAutoBackup, _togDesktopMenu;

        // Tools tab controls
        private AdrenalinToggle _dtHybrid, _dtMpo, _dtBootWake;
        private Label _stHybrid, _stMpo, _stBootWake, _lblFsrHeader, _lblToolsStatus;
        private FlatButton _btnToolFsrLite, _btnToolFsrFull, _btnToolFsrStock;
        private TextBox _txtToolsLog;

        // Verify tab controls
        private TextBox _txtVerifyLog;
        private FlatButton _btnVerifyEac, _btnVerifyDiag;

        // Backups tab controls
        private ListView _lvBackups;
        private FlatButton _btnCreateBackup, _btnRestoreBackup, _btnDeleteBackup, _btnOpenBackupDir;
        private FlatButton _btnBrowseBackupDir, _btnMaxBakMinus, _btnMaxBakPlus;
        private TextBox _txtBackupDir, _txtBackupLog;
        private Label _lblMaxBackupsVal;

        // System tab controls
        private TextBox _txtSysInfo;
        private FlatButton _btnRefreshSys, _btnOpenCustomDir;

        // State
        private LocalStatus _local;
        private RemoteManifest _remote;
        private CancellationTokenSource _dlCts;
        private bool _isBusy;
        private string _lastNotifiedVer = "";

        public MainForm(bool startInTray)
        {
            _startInTray = startInTray;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition   = FormStartPosition.CenterScreen;
            Size            = new Size(980, 630);
            BackColor       = Theme.BgWindow;
            ForeColor       = Theme.TextPrimary;
            Font            = Theme.FontBody;
            Text            = "AMD BC-160 — Центр обновлений и резервных копий";
            DoubleBuffered  = true;

            _icoIdle   = CreateSharpIcon(Theme.BgHeader, Theme.AmdRed, "BC");
            _icoUpdate = CreateSharpIcon(Theme.AmdRed, Color.White, "UP");
            Icon       = _icoIdle;

            BuildTray();
            BuildHeader();
            BuildUpdatesPage();
            BuildReadinessPage();
            BuildToolsPage();
            BuildBackupsPage();
            BuildVerifyPage();
            BuildSystemPage();
            BuildSendLogPage();

            SwitchTab(0);
            RefreshLocalState();
            RefreshBackupList();

            // Background update checker timer (every 6 hours + initial check after 12s in tray or 1s in GUI)
            _bgTimer = new System.Windows.Forms.Timer();
            _bgTimer.Interval = startInTray ? 15000 : 800;
            _bgTimer.Tick += async (s, e) =>
            {
                _bgTimer.Interval = 6 * 60 * 60 * 1000; // 6 hours
                await CheckForUpdatesAsync(fromBackground: startInTray && !Visible);
            };
            _bgTimer.Start();

            // Silent background game compatibility check (on startup + every 3 minutes)
            Task.Run(() => Engine.ApplyGameCompatFixesSilent());
            _compatTimer = new System.Windows.Forms.Timer();
            _compatTimer.Interval = 3 * 60 * 1000;
            _compatTimer.Tick += (s, e) => Task.Run(() => Engine.ApplyGameCompatFixesSilent());
            _compatTimer.Start();

            if (startInTray)
            {
                ShowInTaskbar = false;
                WindowState = FormWindowState.Minimized;
                Opacity = 0;
                Load += (s, e) => { Hide(); Opacity = 1; };
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(Theme.BorderLight, 1))
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        private static Icon CreateSharpIcon(Color bg, Color accent, string text)
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                using (var br = new SolidBrush(bg)) g.FillRectangle(br, 0, 0, 32, 32);
                using (var pen = new Pen(accent, 3)) g.DrawRectangle(pen, 1, 1, 29, 29);
                using (var f = new Font("Segoe UI", 11f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var tb = new SolidBrush(Color.White))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString(text, f, tb, new RectangleF(0, 1, 32, 30), sf);
                }
                IntPtr h = bmp.GetHicon();
                try { return (Icon)Icon.FromHandle(h).Clone(); }
                finally { DestroyIcon(h); }
            }
        }

        private void BuildTray()
        {
            var menu = new ContextMenuStrip();
            menu.BackColor = Theme.BgPanel;
            menu.ForeColor = Theme.TextPrimary;
            menu.ShowImageMargin = false;

            var miOpen   = new ToolStripMenuItem("Открыть AMD BC-160 Software", null, (s, e) => BringToFrontWindow());
            var miCheck  = new ToolStripMenuItem("Проверить обновления", null, async (s, e) => { BringToFrontWindow(); SwitchTab(0); await CheckForUpdatesAsync(false); });
            var miReady  = new ToolStripMenuItem("Совместимость платформы", null, (s, e) => { BringToFrontWindow(); SwitchTab(1); });
            var miTools  = new ToolStripMenuItem("Инструменты и анлокер звука", null, (s, e) => { BringToFrontWindow(); SwitchTab(2); });
            var miBackup = new ToolStripMenuItem("Резервные копии и откат", null, (s, e) => { BringToFrontWindow(); SwitchTab(3); });
            var miVerify = new ToolStripMenuItem("Проверка подписей и античитов", null, (s, e) => { BringToFrontWindow(); SwitchTab(4); });
            var miLog    = new ToolStripMenuItem("Отправить лог ошибки", null, (s, e) => { BringToFrontWindow(); SwitchTab(6); });
            var miExit   = new ToolStripMenuItem("Выход", null, (s, e) => { _forceExit = true; _tray.Visible = false; Application.Exit(); });

            menu.Items.Add(miOpen);
            menu.Items.Add(miCheck);
            menu.Items.Add(miReady);
            menu.Items.Add(miTools);
            menu.Items.Add(miBackup);
            menu.Items.Add(miVerify);
            menu.Items.Add(miLog);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miExit);

            _tray = new NotifyIcon
            {
                Icon = _icoIdle,
                Text = "AMD BC-160 Updater",
                ContextMenuStrip = menu,
                Visible = true
            };
            _tray.DoubleClick += (s, e) => BringToFrontWindow();
            _tray.BalloonTipClicked += (s, e) => { BringToFrontWindow(); SwitchTab(0); };
        }

        public void BringToFrontWindow()
        {
            ShowInTaskbar = true;
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_forceExit && e.CloseReason == CloseReason.UserClosing && Engine.GetBoolPref("AutostartTray", Engine.IsAutostartEnabled()))
            {
                e.Cancel = true;
                Hide();
                ShowInTaskbar = false;
                return;
            }
            if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
            if (_icoIdle != null) _icoIdle.Dispose();
            if (_icoUpdate != null) _icoUpdate.Dispose();
            base.OnFormClosing(e);
        }

        // =====================================================================
        // Top Adrenalin Header Bar
        // =====================================================================
        private void BuildHeader()
        {
            _header = new Panel
            {
                Location  = new Point(1, 1),
                Size      = new Size(Width - 2, 48),
                BackColor = Theme.BgHeader
            };
            _header.Paint += (s, e) =>
            {
                // Sharp AMD crimson square emblem on far left
                using (var br = new SolidBrush(Theme.AmdRed))
                    e.Graphics.FillRectangle(br, 0, 0, 48, 48);
                // Crisp AMD-style geometric corner arrow inside red square
                using (var wb = new SolidBrush(Color.White))
                {
                    Point[] topRight = { new Point(15, 14), new Point(34, 14), new Point(34, 33), new Point(28, 27), new Point(28, 20), new Point(21, 20) };
                    Point[] botLeft  = { new Point(14, 23), new Point(21, 23), new Point(21, 28), new Point(26, 28), new Point(26, 34), new Point(14, 34) };
                    e.Graphics.FillPolygon(wb, topRight);
                    e.Graphics.FillPolygon(wb, botLeft);
                }
                // Bottom 1px divider
                using (var pen = new Pen(Theme.Border, 1))
                    e.Graphics.DrawLine(pen, 0, 47, _header.Width, 47);
            };
            _header.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0); } };

            _lblBrand = new Label
            {
                Text      = "BC-160",
                Font      = Theme.FontBrand,
                ForeColor = Theme.TextPrimary,
                AutoSize  = true,
                Location  = new Point(62, 15),
                BackColor = Color.Transparent
            };
            _lblBrand.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0); } };

            _tabUpdates  = MakeTabLabel("ОБНОВЛЕНИЯ", 136, 0);
            _tabReady    = MakeTabLabel("СОВМЕСТИМОСТЬ", 240, 1);
            _tabTools    = MakeTabLabel("ИНСТРУМЕНТЫ", 372, 2);
            _tabBackups  = MakeTabLabel("БЭКАПЫ", 488, 3);
            _tabVerify   = MakeTabLabel("ПРОВЕРКА", 564, 4);
            _tabSystem   = MakeTabLabel("СИСТЕМА", 654, 5);
            _tabSendLog  = MakeTabLabel("ОТПРАВИТЬ ЛОГ", 734, 6);

            _tabUnderline = new Panel
            {
                Height    = 2,
                BackColor = Theme.AmdRed,
                Location  = new Point(136, 46)
            };

            _btnMin = MakeCaptionBtn("—", Width - 94);
            _btnMin.Click += (s, e) => { WindowState = FormWindowState.Minimized; };

            _btnClose = MakeCaptionBtn("×", Width - 48);
            _btnClose.Font = new Font("Segoe UI", 13f, FontStyle.Regular);
            _btnClose.MouseEnter += (s, e) => _btnClose.BackColor = Theme.AmdRed;
            _btnClose.MouseLeave += (s, e) => _btnClose.BackColor = Theme.BgHeader;
            _btnClose.Click += (s, e) => Close();

            _header.Controls.AddRange(new Control[] { _lblBrand, _tabUpdates, _tabReady, _tabTools, _tabBackups, _tabVerify, _tabSystem, _tabSendLog, _tabUnderline, _btnMin, _btnClose });
            Controls.Add(_header);
            LayoutHeaderTabs();
        }

        private void LayoutHeaderTabs()
        {
            if (_lblBrand == null || _tabUpdates == null) return;
            int x = _lblBrand.Left + _lblBrand.PreferredWidth + 20;
            Label[] tabs = { _tabUpdates, _tabReady, _tabTools, _tabBackups, _tabVerify, _tabSystem, _tabSendLog };
            int maxRight = Width - 102;
            int gap = 16;
            int totalW = 0;
            foreach (var tb in tabs) totalW += tb.PreferredWidth;
            if (x + totalW + gap * (tabs.Length - 1) > maxRight) gap = 11;
            if (x + totalW + gap * (tabs.Length - 1) > maxRight)
            {
                _tabSendLog.Text = "ОТПР. ЛОГ";
                totalW = 0;
                foreach (var tb in tabs) totalW += tb.PreferredWidth;
            }
            if (x + totalW + gap * (tabs.Length - 1) > maxRight) gap = 8;
            foreach (var tb in tabs)
            {
                tb.Location = new Point(x, 16);
                x += tb.PreferredWidth + gap;
            }
            Label cur = tabs[Math.Max(0, Math.Min(tabs.Length - 1, _activeTab))];
            _tabUnderline.Location = new Point(cur.Left, 46);
            _tabUnderline.Width = cur.PreferredWidth;
        }

        private Label MakeTabLabel(string text, int x, int idx)
        {
            var lbl = new Label
            {
                Text        = text,
                Font        = Theme.FontTab,
                ForeColor   = Theme.TextSecondary,
                AutoSize    = true,
                UseMnemonic = false,
                Location    = new Point(x, 16),
                Cursor      = Cursors.Hand,
                BackColor   = Color.Transparent
            };
            lbl.Click += (s, e) => SwitchTab(idx);
            lbl.MouseEnter += (s, e) => { if (_activeTab != idx) lbl.ForeColor = Theme.TextPrimary; };
            lbl.MouseLeave += (s, e) => { if (_activeTab != idx) lbl.ForeColor = Theme.TextSecondary; };
            return lbl;
        }

        private Button MakeCaptionBtn(string text, int x)
        {
            var b = new Button
            {
                Text      = text,
                Location  = new Point(x, 0),
                Size      = new Size(46, 47),
                FlatStyle = FlatStyle.Flat,
                BackColor = Theme.BgHeader,
                ForeColor = Theme.TextPrimary,
                Font      = new Font("Segoe UI", 10f, FontStyle.Regular),
                TabStop   = false,
                Cursor    = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Theme.BtnSecHover;
            b.FlatAppearance.MouseDownBackColor = Theme.BtnSecDown;
            return b;
        }

        private void SwitchTab(int idx)
        {
            _activeTab = idx;
            _pageUpdates.Visible   = (idx == 0);
            _pageReady.Visible     = (idx == 1);
            _pageTools.Visible     = (idx == 2);
            _pageBackups.Visible   = (idx == 3);
            _pageVerify.Visible    = (idx == 4);
            _pageSystem.Visible    = (idx == 5);
            _pageSendLog.Visible   = (idx == 6);

            _tabUpdates.ForeColor = idx == 0 ? Color.White : Theme.TextSecondary;
            _tabReady.ForeColor   = idx == 1 ? Color.White : Theme.TextSecondary;
            _tabTools.ForeColor   = idx == 2 ? Color.White : Theme.TextSecondary;
            _tabBackups.ForeColor = idx == 3 ? Color.White : Theme.TextSecondary;
            _tabVerify.ForeColor  = idx == 4 ? Color.White : Theme.TextSecondary;
            _tabSystem.ForeColor  = idx == 5 ? Color.White : Theme.TextSecondary;
            _tabSendLog.ForeColor = idx == 6 ? Color.White : Theme.TextSecondary;

            Label[] tabs = { _tabUpdates, _tabReady, _tabTools, _tabBackups, _tabVerify, _tabSystem, _tabSendLog };
            Label cur = tabs[Math.Max(0, Math.Min(tabs.Length - 1, idx))];
            _tabUnderline.Location = new Point(cur.Left, 46);
            _tabUnderline.Width    = cur.PreferredWidth;

            if (idx == 1 && _readyReport == null && !_readyLoading) { var _ = RunReadinessCheckAsync(); }
            if (idx == 2 || idx == 5) RefreshLocalState();
            if (idx == 3) RefreshBackupList();
        }

        // =====================================================================
        // TAB 1: ОБНОВЛЕНИЯ
        // =====================================================================
        private void BuildUpdatesPage()
        {
            _pageUpdates = new Panel { Location = new Point(1, 49), Size = new Size(Width - 2, Height - 50), BackColor = Theme.BgWindow };

            // Left column: Current config + Settings (height total: 18 + 332 + 12 + 198 = 560)
            var cardCfg = new SharpPanel { Location = new Point(20, 18), Size = new Size(305, 332) };
            var hdrCfg = new Label { Text = "УСТАНОВЛЕННЫЙ ДРАЙВЕР", Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(14, 12), AutoSize = true };
            _kvConfigPanel = new Panel { Location = new Point(14, 38), Size = new Size(277, 282), BackColor = Theme.BgPanel };
            cardCfg.Controls.Add(hdrCfg);
            cardCfg.Controls.Add(_kvConfigPanel);

            var cardPrefs = new SharpPanel { Location = new Point(20, 362), Size = new Size(305, 198) };
            var hdrPrefs = new Label { Text = "ПАРАМЕТРЫ", Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(14, 12), AutoSize = true };
            cardPrefs.Controls.Add(hdrPrefs);

            _togAutostart = AddToggleRow(cardPrefs, "Запуск в трее с Windows", 42, Engine.IsAutostartEnabled());
            _togAutostart.CheckedChanged += (s, e) =>
            {
                Engine.SetAutostart(_togAutostart.Checked);
                Engine.SetBoolPref("AutostartTray", _togAutostart.Checked);
            };

            _togNotify = AddToggleRow(cardPrefs, "Уведомления Windows", 80, Engine.GetBoolPref("WinNotify", true));
            _togNotify.CheckedChanged += (s, e) => Engine.SetBoolPref("WinNotify", _togNotify.Checked);

            _togAutoBackup = AddToggleRow(cardPrefs, "Авто-бэкап перед обновлением", 118, Engine.GetBoolPref("AutoBackup", true));
            _togAutoBackup.CheckedChanged += (s, e) => Engine.SetBoolPref("AutoBackup", _togAutoBackup.Checked);

            _togDesktopMenu = AddToggleRow(cardPrefs, "Меню ПКМ на Рабочем столе", 156, Engine.IsDesktopMenuEnabled());
            _togDesktopMenu.CheckedChanged += (s, e) => Engine.SetDesktopMenu(_togDesktopMenu.Checked);

            // Right column: Update card (340 + 618 = 958)
            _cardUpdate = new SharpPanel { Location = new Point(340, 18), Size = new Size(618, 542), LeftAccent = Theme.Border };

            _lblUpdBannerTitle = new Label
            {
                Text      = "Проверка обновлений...",
                Font      = Theme.FontTitle,
                ForeColor = Theme.TextPrimary,
                Location  = new Point(20, 18),
                Size      = new Size(578, 28)
            };
            _lblUpdBannerSub = new Label
            {
                Text      = "Источник: github.com/" + Engine.RepoSlug,
                Font      = Theme.FontSmall,
                ForeColor = Theme.TextSecondary,
                Location  = new Point(20, 48),
                Size      = new Size(578, 20)
            };

            var lblChgHdr = new Label
            {
                Text      = "СПИСОК ИЗМЕНЕНИЙ",
                Font      = Theme.FontSection,
                ForeColor = Theme.TextSecondary,
                Location  = new Point(20, 82),
                AutoSize  = true
            };

            var chgBox = new SharpPanel { Location = new Point(20, 104), Size = new Size(578, 250), BackColor = Theme.BgInput };
            _txtChangelog = new TextBox
            {
                Location    = new Point(10, 10),
                Size        = new Size(558, 230),
                Multiline   = true,
                ReadOnly    = true,
                ScrollBars  = ScrollBars.Vertical,
                BackColor   = Theme.BgInput,
                ForeColor   = Color.FromArgb(216, 216, 216),
                BorderStyle = BorderStyle.None,
                Font        = Theme.FontBody,
                Text        = "Нажмите «Проверить сейчас» для получения информации о последнем релизе."
            };
            ApplyDarkTheme(_txtChangelog);
            chgBox.Controls.Add(_txtChangelog);

            var lblDirHdr = new Label
            {
                Text      = "ПАПКА УСТАНОВКИ ПАКЕТА",
                Font      = Theme.FontSection,
                ForeColor = Theme.TextSecondary,
                Location  = new Point(20, 364),
                AutoSize  = true
            };
            var dirBox = new SharpPanel { Location = new Point(20, 384), Size = new Size(468, 30), BackColor = Theme.BgInput };
            _txtInstallDir = new TextBox
            {
                Location    = new Point(8, 6),
                Size        = new Size(452, 18),
                ReadOnly    = true,
                BackColor   = Theme.BgInput,
                ForeColor   = Theme.TextPrimary,
                BorderStyle = BorderStyle.None,
                Font        = Theme.FontSmall,
                Text        = GetTargetInstallDir()
            };
            dirBox.Controls.Add(_txtInstallDir);

            _btnBrowseDir = new FlatButton { Text = "ВЫБРАТЬ", IsPrimary = false, Location = new Point(496, 384), Size = new Size(102, 30) };
            _btnBrowseDir.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog { Description = "Выберите папку для загрузки и установки пакета драйвера BC-160", SelectedPath = GetTargetInstallDir() })
                {
                    if (fbd.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                    {
                        Engine.SetStringPref("InstallTargetDir", fbd.SelectedPath);
                        _txtInstallDir.Text = fbd.SelectedPath;
                    }
                }
            };

            _pbDownload = new FlatProgressBar { Location = new Point(20, 428), Size = new Size(578, 6), Value = 0 };
            _lblUpdProgress = new Label
            {
                Text      = "Готов к проверке.",
                Font      = Theme.FontMono,
                ForeColor = Theme.TextSecondary,
                Location  = new Point(20, 440),
                Size      = new Size(578, 22)
            };

            _btnPrimaryAction = new FlatButton
            {
                Text      = "ПРОВЕРИТЬ ОБНОВЛЕНИЯ",
                IsPrimary = true,
                Location  = new Point(20, 480),
                Size      = new Size(275, 36)
            };
            _btnPrimaryAction.Click += async (s, e) => await OnPrimaryUpdateClickAsync();

            _btnCheckNow = new FlatButton
            {
                Text      = "ПРОВЕРИТЬ СЕЙЧАС",
                IsPrimary = false,
                Location  = new Point(307, 480),
                Size      = new Size(165, 36)
            };
            _btnCheckNow.Click += async (s, e) =>
            {
                if (_isBusy && _dlCts != null) { _dlCts.Cancel(); return; }
                await CheckForUpdatesAsync(false);
            };

            _btnOpenGitHub = new FlatButton
            {
                Text      = "GITHUB",
                IsPrimary = false,
                Location  = new Point(484, 480),
                Size      = new Size(114, 36)
            };
            _btnOpenGitHub.Click += (s, e) =>
            {
                string u = (_remote != null && !string.IsNullOrEmpty(_remote.ReleaseUrl))
                    ? _remote.ReleaseUrl
                    : "https://github.com/" + Engine.RepoSlug + "/releases";
                try { Process.Start(new ProcessStartInfo(u) { UseShellExecute = true }); } catch { }
            };

            _cardUpdate.Controls.AddRange(new Control[] {
                _lblUpdBannerTitle, _lblUpdBannerSub, lblChgHdr, chgBox,
                lblDirHdr, dirBox, _btnBrowseDir,
                _pbDownload, _lblUpdProgress, _btnPrimaryAction, _btnCheckNow, _btnOpenGitHub
            });

            _pageUpdates.Controls.Add(cardCfg);
            _pageUpdates.Controls.Add(cardPrefs);
            _pageUpdates.Controls.Add(_cardUpdate);
            Controls.Add(_pageUpdates);
        }

        private AdrenalinToggle AddToggleRow(Control parent, string label, int y, bool init)
        {
            var lbl = new Label { Text = label, Font = Theme.FontBody, ForeColor = Theme.TextPrimary, Location = new Point(14, y), Size = new Size(230, 22) };
            var tog = new AdrenalinToggle { Location = new Point(252, y + 1), Checked = init };
            parent.Controls.Add(lbl);
            parent.Controls.Add(tog);
            return tog;
        }

        private void AddKvRow(Panel host, string k, string v, int rowIdx, Color? valColor = null)
        {
            int y = rowIdx * 34;
            var lk = new Label { Text = k, Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, Location = new Point(0, y + 6), Size = new Size(118, 20) };
            var lv = new Label { Text = v, Font = Theme.FontBodyBold, ForeColor = valColor ?? Theme.TextPrimary, Location = new Point(120, y + 5), Size = new Size(157, 22), TextAlign = ContentAlignment.TopRight };
            var sep = new Panel { Location = new Point(0, y + 32), Size = new Size(host.Width, 1), BackColor = Theme.Divider };
            host.Controls.Add(lk);
            host.Controls.Add(lv);
            host.Controls.Add(sep);
        }

        // =====================================================================
        // TAB 1: СОВМЕСТИМОСТЬ ПЛАТФОРМЫ (READINESS)
        // =====================================================================
        private void BuildReadinessPage()
        {
            _pageReady = new Panel { Location = new Point(1, 49), Size = new Size(Width - 2, Height - 50), BackColor = Theme.BgWindow, Visible = false };

            _readyBanner = new SharpPanel { Location = new Point(20, 18), Size = new Size(938, 70), LeftAccent = Theme.BorderLight };
            _lblReadyVerdict = new Label
            {
                Location = new Point(18, 12), Size = new Size(510, 26),
                Font = Theme.FontTitle, ForeColor = Theme.TextPrimary,
                Text = "Проверка совместимости платформы...",
                UseMnemonic = false
            };
            _lblReadyStats = new Label
            {
                Location = new Point(18, 41), Size = new Size(510, 18),
                Font = Theme.FontMono, ForeColor = Theme.TextSecondary,
                Text = "Оценка видеокарты вывода, WDDM, PCIe, ОЗУ, файла подкачки, BIOS и драйверов...",
                UseMnemonic = false
            };

            _btnReadyFix = new FlatButton { Text = "ИСПРАВИТЬ НАСТРОЙКИ", IsPrimary = true, Location = new Point(538, 18), Size = new Size(166, 34), Enabled = false };
            _btnReadyFix.Click += async (s, e) => await FixReadinessSettingsAsync();

            _btnReadyRecheck = new FlatButton { Text = "ПРОВЕРИТЬ", IsPrimary = false, Location = new Point(712, 18), Size = new Size(116, 34) };
            _btnReadyRecheck.Click += async (s, e) => await RunReadinessCheckAsync();

            _btnReadyCopy = new FlatButton { Text = "КОПИЯ", IsPrimary = false, Location = new Point(836, 18), Size = new Size(88, 34) };
            _btnReadyCopy.Click += (s, e) =>
            {
                if (_readyReport == null) return;
                try
                {
                    Clipboard.SetText(_readyReport.BuildTextReport(true));
                    _lblReadyStats.Text = "[OK] Отчёт скопирован в буфер обмена.";
                }
                catch { }
            };

            _readyBanner.Controls.AddRange(new Control[] { _lblReadyVerdict, _lblReadyStats, _btnReadyFix, _btnReadyRecheck, _btnReadyCopy });

            var listHost = new SharpPanel { Location = new Point(20, 100), Size = new Size(938, 460), BackColor = Theme.BgInput };
            _lbReady = new ListBox
            {
                Location = new Point(2, 2), Size = new Size(934, 456),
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
                string det = it.Detail(true) ?? "";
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
                Color rowBg = (e.State & DrawItemState.Selected) != 0 ? Theme.BgRowSel : (alt ? Color.FromArgb(24, 24, 24) : Color.FromArgb(19, 19, 19));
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
                int rightW = 295;
                int titleMaxW = Math.Max(140, e.Bounds.Width - 78 - rightW - 8);
                string titleStr = "[" + it.Category + "] " + it.Title(true);
                TextRenderer.DrawText(g, titleStr, Theme.FontBodyBold, new Rectangle(tx, e.Bounds.Y + 8, titleMaxW, 20), Theme.TextPrimary, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                string curStr = it.Current(true) ?? "";
                if (it.CanAutoFix) curStr = "[авто] " + curStr;
                var valRect = new Rectangle(e.Bounds.Right - rightW - 14, e.Bounds.Y + 8, rightW, 20);
                TextRenderer.DrawText(g, curStr, Theme.FontBodyBold, valRect, accent, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                string det = it.Detail(true) ?? "";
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
            if (_lblReadyVerdict != null) { _lblReadyVerdict.ForeColor = Theme.TextPrimary; _lblReadyVerdict.Text = "Выполняется проверка платформы..."; }
            try
            {
                _readyReport = await Task.Run(() => ReadinessChecker.RunLiveCheck());
                RenderReadinessReport();
            }
            catch (Exception ex)
            {
                if (_lblReadyVerdict != null) { _lblReadyVerdict.ForeColor = Theme.WarnAmber; _lblReadyVerdict.Text = "Ошибка проверки"; }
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
            _lblReadyVerdict.Text = _readyReport.VerdictRu();
            _lblReadyStats.ForeColor = Theme.TextSecondary;
            _lblReadyStats.Text = string.Format("OK: {0}  |  WARN: {1}  |  FAIL: {2}  |  Авто-исправление: {3}",
                _readyReport.OkCount, _readyReport.WarnCount, _readyReport.FailCount, _readyReport.FixableCount);
            string ps1 = Engine.FindInstallerScript(_local);
            _btnReadyFix.Enabled = !_isBusy && _readyReport.FixableCount > 0 && !string.IsNullOrEmpty(ps1);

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
            if (_isBusy) return;
            string ps1 = Engine.FindInstallerScript(_local);
            if (string.IsNullOrEmpty(ps1))
            {
                MessageBox.Show("Не найден скрипт Install_BC160_WHQL_v3.0.ps1.\nУкажите папку пакета на вкладке «ОБНОВЛЕНИЯ» или переустановите пакет.", "Скрипт не найден", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _lblReadyStats.Text = "Применяются настройки реестра, Fast Startup, ASPM и стабильности...";
            _btnReadyFix.Enabled = false;
            _btnReadyRecheck.Enabled = false;
            await RunPsIntoBoxAsync("-NoProfile -ExecutionPolicy Bypass -File \"" + ps1 + "\" -Lang ru -GuiAction ApplyHotfix", Path.GetDirectoryName(ps1), _txtToolsLog);
            RefreshLocalState();
            await RunReadinessCheckAsync();
        }

        // =====================================================================
        // TAB 2: ИНСТРУМЕНТЫ (Анлокер звука, режимы, FSR 4, обслуживание)
        // =====================================================================
        private void BuildToolsPage()
        {
            _pageTools = new Panel { Location = new Point(1, 49), Size = new Size(Width - 2, Height - 50), BackColor = Theme.BgWindow, Visible = false };

            // Left card: Maintenance & Utilities (424 x 268)
            var c1 = new SharpPanel { Location = new Point(20, 18), Size = new Size(424, 268) };
            c1.Controls.Add(new Label { Text = "ОБСЛУЖИВАНИЕ И УТИЛИТЫ", Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(16, 12), AutoSize = true, UseMnemonic = false });

            AddToolRow(c1, "Включить звук по Mini-DP / HDMI\r\n(UEFI Audio Unlocker, Secure Boot ON)", "АНЛОКЕР ЗВУКА", 44, true, () => LaunchAudioTool());
            AddToolRow(c1, "Починить панель и ползунки разгона\r\n(Adrenalin 26.11.2 / Tuning / OpenCL)", "ПОЧИНИТЬ ADRENALIN", 100, false, async () => await RunToolActionAsync("RepairAdrenalin"));
            AddToolRow(c1, "Открыть установщик драйвера\r\n(Ядро WHQL / SPPT / переустановка)", "УСТАНОВЩИК", 156, false, () => LaunchInstallerExe());
            AddToolRow(c1, "Удалить все видеодрайверы AMD\r\n(Полная очистка без переустановки)", "УДАЛИТЬ ДРАЙВЕРЫ", 212, false, async () =>
            {
                if (MessageBox.Show(
                    "Удалить все видеодрайверы AMD, Adrenalin и кэш шейдеров?\n(Intel, NVIDIA и чипсет AMD не затрагиваются.)",
                    "Полная очистка AMD", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                    await RunToolActionAsync("CleanAmdOnly");
            });

            // Right card: Dynamic Live Mode Switches (500 x 268)
            var c2 = new SharpPanel { Location = new Point(458, 18), Size = new Size(500, 268) };
            c2.Controls.Add(new Label { Text = "ДИНАМИЧЕСКИЕ ПЕРЕКЛЮЧАТЕЛИ РЕЖИМОВ", Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(16, 12), AutoSize = true, UseMnemonic = false });

            AddDynToggleRow(c2, "Режим слепой карты без монитора в BC-160", "(Hybrid Mode)", 64, out _dtHybrid, out _stHybrid,
                async on => await RunToolActionAsync(on ? "ToggleHybridOn" : "ToggleHybridOff"));
            AddDynToggleRow(c2, "Фикс полос и зависаний 2D-окон на AM5", "(Откл. Windows MPO)", 128, out _dtMpo, out _stMpo,
                async on => await RunToolActionAsync(on ? "ToggleMpoOff" : "ToggleMpoOn"));
            AddDynToggleRow(c2, "Авто-снятие Кода 43 при старте ПК на AM5", "(AM5 BootWake)", 192, out _dtBootWake, out _stBootWake,
                async on => await RunToolActionAsync(on ? "InstallBootWake" : "RemoveBootWake"));

            // Middle strip: FSR 4 switcher
            var c3 = new SharpPanel { Location = new Point(20, 298), Size = new Size(938, 96) };
            _lblFsrHeader = new Label { Text = "МАСШТАБИРОВАНИЕ FSR 4.1.2 / АНТИЧИТ", Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(16, 12), AutoSize = true, UseMnemonic = false };
            c3.Controls.Add(_lblFsrHeader);

            _btnToolFsrLite  = new FlatButton { Text = "FSR 4.1.2 LITE (4L)", Location = new Point(16, 42), Size = new Size(195, 36) };
            _btnToolFsrLite.Click  += async (s, e) => await RunToolActionAsync("SetFsr4Lite");
            _btnToolFsrFull  = new FlatButton { Text = "FSR 4.1.2 FULL (4F)", Location = new Point(223, 42), Size = new Size(195, 36) };
            _btnToolFsrFull.Click  += async (s, e) => await RunToolActionAsync("SetFsr4Full");
            _btnToolFsrStock = new FlatButton { Text = "STOCK AMD (АНТИЧИТ)", Location = new Point(430, 42), Size = new Size(215, 36) };
            _btnToolFsrStock.Click += async (s, e) => await RunToolActionAsync("SetFsr4Stock");
            var btnTrayFsr = new FlatButton { Text = "ОТКРЫТЬ ТРЕЙ FSR 4", Location = new Point(657, 42), Size = new Size(265, 36) };
            btnTrayFsr.Click += (s, e) => LaunchFsrTrayExe();
            c3.Controls.AddRange(new Control[] { _btnToolFsrLite, _btnToolFsrFull, _btnToolFsrStock, btnTrayFsr });

            // Bottom live log for Tools
            _lblToolsStatus = new Label
            {
                Text      = "Переключатели показывают текущее состояние системы. После смены UMD, Hybrid или MPO перезагрузите ПК.",
                Font      = Theme.FontMono,
                ForeColor = Theme.TextSecondary,
                Location  = new Point(20, 404),
                Size      = new Size(938, 20),
                UseMnemonic = false
            };
            var logBox = new SharpPanel { Location = new Point(20, 428), Size = new Size(938, 132), BackColor = Theme.BgInput };
            _txtToolsLog = new TextBox
            {
                Location    = new Point(10, 8),
                Size        = new Size(918, 116),
                Multiline   = true,
                ReadOnly    = true,
                ScrollBars  = ScrollBars.Vertical,
                BackColor   = Theme.BgInput,
                ForeColor   = Color.FromArgb(205, 205, 205),
                BorderStyle = BorderStyle.None,
                Font        = Theme.FontMono,
                Text        = "Журнал инструментов готов. Выберите действие или переключите нужный режим выше."
            };
            ApplyDarkTheme(_txtToolsLog);
            logBox.Controls.Add(_txtToolsLog);

            _pageTools.Controls.AddRange(new Control[] { c1, c2, c3, _lblToolsStatus, logBox });
            Controls.Add(_pageTools);
        }

        private void AddToolRow(Control parent, string desc, string btnText, int y, bool primary, Action onClick)
        {
            parent.Controls.Add(new Label { Text = desc, Font = Theme.FontSmall, ForeColor = Theme.TextPrimary, Location = new Point(16, y + 4), Size = new Size(232, 36), UseMnemonic = false });
            var b = new FlatButton { Text = btnText, IsPrimary = primary, Location = new Point(252, y + 4), Size = new Size(156, 34) };
            b.Click += (s, e) => onClick();
            parent.Controls.Add(b);
            if (y < 200)
                parent.Controls.Add(new Panel { Location = new Point(16, y + 46), Size = new Size(392, 1), BackColor = Theme.Divider });
        }

        private void AddDynToggleRow(Control parent, string funcLabel, string techLabel, int y, out AdrenalinToggle tog, out Label stLbl, Action<bool> onToggle)
        {
            parent.Controls.Add(new Label { Text = funcLabel, Font = Theme.FontBody, ForeColor = Theme.TextPrimary, Location = new Point(16, y), Size = new Size(346, 18), UseMnemonic = false });
            parent.Controls.Add(new Label { Text = techLabel, Font = Theme.FontSmall, ForeColor = Theme.TextMuted, Location = new Point(16, y + 18), Size = new Size(280, 16), UseMnemonic = false });
            stLbl = new Label { Text = "OFF", Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, Location = new Point(366, y + 10), Size = new Size(72, 16), TextAlign = ContentAlignment.MiddleRight, UseMnemonic = false };
            tog = new AdrenalinToggle { Location = new Point(444, y + 9) };
            AdrenalinToggle captured = tog;
            tog.CheckedChanged += (s, e) => onToggle(captured.Checked);
            parent.Controls.Add(stLbl);
            parent.Controls.Add(tog);
            if (y < 180)
                parent.Controls.Add(new Panel { Location = new Point(16, y + 48), Size = new Size(468, 1), BackColor = Theme.Divider });
        }

        private void SyncToolStates()
        {
            if (_local == null || _dtHybrid == null) return;
            SetDynVisual(_dtHybrid,   _stHybrid,   _local.HybridModeActive, "ВКЛ", "ВЫКЛ");
            SetDynVisual(_dtMpo,      _stMpo,      _local.MpoDisabled,      "ВЫКЛ MPO", "СТОК");
            SetDynVisual(_dtBootWake, _stBootWake, _local.BootWakeActive,   "ВКЛ", "ВЫКЛ");

            if (_lblToolsStatus != null && !string.IsNullOrEmpty(_local.LegacyNvidia))
            {
                _lblToolsStatus.ForeColor = Theme.WarnAmber;
                _lblToolsStatus.Text = "[!] Старая NVIDIA (" + _local.LegacyNvidia + "): драйвер < 470.00 (Tesla/Fermi) ограничивает выбор BC-160 в Настройках Windows!";
            }

            if (_togDesktopMenu != null)
                _togDesktopMenu.SetCheckedSilent(Engine.IsDesktopMenuEnabled());

            if (_btnToolFsrLite != null)
            {
                string m = _local.Fsr4ShortMode ?? "none";
                _btnToolFsrLite.IsPrimary  = (m == "lite");  _btnToolFsrLite.Invalidate();
                _btnToolFsrFull.IsPrimary  = (m == "full");  _btnToolFsrFull.Invalidate();
                _btnToolFsrStock.IsPrimary = (m == "stock"); _btnToolFsrStock.Invalidate();
                _lblFsrHeader.Text = "МАСШТАБИРОВАНИЕ FSR 4.1.2 / АНТИЧИТ  —  АКТИВНО: " + (_local.Fsr4Mode ?? "OFF");
            }
        }

        private static void SetDynVisual(AdrenalinToggle t, Label st, bool active, string onText, string offText)
        {
            if (t == null || st == null) return;
            t.SetCheckedSilent(active);
            st.Text = active ? onText : offText;
            st.ForeColor = active ? Theme.OkGreen : Color.FromArgb(204, 46, 52);
        }

        private void SetToolsUiEnabled(bool en)
        {
            foreach (var t in new[] { _dtHybrid, _dtMpo, _dtBootWake })
                if (t != null) t.Enabled = en;
            foreach (var b in new[] { _btnToolFsrLite, _btnToolFsrFull, _btnToolFsrStock, _btnVerifyEac, _btnVerifyDiag })
                if (b != null) b.Enabled = en;
        }

        private async Task RunToolActionAsync(string actionName)
        {
            if (_isBusy) { SyncToolStates(); return; }
            string ps1 = Engine.FindInstallerScript(_local);
            if (string.IsNullOrEmpty(ps1))
            {
                MessageBox.Show("Не найден скрипт управления Install_BC160_WHQL_v3.0.ps1.\nУкажите папку пакета на вкладке «ОБНОВЛЕНИЯ» или переустановите пакет.", "Скрипт не найден", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                SyncToolStates();
                return;
            }
            _txtToolsLog.Clear();
            _lblToolsStatus.ForeColor = Theme.WarnAmber;
            _lblToolsStatus.Text = "Выполняется: " + actionName + "...";
            int code = await RunPsIntoBoxAsync("-NoProfile -ExecutionPolicy Bypass -File \"" + ps1 + "\" -Lang ru -GuiAction " + actionName, Path.GetDirectoryName(ps1), _txtToolsLog);
            RefreshLocalState();
            _lblToolsStatus.ForeColor = (code == 0) ? Theme.OkGreen : Theme.WarnAmber;
            _lblToolsStatus.Text = (code == 0)
                ? ("[OK] Выполнено (" + actionName + "). При смене UMD / Hybrid / MPO перезагрузите ПК.")
                : ("[ВНИМАНИЕ] Завершено с кодом " + code + ".");
        }

        private async Task RunVerifyIntoBoxAsync(string actionName)
        {
            if (_isBusy) return;
            string ps1 = Engine.FindInstallerScript(_local);
            if (string.IsNullOrEmpty(ps1))
            {
                if (actionName == "CollectDiag")
                {
                    string diagOnly = Path.Combine(Engine.CustomRoot, "Collect_BC160_Diagnostics.ps1");
                    if (File.Exists(diagOnly))
                    {
                        _txtVerifyLog.Clear();
                        _txtVerifyLog.AppendText("Сбор полной диагностики системы...\r\n");
                        await RunPsIntoBoxAsync("-NoProfile -ExecutionPolicy Bypass -File \"" + diagOnly + "\" -Lang ru -Silent", Engine.CustomRoot, _txtVerifyLog);
                        return;
                    }
                }
                MessageBox.Show("Не найден скрипт проверки Install_BC160_WHQL_v3.0.ps1.\nУкажите папку пакета на вкладке «ОБНОВЛЕНИЯ».", "Скрипт не найден", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _txtVerifyLog.Clear();
            _txtVerifyLog.AppendText(actionName == "VerifyEac" ? "Запуск проверки подписей WHQL и совместимости с античитами...\r\n\r\n" : "Сбор полной диагностики системы (.txt)...\r\n\r\n");
            await RunPsIntoBoxAsync("-NoProfile -ExecutionPolicy Bypass -File \"" + ps1 + "\" -Lang ru -GuiAction " + actionName, Path.GetDirectoryName(ps1), _txtVerifyLog);
        }

        private async Task<int> RunPsIntoBoxAsync(string psArgs, string workDir, TextBox targetBox)
        {
            _isBusy = true;
            SetToolsUiEnabled(false);
            int exitCode = -1;
            try
            {
                exitCode = await Task.Run(() =>
                {
                    var psi = new ProcessStartInfo("powershell.exe", psArgs)
                    {
                        WorkingDirectory       = string.IsNullOrEmpty(workDir) ? Engine.CustomRoot : workDir,
                        UseShellExecute        = false,
                        CreateNoWindow         = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError  = true,
                        StandardOutputEncoding = Encoding.UTF8,
                        StandardErrorEncoding  = Encoding.UTF8
                    };
                    using (var p = Process.Start(psi))
                    {
                        Action<string> onLine = line =>
                        {
                            if (line == null) return;
                            if (System.Text.RegularExpressions.Regex.IsMatch(line, @"^\[PROGRESS:\d+\]$")) return;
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
                        return p.ExitCode;
                    }
                });
            }
            catch (Exception ex)
            {
                targetBox.AppendText("\r\n[ОШИБКА] " + ex.Message + "\r\n");
            }
            finally
            {
                _isBusy = false;
                SetToolsUiEnabled(true);
            }
            return exitCode;
        }

        private void LaunchAudioTool()
        {
            string bat = Engine.FindAudioUnlockerBat(_local);
            if (!string.IsNullOrEmpty(bat))
            {
                try { Process.Start(new ProcessStartInfo(bat) { WorkingDirectory = Path.GetDirectoryName(bat), UseShellExecute = true, Verb = "runas" }); }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка запуска анлокера звука", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
            else
            {
                MessageBox.Show("Не найден вшитый анлокер звука (Tools\\BC160-Audio-Unlocker\\Install_BC160_Audio_UEFI.bat).\nУкажите папку установленного пакета на вкладке «ОБНОВЛЕНИЯ».", "Анлокер звука не найден", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void LaunchInstallerExe()
        {
            string exe = Engine.FindInstallerExe(_local);
            if (!string.IsNullOrEmpty(exe))
            {
                try { Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = true, Verb = "runas" }); }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка запуска установщика", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
            else
            {
                MessageBox.Show("BC160_Installer.exe не найден.\nУкажите папку пакета на вкладке «ОБНОВЛЕНИЯ» или скачайте полный пакет.", "Установщик не найден", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void LaunchFsrTrayExe()
        {
            string trayExe = Path.Combine(Engine.CustomRoot, "BC160_FSR4_Tray.exe");
            if (!File.Exists(trayExe) && _local != null && !string.IsNullOrEmpty(_local.InstallDir))
                trayExe = Path.Combine(_local.InstallDir, "BC160_FSR4_Tray.exe");
            if (File.Exists(trayExe))
            {
                try { Process.Start(new ProcessStartInfo(trayExe) { WorkingDirectory = Path.GetDirectoryName(trayExe), UseShellExecute = true, Verb = "runas" }); }
                catch { }
            }
            else
            {
                MessageBox.Show("BC160_FSR4_Tray.exe не найден (FSR 4 не установлен).", "Трей FSR 4", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        // =====================================================================
        // TAB 2: РЕЗЕРВНЫЕ КОПИИ И ОТКАТ (с выбором папки и лимита копий!)
        // =====================================================================
        private void BuildBackupsPage()
        {
            _pageBackups = new Panel { Location = new Point(1, 49), Size = new Size(Width - 2, Height - 50), BackColor = Theme.BgWindow, Visible = false };

            // Top action bar (938 x 54)
            var bar = new SharpPanel { Location = new Point(20, 18), Size = new Size(938, 54) };
            _btnCreateBackup = new FlatButton { Text = "СОЗДАТЬ БЭКАП", IsPrimary = true, Location = new Point(12, 10), Size = new Size(165, 34) };
            _btnCreateBackup.Click += async (s, e) => await RunCreateBackupAsync("Ручная точка восстановления");

            _btnRestoreBackup = new FlatButton { Text = "ОТКАТИТЬ ВЫБРАННЫЙ", IsPrimary = false, Location = new Point(189, 10), Size = new Size(185, 34) };
            _btnRestoreBackup.Click += async (s, e) => await RunRestoreSelectedAsync();

            _btnDeleteBackup = new FlatButton { Text = "УДАЛИТЬ", IsPrimary = false, Location = new Point(386, 10), Size = new Size(105, 34) };
            _btnDeleteBackup.Click += (s, e) => DeleteSelectedBackup();

            _btnOpenBackupDir = new FlatButton { Text = "ОТКРЫТЬ ПАПКУ", IsPrimary = false, Location = new Point(784, 10), Size = new Size(142, 34) };
            _btnOpenBackupDir.Click += (s, e) =>
            {
                string root = Engine.GetBackupsRoot();
                Directory.CreateDirectory(root);
                try { Process.Start("explorer.exe", root); } catch { }
            };

            bar.Controls.AddRange(new Control[] { _btnCreateBackup, _btnRestoreBackup, _btnDeleteBackup, _btnOpenBackupDir });

            // Backup Storage Settings Bar (Folder picker + Max backup count)
            var cfgBar = new SharpPanel { Location = new Point(20, 82), Size = new Size(938, 52) };
            cfgBar.Controls.Add(new Label { Text = "ПАПКА БЭКАПОВ:", Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(14, 18), AutoSize = true, UseMnemonic = false });

            var bdirBox = new SharpPanel { Location = new Point(136, 11), Size = new Size(410, 30), BackColor = Theme.BgInput };
            _txtBackupDir = new TextBox
            {
                Location    = new Point(8, 6),
                Size        = new Size(394, 18),
                ReadOnly    = true,
                BackColor   = Theme.BgInput,
                ForeColor   = Theme.TextPrimary,
                BorderStyle = BorderStyle.None,
                Font        = Theme.FontSmall,
                Text        = Engine.GetBackupsRoot()
            };
            bdirBox.Controls.Add(_txtBackupDir);

            _btnBrowseBackupDir = new FlatButton { Text = "ВЫБРАТЬ", IsPrimary = false, Location = new Point(554, 11), Size = new Size(92, 30) };
            _btnBrowseBackupDir.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog { Description = "Выберите папку для сохранения резервных копий драйвера BC-160", SelectedPath = Engine.GetBackupsRoot() })
                {
                    if (fbd.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                    {
                        Engine.SetBackupsRoot(fbd.SelectedPath);
                        _txtBackupDir.Text = fbd.SelectedPath;
                        AppendBackupLog("Папка резервных копий изменена: " + fbd.SelectedPath);
                        RefreshBackupList();
                    }
                }
            };

            cfgBar.Controls.Add(new Label { Text = "МАКС. КОПИЙ:", Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(666, 18), AutoSize = true, UseMnemonic = false });

            _btnMaxBakMinus = new FlatButton { Text = "-", IsPrimary = false, Location = new Point(772, 11), Size = new Size(32, 30) };
            var valBox = new SharpPanel { Location = new Point(808, 11), Size = new Size(80, 30), BackColor = Theme.BgInput };
            _lblMaxBackupsVal = new Label
            {
                Location    = new Point(0, 0),
                Size        = new Size(80, 30),
                Font        = Theme.FontBodyBold,
                ForeColor   = Theme.TextPrimary,
                TextAlign   = ContentAlignment.MiddleCenter,
                UseMnemonic = false
            };
            valBox.Controls.Add(_lblMaxBackupsVal);
            _btnMaxBakPlus = new FlatButton { Text = "+", IsPrimary = false, Location = new Point(892, 11), Size = new Size(32, 30) };

            Action updateMaxLabel = () =>
            {
                int v = Engine.GetMaxBackups();
                _lblMaxBackupsVal.Text = (v <= 0) ? "Без лим." : v.ToString();
                _lblMaxBackupsVal.ForeColor = (v <= 0) ? Theme.WarnAmber : Theme.TextPrimary;
            };
            updateMaxLabel();

            _btnMaxBakMinus.Click += (s, e) =>
            {
                int v = Engine.GetMaxBackups();
                Engine.SetMaxBackups(Math.Max(0, v - 1));
                updateMaxLabel();
                AppendBackupLog("Лимит резервных копий: " + (Engine.GetMaxBackups() == 0 ? "без ограничений" : Engine.GetMaxBackups() + " шт."));
            };
            _btnMaxBakPlus.Click += (s, e) =>
            {
                int v = Engine.GetMaxBackups();
                Engine.SetMaxBackups(Math.Min(50, v + 1));
                updateMaxLabel();
                AppendBackupLog("Лимит резервных копий: " + Engine.GetMaxBackups() + " шт.");
            };

            cfgBar.Controls.AddRange(new Control[] { bdirBox, _btnBrowseBackupDir, _btnMaxBakMinus, valBox, _btnMaxBakPlus });

            var listHost = new SharpPanel { Location = new Point(20, 144), Size = new Size(938, 258) };
            _lvBackups = new ListView
            {
                Location      = new Point(1, 1),
                Size          = new Size(936, 256),
                View          = View.Details,
                FullRowSelect = true,
                MultiSelect   = false,
                BorderStyle   = BorderStyle.None,
                BackColor     = Theme.BgPanelAlt,
                ForeColor     = Theme.TextPrimary,
                Font          = Theme.FontBody,
                OwnerDraw     = true,
                HeaderStyle   = ColumnHeaderStyle.Nonclickable
            };
            _lvBackups.Columns.Add("Дата и время", 150);
            _lvBackups.Columns.Add("Описание / Версия", 265);
            _lvBackups.Columns.Add("Ядро WHQL", 160);
            _lvBackups.Columns.Add("UMD / FSR 4", 170);
            _lvBackups.Columns.Add("SPPT", 92);
            _lvBackups.Columns.Add("Размер", 99);
            ApplyDarkTheme(_lvBackups);

            _lvBackups.DrawColumnHeader += (s, e) =>
            {
                using (var br = new SolidBrush(Theme.BgHeader)) e.Graphics.FillRectangle(br, e.Bounds);
                using (var pen = new Pen(Theme.Border, 1)) e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                TextRenderer.DrawText(e.Graphics, e.Header.Text.ToUpperInvariant(), Theme.FontSection,
                    new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 10, e.Bounds.Height),
                    Theme.TextSecondary, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            };
            _lvBackups.DrawItem += (s, e) => { /* drawn in DrawSubItem */ };
            _lvBackups.DrawSubItem += (s, e) =>
            {
                bool sel = e.Item.Selected;
                Color bg = sel ? Theme.BgRowSel : ((e.ItemIndex % 2 == 0) ? Theme.BgPanelAlt : Theme.BgPanel);
                using (var br = new SolidBrush(bg)) e.Graphics.FillRectangle(br, e.Bounds);
                if (sel && e.ColumnIndex == 0)
                {
                    using (var ab = new SolidBrush(Theme.AmdRed)) e.Graphics.FillRectangle(ab, e.Bounds.X, e.Bounds.Y, 3, e.Bounds.Height);
                }
                TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Theme.FontBody,
                    new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 10, e.Bounds.Height),
                    sel ? Color.White : Theme.TextPrimary, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            listHost.Controls.Add(_lvBackups);

            var lblLog = new Label { Text = "ЖУРНАЛ ОПЕРАЦИЙ БЭКАПА И ОТКАТА", Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(20, 412), AutoSize = true };
            var logBox = new SharpPanel { Location = new Point(20, 434), Size = new Size(938, 126), BackColor = Theme.BgInput };
            _txtBackupLog = new TextBox
            {
                Location    = new Point(10, 8),
                Size        = new Size(918, 110),
                Multiline   = true,
                ReadOnly    = true,
                ScrollBars  = ScrollBars.Vertical,
                BackColor   = Theme.BgInput,
                ForeColor   = Color.FromArgb(200, 200, 200),
                BorderStyle = BorderStyle.None,
                Font        = Theme.FontMono,
                Text        = "Папка хранения: " + Engine.GetBackupsRoot() + "  |  При превышении лимита самые старые копии удаляются автоматически.\r\nСохраняются: реестр BC-160 (SPPT, UMD, DCEVM, Hybrid), amdgcf.dat, UMD 26.11.2, FSR 4, CNext OD8 Bridge, System32 ADL и путь WHQL INF."
            };
            ApplyDarkTheme(_txtBackupLog);
            logBox.Controls.Add(_txtBackupLog);

            _pageBackups.Controls.AddRange(new Control[] { bar, cfgBar, listHost, lblLog, logBox });
            Controls.Add(_pageBackups);
        }

        // =====================================================================
        // TAB 3: ПРОВЕРКА ПОДПИСЕЙ, АНТИЧИТОВ И ЛОГОВ
        // =====================================================================
        private void BuildVerifyPage()
        {
            _pageVerify = new Panel { Location = new Point(1, 49), Size = new Size(Width - 2, Height - 50), BackColor = Theme.BgWindow, Visible = false };

            var bar = new SharpPanel { Location = new Point(20, 18), Size = new Size(938, 56) };
            _btnVerifyEac = new FlatButton { Text = "ПРОВЕРИТЬ ПОДПИСИ И EAC", IsPrimary = true, Location = new Point(12, 11), Size = new Size(225, 34) };
            _btnVerifyEac.Click += async (s, e) => await RunVerifyIntoBoxAsync("VerifyEac");

            _btnVerifyDiag = new FlatButton { Text = "СОБРАТЬ ДИАГНОСТИКУ (.TXT)", IsPrimary = false, Location = new Point(249, 11), Size = new Size(230, 34) };
            _btnVerifyDiag.Click += async (s, e) => await RunVerifyIntoBoxAsync("CollectDiag");

            var btnToSend = new FlatButton { Text = "ОТПРАВИТЬ ЛОГ", IsPrimary = false, Location = new Point(491, 11), Size = new Size(155, 34) };
            btnToSend.Click += (s, e) => SwitchTab(6);

            var btnOpenLogs = new FlatButton { Text = "ОТКРЫТЬ ПАПКУ ЛОГОВ", IsPrimary = false, Location = new Point(740, 11), Size = new Size(186, 34) };
            btnOpenLogs.Click += (s, e) =>
            {
                string ld = Path.Combine(Engine.CustomRoot, "Logs");
                Directory.CreateDirectory(ld);
                try { Process.Start("explorer.exe", ld); } catch { }
            };
            bar.Controls.AddRange(new Control[] { _btnVerifyEac, _btnVerifyDiag, btnToSend, btnOpenLogs });

            var box = new SharpPanel { Location = new Point(20, 86), Size = new Size(938, 474), BackColor = Theme.BgInput };
            _txtVerifyLog = new TextBox
            {
                Location    = new Point(12, 10),
                Size        = new Size(914, 454),
                Multiline   = true,
                ReadOnly    = true,
                ScrollBars  = ScrollBars.Vertical,
                BackColor   = Theme.BgInput,
                ForeColor   = Theme.TextPrimary,
                BorderStyle = BorderStyle.None,
                Font        = Theme.FontMono,
                Text        = "Нажмите «ПРОВЕРИТЬ ПОДПИСИ И EAC» для аудита WHQL-подписей драйвера, Secure Boot, TestSigning и совместимости с античитами (EAC / BattlEye / Vanguard / Faceit),\r\nили «СОБРАТЬ ДИАГНОСТИКУ (.TXT)» для сохранения полного отчёта по системе."
            };
            ApplyDarkTheme(_txtVerifyLog);
            box.Controls.Add(_txtVerifyLog);

            _pageVerify.Controls.AddRange(new Control[] { bar, box });
            Controls.Add(_pageVerify);
        }

        // =====================================================================
        // TAB 4: СИСТЕМА
        // =====================================================================
        private void BuildSystemPage()
        {
            _pageSystem = new Panel { Location = new Point(1, 49), Size = new Size(Width - 2, Height - 50), BackColor = Theme.BgWindow, Visible = false };

            var card = new SharpPanel { Location = new Point(20, 18), Size = new Size(938, 486) };
            var lbl = new Label { Text = "ТЕКУЩЕЕ СОСТОЯНИЕ ДРАЙВЕРА BC-160", Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(16, 14), AutoSize = true };
            var sysBox = new SharpPanel { Location = new Point(16, 40), Size = new Size(906, 430), BackColor = Theme.BgInput };
            _txtSysInfo = new TextBox
            {
                Location    = new Point(10, 10),
                Size        = new Size(886, 410),
                Multiline   = true,
                ReadOnly    = true,
                ScrollBars  = ScrollBars.Vertical,
                BackColor   = Theme.BgInput,
                ForeColor   = Theme.TextPrimary,
                BorderStyle = BorderStyle.None,
                Font        = Theme.FontMono
            };
            ApplyDarkTheme(_txtSysInfo);
            sysBox.Controls.Add(_txtSysInfo);
            card.Controls.Add(lbl);
            card.Controls.Add(sysBox);

            _btnRefreshSys = new FlatButton { Text = "ОБНОВИТЬ ДАННЫЕ", IsPrimary = true, Location = new Point(20, 518), Size = new Size(180, 36) };
            _btnRefreshSys.Click += (s, e) => RefreshLocalState();

            _btnOpenCustomDir = new FlatButton { Text = "ОТКРЫТЬ C:\\AMD_UMD_CUSTOM", IsPrimary = false, Location = new Point(212, 518), Size = new Size(235, 36) };
            _btnOpenCustomDir.Click += (s, e) =>
            {
                Directory.CreateDirectory(Engine.CustomRoot);
                try { Process.Start("explorer.exe", Engine.CustomRoot); } catch { }
            };

            _pageSystem.Controls.AddRange(new Control[] { card, _btnRefreshSys, _btnOpenCustomDir });
            Controls.Add(_pageSystem);
        }

        // =====================================================================
        // TAB 5: ОТПРАВИТЬ ЛОГ
        // =====================================================================
        private void BuildSendLogPage()
        {
            _pageSendLog = new Panel { Location = new Point(1, 49), Size = new Size(Width - 2, Height - 50), BackColor = Theme.BgWindow, Visible = false };

            // Left column: Category, Contact, Privacy toggles
            var cardLeft = new SharpPanel { Location = new Point(20, 18), Size = new Size(305, 542) };

            var lblCat = new Label { Text = "КАТЕГОРИЯ ПРОБЛЕМЫ", Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(14, 14), AutoSize = true };
            _cmbCategory = new ComboBox
            {
                Location      = new Point(14, 38),
                Size          = new Size(277, 26),
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle     = FlatStyle.Flat,
                BackColor     = Theme.BgInput,
                ForeColor     = Theme.TextPrimary,
                Font          = Theme.FontBody
            };
            _cmbCategory.Items.AddRange(new object[] {
                "Вылеты / TDR / моргание экрана",
                "Белый или чёрный экран (Mini-DP)",
                "Ошибка Код 43 / Код 31 (AM5 / AM4)",
                "Не работает разгон / SPPT / кулер",
                "Проблемы с FSR 4 / античитом",
                "Звук по Mini-DP / HDMI (1002:AB38)",
                "Зависание / вылет в игре",
                "Другое"
            });
            _cmbCategory.SelectedIndex = 0;

            var lblTg = new Label { Text = "ВАШ TELEGRAM (НЕОБЯЗАТЕЛЬНО)", Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(14, 82), AutoSize = true };
            var tgBox = new SharpPanel { Location = new Point(14, 104), Size = new Size(277, 30), BackColor = Theme.BgInput };
            _txtContact = new TextBox
            {
                Location    = new Point(8, 6),
                Size        = new Size(261, 20),
                BackColor   = Theme.BgInput,
                ForeColor   = Theme.TextPrimary,
                BorderStyle = BorderStyle.None,
                Font        = Theme.FontBody,
                Text        = ""
            };
            tgBox.Controls.Add(_txtContact);
            var lblTgHint = new Label { Text = "Например: @username — чтобы мы могли ответить", Font = Theme.FontSmall, ForeColor = Theme.TextMuted, Location = new Point(14, 138), Size = new Size(277, 18) };

            var sep1 = new Panel { Location = new Point(14, 168), Size = new Size(277, 1), BackColor = Theme.Divider };
            var lblInc = new Label { Text = "СОСТАВ ДИАГНОСТИКИ", Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(14, 182), AutoSize = true };

            _togIncInstallLog = AddToggleRow(cardLeft, "Приложить лог установки", 214, true);
            _togIncEvents     = AddToggleRow(cardLeft, "Ошибки Windows (4101 / 1000)", 254, true);

            var sep2 = new Panel { Location = new Point(14, 296), Size = new Size(277, 1), BackColor = Theme.Divider };
            var lblPriv = new Label
            {
                Text      = "КОНФИДЕНЦИАЛЬНОСТЬ:\r\n\r\nОтправляется только текстовый отчёт (.txt): версия драйвера, железо, ветка реестра BC-160 и ошибки дисплея.\r\n\r\nИмя пользователя Windows автоматически заменяется на <USER>. Личные файлы не собираются.",
                Font      = Theme.FontSmall,
                ForeColor = Theme.TextSecondary,
                Location  = new Point(14, 312),
                Size      = new Size(277, 190)
            };

            cardLeft.Controls.AddRange(new Control[] { lblCat, _cmbCategory, lblTg, tgBox, lblTgHint, sep1, lblInc, sep2, lblPriv });

            // Right column: Problem description + Preview + Buttons (340 + 618 = 958)
            var cardRight = new SharpPanel { Location = new Point(340, 18), Size = new Size(618, 542) };

            var lblDesc = new Label { Text = "ОПИСАНИЕ ПРОБЛЕМЫ (ПЛАТА / ИГРА / ЧТО СЛУЧИЛОСЬ)", Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(20, 14), AutoSize = true };
            var descBox = new SharpPanel { Location = new Point(20, 36), Size = new Size(578, 108), BackColor = Theme.BgInput };
            _txtProblemDesc = new TextBox
            {
                Location    = new Point(10, 8),
                Size        = new Size(558, 92),
                Multiline   = true,
                ScrollBars  = ScrollBars.Vertical,
                BackColor   = Theme.BgInput,
                ForeColor   = Theme.TextPrimary,
                BorderStyle = BorderStyle.None,
                Font        = Theme.FontBody
            };
            ApplyDarkTheme(_txtProblemDesc);
            descBox.Controls.Add(_txtProblemDesc);

            var lblPrev = new Label { Text = "ПРЕДПРОСМОТР ОТЧЁТА (.TXT)", Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(20, 158), AutoSize = true };
            var prevBox = new SharpPanel { Location = new Point(20, 180), Size = new Size(578, 248), BackColor = Theme.BgInput };
            _txtLogPreview = new TextBox
            {
                Location    = new Point(10, 8),
                Size        = new Size(558, 232),
                Multiline   = true,
                ReadOnly    = true,
                ScrollBars  = ScrollBars.Vertical,
                BackColor   = Theme.BgInput,
                ForeColor   = Color.FromArgb(195, 195, 195),
                BorderStyle = BorderStyle.None,
                Font        = Theme.FontMono,
                Text        = "Нажмите «СОБРАТЬ И ОТПРАВИТЬ ЛОГ» для автоматического сбора и отправки в поддержку,\r\nили «ПРЕДПРОСМОТР», чтобы сначала просмотреть содержимое файла."
            };
            ApplyDarkTheme(_txtLogPreview);
            prevBox.Controls.Add(_txtLogPreview);

            _lblSendStatus = new Label
            {
                Text      = "Готов к сбору диагностики.",
                Font      = Theme.FontMono,
                ForeColor = Theme.TextSecondary,
                Location  = new Point(20, 440),
                Size      = new Size(578, 22)
            };

            _btnSendLog = new FlatButton { Text = "СОБРАТЬ И ОТПРАВИТЬ ЛОГ", IsPrimary = true, Location = new Point(20, 480), Size = new Size(255, 36) };
            _btnSendLog.Click += async (s, e) => await RunSendLogAsync(upload: true);

            _btnBuildPreview = new FlatButton { Text = "ПРЕДПРОСМОТР", IsPrimary = false, Location = new Point(287, 480), Size = new Size(148, 36) };
            _btnBuildPreview.Click += async (s, e) => await RunSendLogAsync(upload: false, saveOnly: false);

            _btnSaveLog = new FlatButton { Text = "СОХРАНИТЬ .TXT", IsPrimary = false, Location = new Point(447, 480), Size = new Size(151, 36) };
            _btnSaveLog.Click += async (s, e) => await RunSendLogAsync(upload: false, saveOnly: true);

            cardRight.Controls.AddRange(new Control[] { lblDesc, descBox, lblPrev, prevBox, _lblSendStatus, _btnSendLog, _btnBuildPreview, _btnSaveLog });

            _pageSendLog.Controls.Add(cardLeft);
            _pageSendLog.Controls.Add(cardRight);
            Controls.Add(_pageSendLog);
        }

        private async Task RunSendLogAsync(bool upload, bool saveOnly = false)
        {
            if (_isBusy) return;
            _isBusy = true;
            _btnSendLog.Enabled = false;
            _btnBuildPreview.Enabled = false;
            _btnSaveLog.Enabled = false;

            string cat  = _cmbCategory.SelectedItem != null ? _cmbCategory.SelectedItem.ToString() : "Другое";
            string tg   = _txtContact.Text.Trim();
            string desc = _txtProblemDesc.Text.Trim();
            bool incInst = _togIncInstallLog.Checked;
            bool incEvt  = _togIncEvents.Checked;

            try
            {
                _lblSendStatus.ForeColor = Theme.TextSecondary;
                _lblSendStatus.Text = "Сбор диагностики системы (может занять 10-30 сек)...";

                string report = await Task.Run(() => Engine.BuildDiagnosticReport(cat, tg, desc, incInst, incEvt));
                _lastBuiltLogText = report;
                _txtLogPreview.Text = report;

                string logDir = Path.Combine(Engine.CustomRoot, "Logs");
                Directory.CreateDirectory(logDir);
                string fileName = "BC160_Report_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt";
                string filePath = Path.Combine(logDir, fileName);
                File.WriteAllText(filePath, report, new UTF8Encoding(true));

                if (!upload)
                {
                    if (saveOnly)
                    {
                        string deskPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), fileName);
                        try { File.Copy(filePath, deskPath, true); filePath = deskPath; } catch { }
                        _lblSendStatus.ForeColor = Theme.OkGreen;
                        _lblSendStatus.Text = "[OK] Сохранено: " + filePath;
                        Process.Start("explorer.exe", "/select,\"" + filePath + "\"");
                    }
                    else
                    {
                        _lblSendStatus.ForeColor = Theme.OkGreen;
                        _lblSendStatus.Text = string.Format("[OK] Предпросмотр готов ({0:N1} КБ). Можно нажать «СОБРАТЬ И ОТПРАВИТЬ ЛОГ».", report.Length / 1024.0);
                    }
                    return;
                }

                // Resolve relay URLs from remote manifest (always fresh)
                if (_remote == null || _remote.LogUploadUrls == null || _remote.LogUploadUrls.Count == 0)
                    _remote = await Task.Run(() => Engine.FetchManifest(_local ?? Engine.CollectLocalStatus()));

                var relayUrls = (_remote != null && _remote.LogUploadUrls != null) ? _remote.LogUploadUrls : new List<string>();
                if (relayUrls.Count == 0)
                {
                    string deskPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), fileName);
                    try { File.Copy(filePath, deskPath, true); filePath = deskPath; } catch { }
                    _lblSendStatus.ForeColor = Theme.WarnAmber;
                    _lblSendStatus.Text = "Сервер приёма логов ещё не подключён. Отчёт сохранён на Рабочий стол.";
                    Process.Start("explorer.exe", "/select,\"" + filePath + "\"");
                    MessageBox.Show(
                        "Диагностический отчёт собран и сохранён:\n" + filePath + "\n\nОнлайн-приём логов пока не настроен автором — отправьте этот .txt файл в Telegram @Ex1zeQuat.",
                        "Отчёт сохранён", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                _lblSendStatus.Text = "Отправка отчёта в поддержку...";
                await Task.Run(() => Engine.UploadLogToRelay(relayUrls, cat, tg, desc, filePath));

                _lblSendStatus.ForeColor = Theme.OkGreen;
                _lblSendStatus.Text = "[OK] Отчёт успешно отправлен! Копия сохранена в " + filePath;
                _tray.ShowBalloonTip(4000, "Лог BC-160 отправлен", "Диагностический отчёт успешно доставлен в поддержку.", ToolTipIcon.Info);
                MessageBox.Show(
                    "Диагностический отчёт успешно отправлен!\n\nЛокальная копия сохранена:\n" + filePath,
                    "Отправлено", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _lblSendStatus.ForeColor = Theme.AmdRed;
                _lblSendStatus.Text = "Ошибка отправки: " + ex.Message;
                MessageBox.Show("Не удалось отправить лог:\n" + ex.Message, "Ошибка отправки", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _isBusy = false;
                _btnSendLog.Enabled = true;
                _btnBuildPreview.Enabled = true;
                _btnSaveLog.Enabled = true;
            }
        }

        // =====================================================================
        // State Refresh & Actions
        // =====================================================================
        private string GetTargetInstallDir()
        {
            string pref = Engine.GetStringPref("InstallTargetDir", "");
            if (!string.IsNullOrWhiteSpace(pref)) return pref;
            if (_local != null && !string.IsNullOrWhiteSpace(_local.InstallDir) && Directory.Exists(_local.InstallDir)) return _local.InstallDir;
            return @"C:\BC160_Driver";
        }

        private void RefreshLocalState()
        {
            _local = Engine.CollectLocalStatus();
            if (_txtInstallDir != null) _txtInstallDir.Text = GetTargetInstallDir();

            _kvConfigPanel.Controls.Clear();
            AddKvRow(_kvConfigPanel, "Версия пакета", "v" + _local.PackageVersion, 0);
            AddKvRow(_kvConfigPanel, "Редакция", _local.Edition, 1);
            AddKvRow(_kvConfigPanel, "Ядро WHQL", _local.KernelLabel, 2);
            AddKvRow(_kvConfigPanel, "Стек UMD", _local.UmdVersion, 3);
            AddKvRow(_kvConfigPanel, "Режим FSR 4", _local.Fsr4Mode, 4, _local.Fsr4Mode.Contains("FSR 4") ? Theme.OkGreen : Theme.TextPrimary);
            AddKvRow(_kvConfigPanel, "Ключ адаптера", string.IsNullOrEmpty(_local.BcKeyIndex) ? "Не найден" : ("BC-160 [" + _local.BcKeyIndex + "]"), 5);
            AddKvRow(_kvConfigPanel, "SPPT профиль", _local.SpptBytes >= 1000 ? ("Активен (" + _local.SpptBytes + " Б)") : "Сток VBIOS", 6);
            AddKvRow(_kvConfigPanel, "Mini-DP фикс", _local.DceVm == 1 ? "DCE VM = 1 (OK)" : "Выкл", 7, _local.DceVm == 1 ? Theme.OkGreen : Theme.WarnAmber);

            var sb = new StringBuilder();
            sb.AppendLine("  Видеокарта       : " + _local.DriverDesc);
            sb.AppendLine("  Ключ реестра     : HKLM\\" + _local.BcKeyPath);
            sb.AppendLine("  Версия WHQL KMD  : " + _local.DriverVer + " (" + _local.KernelLabel + ")");
            sb.AppendLine("  INF пакет        : " + _local.InfPath);
            sb.AppendLine("  DriverStore      : " + _local.DriverStoreDir);
            sb.AppendLine("  Версия пакета    : v" + _local.PackageVersion + " (" + _local.Edition + ")");
            sb.AppendLine("  Стек UMD         : " + _local.UmdVersion);
            sb.AppendLine("  Режим FSR 4      : " + _local.Fsr4Mode);
            sb.AppendLine("  OD8 Tuning Bridge: " + (_local.IsNative26 ? "Нативный WHQL ADL 7.25.10.1590 (мост не нужен)" : (_local.HasOd8Bridge ? "Активен (CNext\\atiadlxx_od8.dll)" : "Отключён")));
            sb.AppendLine("  SPPT таблица     : " + (_local.SpptBytes >= 1000 ? (_local.SpptBytes + " байт (активна)") : "Отсутствует (сток VBIOS)"));
            sb.AppendLine("  DCE VM / BACO    : KMD_EnableDceVmSupport=" + (_local.DceVm >= 0 ? _local.DceVm.ToString() : "-") + " | BACO=" + (_local.BacoSupport >= 0 ? _local.BacoSupport.ToString() : "-") + " | GfxOff=" + (_local.GfxOffControl >= 0 ? _local.GfxOffControl.ToString() : "-") + " | BackStore=" + (_local.BackingStore >= 0 ? _local.BackingStore.ToString() : "-") + " | KMD_Tdr=" + (_local.KmdTdrDelay >= 0 ? _local.KmdTdrDelay.ToString() : "-"));
            if (!string.IsNullOrEmpty(_local.LegacyNvidia))
                sb.AppendLine("  [!] NVIDIA <470  : " + _local.LegacyNvidia + " (Tesla/Fermi < 470.00 — ограниченная поддержка Hybrid Mode!)");
            sb.AppendLine("  DisableWorkst.   : " + (_local.DisableWs >= 0 ? _local.DisableWs.ToString() : "(не задан)"));
            sb.AppendLine("  Звук Mini-DP     : " + _local.DpAudioStatus);
            sb.AppendLine("  Меню ПКМ стола   : " + (Engine.IsDesktopMenuEnabled() ? "Включено (AMD BC-160 Software)" : "Отключено"));
            sb.AppendLine("  Папка бэкапов    : " + Engine.GetBackupsRoot() + " (лимит: " + (Engine.GetMaxBackups() == 0 ? "без ограничений" : Engine.GetMaxBackups() + " шт.") + ")");
            sb.AppendLine("  Автозапуск трея  : " + (Engine.IsAutostartEnabled() ? "Включён (Task Scheduler, без UAC)" : "Отключён"));
            sb.AppendLine("  7-Zip            : " + (Engine.Find7zExe() ?? "Не найден (для .7z архивов рекомендуется 7-Zip)"));
            _txtSysInfo.Text = sb.ToString();
            SyncToolStates();
        }

        private void RefreshBackupList()
        {
            _lvBackups.BeginUpdate();
            _lvBackups.Items.Clear();
            foreach (var b in Engine.ListBackups())
            {
                var it = new ListViewItem(b.CreatedAt);
                it.SubItems.Add(b.Label);
                it.SubItems.Add(b.DriverVer);
                it.SubItems.Add(b.UmdVersion + " / " + b.Fsr4Mode);
                it.SubItems.Add(b.SpptBytes >= 1000 ? (b.SpptBytes + " Б") : "Нет");
                it.SubItems.Add(string.Format("{0:N1} МБ", b.TotalBytes / (1024.0 * 1024.0)));
                it.Tag = b;
                _lvBackups.Items.Add(it);
            }
            _lvBackups.EndUpdate();
        }

        private void AppendBackupLog(string line)
        {
            if (InvokeRequired) { Invoke(new Action<string>(AppendBackupLog), line); return; }
            _txtBackupLog.AppendText("\r\n[" + DateTime.Now.ToString("HH:mm:ss") + "] " + line);
        }

        private async Task CheckForUpdatesAsync(bool fromBackground)
        {
            if (_isBusy) return;
            _local = Engine.CollectLocalStatus();
            if (!fromBackground)
            {
                _lblUpdBannerTitle.Text = "Проверка обновлений...";
                _lblUpdProgress.Text = "Запрос update_manifest.json с GitHub...";
            }

            var manifest = await Task.Run(() => Engine.FetchManifest(_local));
            _remote = manifest;

            if (!string.IsNullOrEmpty(manifest.ErrorMessage))
            {
                if (!fromBackground)
                {
                    _cardUpdate.LeftAccent = Theme.WarnAmber;
                    _cardUpdate.Invalidate();
                    _lblUpdBannerTitle.Text = "Не удалось проверить обновления";
                    _lblUpdBannerSub.Text = manifest.ErrorMessage;
                    _lblUpdProgress.Text = "Проверьте подключение к интернету.";
                }
                return;
            }

            bool hasNew = Engine.CompareVersions(manifest.LatestVersion, _local.PackageVersion) > 0;
            string sizeStr = manifest.ExpectedSize > 0
                ? (manifest.ExpectedSize >= 1048576 ? string.Format("{0:N1} МБ", manifest.ExpectedSize / 1048576.0) : string.Format("{0:N0} КБ", manifest.ExpectedSize / 1024.0))
                : "неизвестно";
            string kindStr = manifest.ForceCleanInstall
                ? "КРУПНЫЙ РЕЛИЗ — ЧИСТАЯ ПЕРЕУСТАНОВКА (.7z)"
                : (manifest.IsDelta ? "Хотфикс (.zip)" : "Полный пакет (.7z)");

            _txtChangelog.Text = (manifest.ChangelogRu ?? "").Replace("\\r\\n", "\n").Replace("\\n", "\n").Replace("\r\n", "\n").Replace("\n", "\r\n");

            if (hasNew)
            {
                _cardUpdate.LeftAccent = Theme.AmdRed;
                _cardUpdate.Invalidate();
                _lblUpdBannerTitle.Text = (manifest.ForceCleanInstall ? "[КРУПНЫЙ РЕЛИЗ] " : "") + "Доступно обновление v" + manifest.LatestVersion;
                _lblUpdBannerSub.Text = string.Format("v{0} -> v{1}  |  {2} ({3})  |  {4}",
                    _local.PackageVersion, manifest.LatestVersion, kindStr, sizeStr, manifest.KmdVersions);
                _btnPrimaryAction.Text = manifest.ForceCleanInstall
                    ? ("ЧИСТАЯ ПЕРЕУСТАНОВКА v" + manifest.LatestVersion)
                    : ("СКАЧАТЬ И УСТАНОВИТЬ v" + manifest.LatestVersion);
                _lblUpdProgress.Text = manifest.ForceCleanInstall
                    ? "Крупный релиз: старый драйвер удалится подчистую (бэкап создастся)."
                    : (manifest.IsDelta
                        ? "Хотфикс: обновит только изменённые файлы без переустановки драйвера."
                        : "Готово к загрузке (установка только по вашему нажатию).");
                _tray.Icon = _icoUpdate;
                _tray.Text = "BC-160: доступно обновление v" + manifest.LatestVersion;

                if (Engine.GetBoolPref("WinNotify", true) && _lastNotifiedVer != manifest.LatestVersion)
                {
                    _lastNotifiedVer = manifest.LatestVersion;
                    _tray.ShowBalloonTip(7000,
                        (manifest.ForceCleanInstall ? "Крупное обновление AMD BC-160 v" : "Доступно обновление AMD BC-160 v") + manifest.LatestVersion,
                        kindStr + " (" + sizeStr + "). Нажмите на уведомление, чтобы посмотреть изменения и обновить.",
                        manifest.ForceCleanInstall ? ToolTipIcon.Warning : ToolTipIcon.Info);
                }
            }
            else
            {
                _cardUpdate.LeftAccent = Theme.OkGreen;
                _cardUpdate.Invalidate();
                _lblUpdBannerTitle.Text = "Установлена актуальная версия (v" + _local.PackageVersion + ")";
                _lblUpdBannerSub.Text = string.Format("Последний релиз на GitHub: v{0}  |  UMD {1}  |  {2}",
                    manifest.LatestVersion, manifest.UmdVersion, manifest.KmdVersions);
                _btnPrimaryAction.Text = "ПЕРЕУСТАНОВИТЬ / СКАЧАТЬ v" + manifest.LatestVersion;
                _lblUpdProgress.Text = "Обновлений не требуется.";
                _tray.Icon = _icoIdle;
                _tray.Text = "AMD BC-160 Updater (v" + _local.PackageVersion + ")";
            }
        }

        private async Task OnPrimaryUpdateClickAsync()
        {
            if (_isBusy) return;
            if (_remote == null || string.IsNullOrEmpty(_remote.DownloadUrl))
            {
                await CheckForUpdatesAsync(false);
                return;
            }
            // Refresh manifest right before download so ExpectedSha256 is never stale
            var fresh = await Task.Run(() => Engine.FetchManifest(_local));
            if (fresh != null && string.IsNullOrEmpty(fresh.ErrorMessage) && !string.IsNullOrEmpty(fresh.DownloadUrl))
                _remote = fresh;

            if (_remote.RequiresOffline || _remote.ForceCleanInstall)
            {
                string szTxt = _remote.ExpectedSize > 0 ? string.Format("{0:N1} МБ", _remote.ExpectedSize / 1048576.0) : "";
                string msg = _remote.ForceCleanInstall
                    ? ("ВНИМАНИЕ: v" + _remote.LatestVersion + " — КРУПНЫЙ РЕЛИЗ (полное изменение драйвера, " + szTxt + ").\n\n" +
                       "Что произойдёт:\n" +
                       "• Создастся автоматический бэкап текущей версии.\n" +
                       "• Полный пакет (.7z) распакуется в чистую папку (старый пакет " + (_remote.WipeOldPackage ? "будет удалён" : "сохранится") + ").\n" +
                       "• Откроется новый установщик с ЗАБЛОКИРОВАННОЙ чистой переустановкой (Clean Install): старые драйверы AMD и кэш шейдеров будут удалены подчистую.\n" +
                       (!_remote.PreserveSppt ? "• Профиль SPPT будет сброшен на Safe Stock 1570 МГц.\n" : "") +
                       "\nПеред запуском установки рекомендуется отключить интернет. Начать загрузку?")
                    : ("Будет скачан архив обновления v" + _remote.LatestVersion + " (" + szTxt + ").\n\n" +
                       "Перед запуском установщика создастся автоматическая точка восстановления (бэкап), после чего откроется установщик — перед нажатием «УСТАНОВИТЬ» отключите интернет, чтобы Windows Update не перебил драйвер.\n\nНачать загрузку?");
                var ask = MessageBox.Show(msg,
                    _remote.ForceCleanInstall ? "AMD BC-160 — Крупный релиз (чистая переустановка)" : "AMD BC-160 — Подтверждение обновления",
                    MessageBoxButtons.YesNo, _remote.ForceCleanInstall ? MessageBoxIcon.Warning : MessageBoxIcon.Question);
                if (ask != DialogResult.Yes) return;
            }

            string targetDir = GetTargetInstallDir();
            // For full/major archives download directly onto targetDir's drive (prevents running out of space on C:!)
            string dlDir = _remote.IsDelta
                ? Path.Combine(Engine.CustomRoot, "Updates", "v" + _remote.LatestVersion)
                : Path.Combine(targetDir, "_bc160_dl_v" + _remote.LatestVersion);
            try { Directory.CreateDirectory(dlDir); }
            catch (Exception dex)
            {
                MessageBox.Show("Не удалось создать папку загрузки:\n" + dlDir + "\n" + dex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!_remote.IsDelta && _remote.ExpectedSize > 0)
            {
                try
                {
                    var di = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(dlDir)));
                    long needBytes = Math.Max((long)(_remote.ExpectedSize * 3.5), 2500L * 1024 * 1024);
                    if (di.IsReady && di.AvailableFreeSpace < needBytes)
                    {
                        MessageBox.Show(
                            string.Format("Недостаточно места на диске {0}\nСвободно: {1:N1} ГБ | Нужно: ~{2:N1} ГБ (архив + распаковка).\n\nВыберите другой диск в «ПАПКА УСТАНОВКИ ПАКЕТА».",
                                di.Name, di.AvailableFreeSpace / 1073741824.0, needBytes / 1073741824.0),
                            "Недостаточно места", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }
                catch { }
            }

            _isBusy = true;
            _dlCts = new CancellationTokenSource();
            _btnPrimaryAction.Enabled = false;
            _btnCheckNow.Text = "ОТМЕНИТЬ";
            _pbDownload.Value = 0;

            string fileName = Path.GetFileName(new Uri(_remote.DownloadUrl).LocalPath);
            string dstFile = Path.Combine(dlDir, fileName);

            try
            {
                // Step 1: Auto-Backup (always forced ON for major breaking releases!)
                if (_togAutoBackup.Checked || _remote.ForceCleanInstall)
                {
                    _lblUpdProgress.Text = "Создание автоматической точки восстановления...";
                    await Task.Run(() => Engine.CreateBackup("Авто-бэкап перед v" + _remote.LatestVersion, AppendBackupLog));
                    RefreshBackupList();
                }

                // Step 2: Stream download with live MB/s & ETA
                await Task.Run(() => DownloadFileWithProgress(_remote.DownloadUrl, dstFile, _dlCts.Token));

                // Step 3: SHA-256 verification
                if (!string.IsNullOrEmpty(_remote.ExpectedSha256))
                {
                    _lblUpdProgress.Text = "Проверка контрольной суммы SHA-256...";
                    string actual = await Task.Run(() => Engine.ComputeSha256(dstFile));
                    if (!string.Equals(actual, _remote.ExpectedSha256.Trim(), StringComparison.OrdinalIgnoreCase))
                        throw new Exception("Контрольная сумма SHA-256 не совпала! Файл повреждён.\nОжидалось: " + _remote.ExpectedSha256 + "\nПолучено: " + actual);
                }

                // Step 4: Extract & apply or launch installer (clean isolated subfolder for full/major releases!)
                if (dstFile.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    string extractDir = Path.Combine(dlDir, "Extracted");
                    if (Directory.Exists(extractDir)) try { Directory.Delete(extractDir, true); } catch { }
                    Directory.CreateDirectory(extractDir);
                    _lblUpdProgress.Text = "Распаковка обновления...";
                    await Task.Run(() => ZipFile.ExtractToDirectory(dstFile, extractDir));
                    ApplyOrLaunchExtracted(extractDir, isDelta: _remote.IsDelta, remote: _remote);
                    try { File.Delete(dstFile); } catch { }
                    try { Directory.Delete(extractDir, true); } catch { }
                }
                else
                {
                    string sz = Engine.Find7zExe();
                    if (sz != null)
                    {
                        string cleanExtractDir = Path.Combine(targetDir, "BC160_v" + _remote.LatestVersion);
                        if (Directory.Exists(cleanExtractDir))
                        {
                            try { Directory.Delete(cleanExtractDir, true); } catch { }
                        }
                        Directory.CreateDirectory(cleanExtractDir);
                        _lblUpdProgress.Text = "Распаковка пакета в " + cleanExtractDir + "...";
                        int rc = await Task.Run(() => Engine.RunHidden(sz, "x \"" + dstFile + "\" -o\"" + cleanExtractDir + "\" -y", 300000));
                        if (rc != 0) throw new Exception("7-Zip вернул ошибку (код " + rc + "). Архив сохранён в: " + dstFile);
                        try { File.Delete(dstFile); } catch { }
                        try { Directory.Delete(dlDir, true); } catch { }
                        ApplyOrLaunchExtracted(cleanExtractDir, isDelta: false, remote: _remote);
                    }
                    else
                    {
                        _lblUpdProgress.Text = "Архив скачан (7-Zip не найден). Открываю папку...";
                        Process.Start("explorer.exe", "/select,\"" + dstFile + "\"");
                    }
                }
                _pbDownload.Value = 100;
            }
            catch (OperationCanceledException)
            {
                _lblUpdProgress.Text = "Загрузка отменена пользователем.";
                try { if (File.Exists(dstFile)) File.Delete(dstFile); } catch { }
            }
            catch (Exception ex)
            {
                _lblUpdProgress.Text = "Ошибка: " + ex.Message;
                MessageBox.Show(ex.Message, "Ошибка обновления BC-160", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _isBusy = false;
                _btnPrimaryAction.Enabled = true;
                _btnCheckNow.Text = "ПРОВЕРИТЬ СЕЙЧАС";
                if (_dlCts != null) { _dlCts.Dispose(); _dlCts = null; }
            }
        }

        private void DownloadFileWithProgress(string url, string dstFile, CancellationToken ct)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "BC160-Updater/3.0";
            req.AllowAutoRedirect = true;

            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var rs = resp.GetResponseStream())
            using (var fs = File.Create(dstFile))
            {
                long total = resp.ContentLength > 0 ? resp.ContentLength : (_remote != null ? _remote.ExpectedSize : 0);
                var buf = new byte[256 * 1024];
                long got = 0;
                var sw = Stopwatch.StartNew();
                long lastUiMs = 0;
                int read;
                while ((read = rs.Read(buf, 0, buf.Length)) > 0)
                {
                    ct.ThrowIfCancellationRequested();
                    fs.Write(buf, 0, read);
                    got += read;
                    if (sw.ElapsedMilliseconds - lastUiMs >= 250 || (total > 0 && got >= total))
                    {
                        lastUiMs = sw.ElapsedMilliseconds;
                        double sec = Math.Max(sw.Elapsed.TotalSeconds, 0.05);
                        double mbps = (got / 1048576.0) / sec;
                        int pct = total > 0 ? (int)Math.Min(100, (got * 100) / total) : 0;
                        string eta = (total > 0 && mbps > 0.01) ? string.Format("~{0:N0} сек", ((total - got) / 1048576.0) / mbps) : "...";
                        string status = string.Format("Загрузка: {0:N1} / {1:N1} МБ  |  {2:N2} МБ/с ({3:N0} Мбит/с)  |  Осталось {4}",
                            got / 1048576.0, total / 1048576.0, mbps, mbps * 8.0, eta);
                        Invoke(new Action(() => { _pbDownload.Value = pct; _lblUpdProgress.Text = status; }));
                    }
                }
            }
        }

        private static void SafeFileOverwrite(string src, string dst)
        {
            string dir = Path.GetDirectoryName(dst);
            string nm  = Path.GetFileName(dst);
            Directory.CreateDirectory(dir);
            try { foreach (var old in Directory.GetFiles(dir, nm + ".old_*")) try { File.Delete(old); } catch { } } catch { }
            try
            {
                File.Copy(src, dst, true);
            }
            catch
            {
                string oldPath = dst + ".old_" + Environment.TickCount;
                try { if (File.Exists(dst)) File.Move(dst, oldPath); } catch { }
                File.Copy(src, dst, true);
            }
        }

        private static bool IsSafeOldPackageDir(string candidate, string newExtractDir)
        {
            if (string.IsNullOrWhiteSpace(candidate) || !Directory.Exists(candidate)) return false;
            try
            {
                string fullOld = Path.GetFullPath(candidate).TrimEnd('\\');
                string fullNew = Path.GetFullPath(newExtractDir).TrimEnd('\\');
                string root    = Path.GetPathRoot(fullOld).TrimEnd('\\');
                if (string.Equals(fullOld, root, StringComparison.OrdinalIgnoreCase)) return false;
                if (string.Equals(fullOld, fullNew, StringComparison.OrdinalIgnoreCase)) return false;
                if (fullNew.StartsWith(fullOld + "\\", StringComparison.OrdinalIgnoreCase)) return false;
                if (fullOld.StartsWith(fullNew + "\\", StringComparison.OrdinalIgnoreCase)) return false;
                return File.Exists(Path.Combine(fullOld, "BC160_Installer.exe"))
                    && File.Exists(Path.Combine(fullOld, @"Data\Install_BC160_WHQL_v3.0.ps1"));
            }
            catch { return false; }
        }

        private void ApplyOrLaunchExtracted(string extractDir, bool isDelta, RemoteManifest remote)
        {
            // 1) Delta / Hotfix patch: apply cleanly inside BC160_Updater
            string destPackDir = Engine.IsValidPackDir(_local.InstallDir)
                ? _local.InstallDir
                : GetTargetInstallDir();
            if (isDelta && Engine.IsValidPackDir(destPackDir))
            {
                bool updaterSelfUpdated = false;
                foreach (var f in Directory.GetFiles(extractDir, "*", SearchOption.AllDirectories))
                {
                    string rel = f.Substring(extractDir.Length).TrimStart('\\');
                    string dst = Path.Combine(destPackDir, rel);
                    try { SafeFileOverwrite(f, dst); } catch { }

                    string fn = Path.GetFileName(f);
                    if (fn.Equals("BC160_FSR4_Tray.exe", StringComparison.OrdinalIgnoreCase) && File.Exists(Path.Combine(Engine.CustomRoot, fn)))
                        try { SafeFileOverwrite(f, Path.Combine(Engine.CustomRoot, fn)); } catch { }
                    else if (fn.Equals("BC160_Updater.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        updaterSelfUpdated = true;
                        try { SafeFileOverwrite(f, Path.Combine(Engine.CustomRoot, fn)); } catch { }
                    }
                    else if (fn.Equals("Collect_BC160_Diagnostics.ps1", StringComparison.OrdinalIgnoreCase) || fn.Equals("Install_BC160_WHQL_v3.0.ps1", StringComparison.OrdinalIgnoreCase))
                        try { SafeFileOverwrite(f, Path.Combine(Engine.CustomRoot, fn)); } catch { }
                }

                string ps1 = Path.Combine(destPackDir, @"Data\Install_BC160_WHQL_v3.0.ps1");
                if (File.Exists(ps1))
                {
                    _lblUpdProgress.Text = "Установка обновления v" + _remote.LatestVersion + "...";
                    Application.DoEvents();
                    var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"" + ps1 + "\" -Lang ru -GuiAction ApplyHotfix")
                    {
                        WorkingDirectory = destPackDir,
                        UseShellExecute  = false,
                        CreateNoWindow   = true,
                        WindowStyle      = ProcessWindowStyle.Hidden
                    };
                    using (var p = Process.Start(psi))
                    {
                        if (p != null) p.WaitForExit(120000);
                    }
                }

                RefreshLocalState();
                _pbDownload.Value = 100;
                _lblUpdProgress.Text = updaterSelfUpdated
                    ? ("Обновление v" + _remote.LatestVersion + " установлено. Перезапустите апдейтер для нового интерфейса.")
                    : ("Обновление v" + _remote.LatestVersion + " установлено.");
                if (_remote != null && Engine.CompareVersions(_remote.LatestVersion, _local.PackageVersion) <= 0)
                {
                    _cardUpdate.LeftAccent = Theme.OkGreen;
                    _lblUpdBannerTitle.Text = "Установлена актуальная версия (v" + _local.PackageVersion + ")";
                    _lblUpdBannerSub.Text = string.Format("Последний релиз на GitHub: v{0}  |  UMD {1}  |  {2}",
                        _remote.LatestVersion, _remote.UmdVersion, _remote.KmdVersions);
                    _btnPrimaryAction.Text = "ПЕРЕУСТАНОВИТЬ / СКАЧАТЬ v" + _remote.LatestVersion;
                    _tray.Icon = _icoIdle;
                    _tray.Text = "AMD BC-160 Updater (v" + _local.PackageVersion + ")";
                    _cardUpdate.Invalidate();
                }
                _tray.ShowBalloonTip(3500, "Обновление v" + _remote.LatestVersion + " установлено",
                    "Компоненты и настройки драйвера BC-160 обновлены.", ToolTipIcon.Info);
                return;
            }

            // 2) Full / Major package: launch NEW BC160_Installer.exe with explicit flags from manifest
            var guis = Directory.GetFiles(extractDir, "BC160_Installer.exe", SearchOption.AllDirectories);
            if (guis.Length > 0)
            {
                string instExe = guis[0];
                string newPackRoot = Path.GetDirectoryName(instExe);
                var cliArgs = new List<string> { "--from-updater" };
                if (remote != null && remote.ForceCleanInstall) cliArgs.Add("--force-clean-install");
                if (remote != null && !remote.PreserveSppt) cliArgs.Add("--reset-sppt");
                _lblUpdProgress.Text = "Запуск установщика " + Path.GetFileName(instExe) + (cliArgs.Contains("--force-clean-install") ? " (ЧИСТАЯ ПЕРЕУСТАНОВКА)" : "") + "...";
                Process.Start(new ProcessStartInfo(instExe)
                {
                    Arguments        = string.Join(" ", cliArgs.ToArray()),
                    WorkingDirectory = newPackRoot,
                    UseShellExecute  = true,
                    Verb             = "runas"
                });

                // Optionally wipe old previous extracted package folder ONLY after new installer started safely
                if (remote != null && remote.WipeOldPackage && IsSafeOldPackageDir(_local.InstallDir, extractDir))
                {
                    try { Directory.Delete(_local.InstallDir, true); } catch { }
                }
                return;
            }
            var bats = Directory.GetFiles(extractDir, "Install_BC160*.bat", SearchOption.AllDirectories);
            if (bats.Length > 0)
            {
                _lblUpdProgress.Text = "Готово! Запускаю установщик " + Path.GetFileName(bats[0]) + "...";
                Process.Start(new ProcessStartInfo(bats[0])
                {
                    WorkingDirectory = Path.GetDirectoryName(bats[0]),
                    UseShellExecute = true,
                    Verb = "runas"
                });
                return;
            }
            _lblUpdProgress.Text = "Распаковано в " + extractDir;
            Process.Start("explorer.exe", extractDir);
        }

        private async Task RunCreateBackupAsync(string label)
        {
            if (_isBusy) return;
            _isBusy = true;
            _btnCreateBackup.Enabled = false;
            _btnRestoreBackup.Enabled = false;
            try
            {
                await Task.Run(() => Engine.CreateBackup(label, AppendBackupLog));
                RefreshBackupList();
                _tray.ShowBalloonTip(3500, "Точка восстановления создана", "Резервная копия BC-160 сохранена в " + Engine.GetBackupsRoot(), ToolTipIcon.Info);
            }
            catch (Exception ex)
            {
                AppendBackupLog("[ОШИБКА] " + ex.Message);
                MessageBox.Show(ex.Message, "Ошибка создания бэкапа", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _isBusy = false;
                _btnCreateBackup.Enabled = true;
                _btnRestoreBackup.Enabled = true;
            }
        }

        private async Task RunRestoreSelectedAsync()
        {
            if (_isBusy) return;
            if (_lvBackups.SelectedItems.Count == 0)
            {
                MessageBox.Show("Выберите точку восстановления в списке.", "Откат BC-160", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var meta = _lvBackups.SelectedItems[0].Tag as BackupMeta;
            if (meta == null) return;

            var ask = MessageBox.Show(
                "Откатить драйвер BC-160 к точке:\n\n" +
                meta.CreatedAt + " — " + meta.Label + "\n" +
                "Ядро: " + meta.DriverVer + " | UMD: " + meta.UmdVersion + " | FSR 4: " + meta.Fsr4Mode + "\n\n" +
                "Будут восстановлены реестр BC-160 (SPPT, UMD, DCEVM), файлы UMD, OD8 Bridge и системные ADL. После отката потребуется перезагрузка ПК.",
                "Подтверждение отката", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (ask != DialogResult.Yes) return;

            _isBusy = true;
            _btnCreateBackup.Enabled = false;
            _btnRestoreBackup.Enabled = false;
            try
            {
                await Task.Run(() => Engine.RestoreBackup(meta, AppendBackupLog));
                RefreshLocalState();
                var reb = MessageBox.Show("Откат успешно выполнен! Перезагрузить ПК сейчас?", "Откат завершён", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (reb == DialogResult.Yes)
                    Process.Start("shutdown.exe", "/r /t 3");
            }
            catch (Exception ex)
            {
                AppendBackupLog("[ОШИБКА] " + ex.Message);
                MessageBox.Show(ex.Message, "Ошибка отката", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _isBusy = false;
                _btnCreateBackup.Enabled = true;
                _btnRestoreBackup.Enabled = true;
            }
        }

        private void DeleteSelectedBackup()
        {
            if (_lvBackups.SelectedItems.Count == 0) return;
            var meta = _lvBackups.SelectedItems[0].Tag as BackupMeta;
            if (meta == null) return;
            if (MessageBox.Show("Удалить точку восстановления '" + meta.Label + "' (" + meta.CreatedAt + ")?", "Удаление бэкапа", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                Directory.Delete(meta.FolderPath, true);
                AppendBackupLog("Удалён бэкап: " + meta.Id);
                RefreshBackupList();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }

    internal static class Program
    {
        private const string MutexName = "Global\\BC160_Adrenalin_Updater_SingleInstance_v3";

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int cmd);
        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr hWnd);

        [STAThread]
        static void Main(string[] args)
        {
            bool trayMode = false;
            foreach (var a in args)
                if (string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase)) trayMode = true;

            if (!Engine.IsAdministrator())
            {
                try
                {
                    var psi = new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName)
                    {
                        Arguments = trayMode ? "--tray" : "",
                        UseShellExecute = true,
                        Verb = "runas"
                    };
                    Process.Start(psi);
                }
                catch { }
                return;
            }

            bool createdNew;
            using (var mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    if (!trayMode)
                    {
                        IntPtr existing = FindWindow(null, "AMD BC-160 — Центр обновлений и резервных копий");
                        if (existing != IntPtr.Zero)
                        {
                            ShowWindow(existing, 9);
                            SetForegroundWindow(existing);
                        }
                    }
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm(trayMode));
            }
        }
    }
}
