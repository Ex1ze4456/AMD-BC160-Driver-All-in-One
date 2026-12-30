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
using BC160I18n;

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
        public bool IsSelected { get; set; }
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
            else if (IsSelected)
            {
                bg = Theme.BgRowSel;
                fg = Color.White;
                border = Theme.AmdRed;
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
            if (IsSelected && !IsPrimary)
                using (var ab = new SolidBrush(Theme.AmdRed))
                    g.FillRectangle(ab, 0, 0, 3, Height);

            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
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
        public string PackageVersion = "4.2.6";
        public string Edition        = "FSR4-Auto";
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
        public bool   Fsr4AutoMode   = false;
        public int    Fsr4ActiveGames = 0;
        public string InstallDir     = "";
    }

    internal sealed class RemoteManifest
    {
        public string LatestVersion   = "";
        public string UmdVersion      = "";
        public string KmdVersions     = "";
        public string ReleaseUrl      = "https://github.com/Ex1ze4456/AMD-BC160-Driver-All-in-One/releases/latest";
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
        public List<string> AiSupportUrls = new List<string>();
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
        public const string RepoSlug       = "Ex1ze4456/AMD-BC160-Driver-All-in-One";
        public const string ManifestApiUrl = "https://api.github.com/repos/Ex1ze4456/AMD-BC160-Driver-All-in-One/contents/update_manifest.json";
        public const string ManifestUrl    = "https://raw.githubusercontent.com/Ex1ze4456/AMD-BC160-Driver-All-in-One/main/update_manifest.json";
        public const string ClassRegSub    = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
        public const string CustomRoot     = @"C:\AMD_UMD_Custom";
        public const string UmdDir         = @"C:\AMD_UMD_Custom\26.12.1";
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
                st.Edition = (File.Exists(Path.Combine(CustomRoot, "BC160_FSR4_Auto.exe")) || File.Exists(Path.Combine(CustomRoot, "BC160_FSR4_Tray.exe")) || Directory.Exists(Fsr4AssetsDir))
                    ? "FSR4-Auto" : "Clean";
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
                            if (st.DriverVer.Equals("32.0.21045.35002", StringComparison.OrdinalIgnoreCase))
                            {
                                st.UmdVersion = "26.12.1 (Native)";
                                st.Umd26112Active = true;
                            }
                            else if (st.DriverVer.Equals("32.0.21045.29003", StringComparison.OrdinalIgnoreCase))
                            {
                                st.UmdVersion = "26.11.2 (Native)";
                                st.Umd26112Active = true;
                            }
                            else if (st.DriverVer.StartsWith("32.0.21045.", StringComparison.OrdinalIgnoreCase))
                            {
                                st.UmdVersion = "26.12.1 (Native)";
                                st.Umd26112Active = true;
                            }
                            else if (umdArr != null && umdArr.Length >= 4 && (umdArr[3].IndexOf("26.12.1", StringComparison.OrdinalIgnoreCase) >= 0 || umdArr[3].IndexOf("26.11.2", StringComparison.OrdinalIgnoreCase) >= 0))
                            {
                                st.UmdVersion = umdArr[3].IndexOf("26.12.1", StringComparison.OrdinalIgnoreCase) >= 0 ? "26.12.1" : "26.11.2";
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

            if (st.DriverVer.Equals("32.0.21045.35002", StringComparison.OrdinalIgnoreCase)) st.KernelLabel = "WHQL 26.12.1 Native";
            else if (st.DriverVer.Equals("32.0.21045.29003", StringComparison.OrdinalIgnoreCase)) st.KernelLabel = "WHQL 26.11.2 Native";
            else if (st.DriverVer.StartsWith("32.0.21045.")) st.KernelLabel = "WHQL 26.12.1 Native";
            else if (st.DriverVer.StartsWith("31.0.24033.")) st.KernelLabel = "WHQL 24.5.1";
            else if (st.DriverVer.StartsWith("31.0.12029.")) st.KernelLabel = "WHQL 22.10.3";
            else if (st.DriverVer.StartsWith("30.0.21020.")) st.KernelLabel = "WHQL 22.Q2";
            else if (st.DriverVer.StartsWith("32.0.13031.")) st.KernelLabel = "WHQL 25.3.1";
            else st.KernelLabel = st.DriverVer;

            // Active DriverStore folder
            string[] svcCands = st.DriverVer.Equals("32.0.21045.29003", StringComparison.OrdinalIgnoreCase)
                ? new[] { "amduw23g-206089-9b4af6e9", "amduw23g-206915-0f6fb46c" }
                : (st.DriverVer.StartsWith("32.0.21045.")
                    ? new[] { "amduw23g-206915-0f6fb46c", "amduw23g-206089-9b4af6e9" }
                    : ((st.DriverVer.StartsWith("31.0.24033.") || st.DriverVer.StartsWith("32.0.13031.")) ? new[] { "amduw23g" } : new[] { "amdwddmg" }));
            foreach (var svcName in svcCands)
            {
                try
                {
                    using (var sv = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + svcName, false))
                    {
                        string img = sv != null ? (sv.GetValue("ImagePath") as string) : null;
                        if (!string.IsNullOrEmpty(img))
                        {
                            if (img.StartsWith(@"\SystemRoot\", StringComparison.OrdinalIgnoreCase))
                                img = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), img.Substring(12));
                            string dir = Path.GetDirectoryName(img) ?? "";
                            if (Directory.Exists(dir)) { st.DriverStoreDir = dir; break; }
                        }
                    }
                }
                catch { }
            }

            // FSR 4 mode check (on Native 26.x, D3D12 loads amdxc64/amdxcffx64 directly from DriverStore)
            bool isNative26 = st.DriverVer.StartsWith("32.0.21045.");
            st.IsNative26 = isNative26;
            string xc  = (isNative26 && !string.IsNullOrEmpty(st.DriverStoreDir) && File.Exists(Path.Combine(st.DriverStoreDir, "amdxc64.dll")))
                ? Path.Combine(st.DriverStoreDir, "amdxc64.dll")
                : Path.Combine(UmdDir, "amdxc64.dll");
            string ffx = (isNative26 && !string.IsNullOrEmpty(st.DriverStoreDir) && File.Exists(Path.Combine(st.DriverStoreDir, "amdxcffx64.dll")))
                ? Path.Combine(st.DriverStoreDir, "amdxcffx64.dll")
                : Path.Combine(UmdDir, "amdxcffx64.dll");
            st.HasFsr4Assets = File.Exists(Path.Combine(CustomRoot, "BC160_FSR4_Auto.exe"))
                            || Directory.Exists(Fsr4AssetsDir)
                            || File.Exists(Path.Combine(CustomRoot, "BC160_FSR4_Tray.exe"));

            bool legacyDriverStorePatched = File.Exists(xc) && (CheckBytesAt(xc, 0x26B9E2, PatXcPatched) || CheckBytesAt(xc, 0x26B7E2, PatXcPatched));
            if (!legacyDriverStorePatched && File.Exists(Path.Combine(CustomRoot, "BC160_FSR4_Auto.exe")))
            {
                st.Fsr4AutoMode = true;
                int m = -1;
                try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\BC160_FSR4", false)) if (k != null && k.GetValue("Mode") is int) m = (int)k.GetValue("Mode"); } catch { }
                if (m < 0) try { using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\BC160_FSR4", false)) if (k != null && k.GetValue("Mode") is int) m = (int)k.GetValue("Mode"); } catch { }
                int cnt = 0;
                try
                {
                    string jf = Path.Combine(CustomRoot, "fsr4_games.json");
                    if (File.Exists(jf))
                    {
                        var js = new JavaScriptSerializer { MaxJsonLength = 4 * 1024 * 1024 };
                        var rootObj = js.Deserialize<Dictionary<string, object>>(File.ReadAllText(jf, Encoding.UTF8));
                        if (rootObj != null && rootObj.ContainsKey("Games") && rootObj["Games"] is object[])
                        {
                            foreach (var go in (object[])rootObj["Games"])
                            {
                                var gd = go as Dictionary<string, object>;
                                string gst = (gd != null && gd.ContainsKey("Status") && gd["Status"] != null) ? gd["Status"].ToString() : "";
                                if (gst == "Active" || gst == "Manual") cnt++;
                            }
                        }
                    }
                }
                catch { }
                st.Fsr4ActiveGames = cnt;
                if (m == 3)      { st.Fsr4Mode = "FSR 4.1.2 Navi 12 (" + cnt + ")"; st.Fsr4ShortMode = "navi12"; }
                else if (m == 1) { st.Fsr4Mode = "FSR 4.1.2 Lite (" + cnt + ")"; st.Fsr4ShortMode = "lite"; }
                else if (m == 2) { st.Fsr4Mode = "FSR 4.1.2 Full (" + cnt + ")"; st.Fsr4ShortMode = "full"; }
                else             { st.Fsr4Mode = Loc.T("off"); st.Fsr4ShortMode = "stock"; }
            }
            else if (legacyDriverStorePatched)
            {
                if (CheckBytesAt(ffx, 0x111F14, PatFfxLite)) { st.Fsr4Mode = "FSR 4.1.2 Lite"; st.Fsr4ShortMode = "lite"; }
                else if (CheckBytesAt(ffx, 0x11295D, PatFfxFull)) { st.Fsr4Mode = "FSR 4.1.2 Full"; st.Fsr4ShortMode = "full"; }
                else { st.Fsr4Mode = "FSR 4"; st.Fsr4ShortMode = "lite"; }
            }
            else
            {
                st.Fsr4Mode = Loc.T("off"); st.Fsr4ShortMode = "stock";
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
                foreach (var svc in new[] { @"SYSTEM\CurrentControlSet\Services\amduw23g-206915-0f6fb46c", @"SYSTEM\CurrentControlSet\Services\amduw23g-206089-9b4af6e9", @"SYSTEM\CurrentControlSet\Services\amduw23g", @"SYSTEM\CurrentControlSet\Services\amdwddmg" })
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
                    && File.Exists(Path.Combine(full, @"Data\Install_BC160_WHQL_v3.0.ps1"))
                    && (Directory.Exists(Path.Combine(full, @"Data\KMD_26.12.1"))
                        || Directory.Exists(Path.Combine(full, @"Data\KMD_26.11.2"))
                        || Directory.Exists(Path.Combine(full, @"Data\KMD_24.5.1_WDDM31")));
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
                if (root.ContainsKey("log_upload_urls") && root["log_upload_urls"] is System.Collections.IEnumerable && !(root["log_upload_urls"] is string))
                {
                    foreach (var o in (System.Collections.IEnumerable)root["log_upload_urls"])
                    {
                        string u = o != null ? o.ToString().Trim() : "";
                        if (!string.IsNullOrEmpty(u) && !m.LogUploadUrls.Contains(u)) m.LogUploadUrls.Add(u);
                    }
                }
                string singleAiUrl = Str(root, "ai_support_url");
                if (!string.IsNullOrWhiteSpace(singleAiUrl)) m.AiSupportUrls.Add(singleAiUrl.Trim());
                if (root.ContainsKey("ai_support_urls") && root["ai_support_urls"] is System.Collections.IEnumerable && !(root["ai_support_urls"] is string))
                {
                    foreach (var o in (System.Collections.IEnumerable)root["ai_support_urls"])
                    {
                        string u = o != null ? o.ToString().Trim() : "";
                        if (!string.IsNullOrEmpty(u) && !m.AiSupportUrls.Contains(u)) m.AiSupportUrls.Add(u);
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
            RunHidden("reg.exe", "export \"HKLM\\SYSTEM\\CurrentControlSet\\Services\\amduw23g-206915-0f6fb46c\" \"" + Path.Combine(regDir, "svc_amduw23g_26121.reg") + "\" /y", 10000);
            RunHidden("reg.exe", "export \"HKLM\\SYSTEM\\CurrentControlSet\\Services\\amduw23g-206089-9b4af6e9\" \"" + Path.Combine(regDir, "svc_amduw23g_26112.reg") + "\" /y", 10000);
            RunHidden("reg.exe", "export \"HKLM\\SYSTEM\\CurrentControlSet\\Services\\amduw23g\" \"" + Path.Combine(regDir, "svc_amduw23g.reg") + "\" /y", 10000);
            RunHidden("reg.exe", "export \"HKLM\\SYSTEM\\CurrentControlSet\\Services\\amdwddmg\" \"" + Path.Combine(regDir, "svc_amdwddmg.reg") + "\" /y", 10000);
            RunHidden("reg.exe", "export \"HKLM\\SOFTWARE\\AMD\\CN\" \"" + Path.Combine(regDir, "amd_cn.reg") + "\" /y", 10000);
            RunHidden("reg.exe", "export \"HKLM\\SOFTWARE\\AMD\\DVR\" \"" + Path.Combine(regDir, "amd_dvr.reg") + "\" /y", 10000);

            log("[2/5] Сохранение стека UMD (" + UmdDir + ")...");
            CopyDirSafe(UmdDir, Path.Combine(dir, "UMD_26.12.1"));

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

            log("[2/5] Восстановление файлов UMD 26.12.1 и ассетов FSR 4...");
            string umdBak = Path.Combine(meta.FolderPath, "UMD_26.12.1");
            if (!Directory.Exists(umdBak)) umdBak = Path.Combine(meta.FolderPath, "UMD_26.11.2");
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
            foreach (var rf in new[] { "bc160_class.reg", "svc_amduw23g_26121.reg", "svc_amduw23g_26112.reg", "svc_amduw23g.reg", "svc_amdwddmg.reg", "amd_cn.reg", "amd_dvr.reg" })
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
                string osReal = Environment.OSVersion.ToString();
                try
                {
                    using (var cv = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", false))
                    {
                        if (cv != null)
                        {
                            string prod = (cv.GetValue("ProductName") as string) ?? "Windows";
                            string disp = (cv.GetValue("DisplayVersion") as string) ?? "";
                            string bld  = (cv.GetValue("CurrentBuildNumber") as string) ?? "";
                            object ubr  = cv.GetValue("UBR");
                            int bldNum = 0; int.TryParse(bld, out bldNum);
                            if (bldNum >= 22000 && prod.IndexOf("Windows 10", StringComparison.OrdinalIgnoreCase) >= 0)
                                prod = prod.Replace("Windows 10", "Windows 11");
                            osReal = string.Format("{0} {1} (Build {2}.{3})", prod, disp, bld, ubr ?? 0).Trim();
                        }
                    }
                }
                catch { }
                sb.AppendLine("  OS Version       : " + osReal);
                sb.AppendLine("  GPU              : " + st.DriverDesc + " [Key " + st.BcKeyIndex + "]");
                sb.AppendLine("  WHQL KMD         : " + st.DriverVer + " (" + st.KernelLabel + ") | INF: " + st.InfPath);
                sb.AppendLine("  DriverStore      : " + st.DriverStoreDir);
                sb.AppendLine("  UMD / FSR 4      : " + st.UmdVersion + " / " + st.Fsr4Mode);
                sb.AppendLine("  SPPT             : " + (st.SpptBytes >= 1000 ? (st.SpptBytes + " bytes") : "None"));
                sb.AppendLine("  DCE VM / DisWS   : KMD_EnableDceVmSupport=" + st.DceVm + " | BackingStore=" + st.BackingStore + " | DisableWorkstation=" + st.DisableWs);
                sb.AppendLine("  ADL / OD8        : " + (st.IsNative26 ? "Native ADL 26.12.1" : (st.HasOd8Bridge ? "OD8 Bridge Active" : "Native ADL")));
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
                                    sb.AppendLine(string.Format("       SPPT={0}B | DCEVM={1} | BackStore={2} | DisWS={3} | ULPS={4} | Hybrid={5} | LocalDisp={6} | MultiAdp={7}",
                                        sppt != null ? sppt.Length : 0, k.GetValue("KMD_EnableDceVmSupport"), k.GetValue("KMD_BackingStoreMgrEnabled"),
                                        k.GetValue("DisableWorkstation"), k.GetValue("EnableUlps"), k.GetValue("KMD_HybridGraphicsSupport"),
                                        k.GetValue("KMD_HybridGraphicsLocalDisplaySupport"), k.GetValue("KMD_EnableMultiadapter")));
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
                            "-NoProfile -Command \"[Console]::OutputEncoding=[Text.Encoding]::UTF8; $s=(Get-Date).AddDays(-7); Get-WinEvent -FilterHashtable @{LogName='System';Level=1,2,3;StartTime=$s} -MaxEvents 200 -EA 0 | ?{$_.Id -in 4101,4109,41,1001 -or $_.ProviderName -match 'Display|amduw23g|amdwddmg|DxgKrnl'} | Select -First 20 | %{'{0:yyyy-MM-dd HH:mm:ss} | ID={1} | {2} | {3}' -f $_.TimeCreated,$_.Id,$_.ProviderName,(($_.Message -replace '\\s+',' ').Substring(0,[Math]::Min(180,($_.Message -replace '\\s+',' ').Length)))}\"")
                        {
                            CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8
                        };
                        using (var p = Process.Start(psi))
                        {
                            var evTask = p.StandardOutput.ReadToEndAsync();
                            if (!p.WaitForExit(10000)) { try { p.Kill(); } catch { } }
                            string evOut = evTask.Wait(2000) ? evTask.Result : "";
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

        public static string UploadLogToRelay(List<string> relayUrls, string category, string contact, string description, string filePath,
            string source = "manual", string aiSummary = "", string aiSuspicion = "", string fixesTried = "")
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var st = CollectLocalStatus();
            string content = File.ReadAllText(filePath, Encoding.UTF8);
            if (content.Length > 1400000) content = content.Substring(0, 1400000) + "\r\n...[truncated]";

            var js = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 };
            var bodyObj = new Dictionary<string, object>
            {
                { "source",       string.IsNullOrWhiteSpace(source) ? "manual" : source },
                { "category",     category ?? "Другое" },
                { "contact",      contact ?? "" },
                { "description",  description ?? "" },
                { "ai_summary",   aiSummary ?? "" },
                { "ai_suspicion", aiSuspicion ?? "" },
                { "fixes_tried",  fixesTried ?? "" },
                { "version",      st.PackageVersion + " (" + st.Edition + ")" },
                { "kernel",       st.DriverVer },
                { "filename",     Path.GetFileName(filePath) },
                { "content",      content }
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
                    req.UserAgent = "BC160-Updater/4.2.5";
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

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
        }
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        private static long GetTotalRamGb()
        {
            try
            {
                var ms = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)) };
                if (GlobalMemoryStatusEx(ref ms)) return (long)Math.Round(ms.ullTotalPhys / 1073741824.0);
            }
            catch { }
            return 0;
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
                    { "TightFitShaderCache",       "Enable" },
                    { "EcoShaderCache",            "True" },
                    { "AliasBarrierWorkaround",    "Enable" },
                    { "ForceAliasBarrier",         "Enable" },
                    { "UseComputeQueuePairing",    "Disable" },
                    { "UsingIndepentRenderWorker", "Disable" }
                };
                long ramGb = GetTotalRamGb();
                if (ramGb > 0 && ramGb <= 18) map["ParallelBuildProcessorCount"] = "4";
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
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int cmd);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string lpString);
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
        private const int WM_SHOWWINDOW = 0x0018;

        private readonly bool _startInTray;
        private bool _allowVisible = true;
        private bool _shownOnce;
        private readonly EventWaitHandle _wakeEvent;
        private readonly ManualResetEvent _exitEvent = new ManualResetEvent(false);
        private readonly uint _wmWake;
        private bool _forceExit;
        private int _activeTab;
        private readonly List<Action> _i18n = new List<Action>();
        private readonly List<FlatButton> _langBtns = new List<FlatButton>();
        private Label _lblLangActive;
        private ToolStripMenuItem _miOpen, _miCheck, _miReady, _miTools, _miBackup, _miVerify, _miLog, _miLang, _miExit;

        private bool IsRu { get { return Loc.Current == "ru" || Loc.Current == "uk"; } }
        private string PsLang { get { return IsRu ? "ru" : "en"; } }
        private TCtrl K<TCtrl>(TCtrl c, string key) where TCtrl : Control
        {
            var lbl = c as Label;
            if (lbl != null) lbl.UseMnemonic = false;
            _i18n.Add(() => c.Text = Loc.T(key));
            c.Text = Loc.T(key);
            return c;
        }

        private NotifyIcon _tray;
        private Icon _icoIdle;
        private Icon _icoUpdate;
        private System.Windows.Forms.Timer _bgTimer;
        private System.Windows.Forms.Timer _compatTimer;

        // Top nav controls
        private Panel _header;
        private Label _lblBrand, _tabUpdates, _tabReady, _tabTools, _tabBackups, _tabVerify, _tabSystem, _tabSendLog, _tabLang;
        private Panel _tabUnderline;
        private Button _btnMin, _btnClose;

        // Pages
        private Panel _pageUpdates, _pageReady, _pageTools, _pageBackups, _pageVerify, _pageSystem, _pageSendLog, _pageLang;

        // Readiness tab controls
        private ReadinessReport _readyReport;
        private SharpPanel _readyBanner;
        private Label _lblReadyVerdict, _lblReadyStats;
        private FlatButton _btnReadyRecheck, _btnReadyFix, _btnReadyCopy;
        private ListBox _lbReady;
        private bool _readyLoading;

        // Support Chat tab controls
        private TextBox _txtContact, _txtAiInput;
        private ChatFeedControl _chatFeed;
        private ChatHistoryListControl _chatHistoryList;
        private SupportToastPopup _supportToast;
        private SharpPanel _aiChatBox, _pnlFixConfirm;
        private Label _lblAiStatus, _lblAiSysSummary, _lblFixConfirmTitle, _lblFixConfirmBody, _lblChatsHdr, _lblChatHdr;
        private FlatButton _btnAiSend, _btnAiNewChat, _btnSaveLog, _btnFixApply, _btnFixSkip, _btnAiPrivacy;
        private List<SupportChatSession> _chatSessions = new List<SupportChatSession>();
        private SupportChatSession _activeChat;
        private List<AiProposedFix> _aiPendingFixes = new List<AiProposedFix>();
        private string _aiSnapshot = "";
        private string _aiCachedFullDiag = "";
        private bool _aiBusy = false;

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
        private FlatButton _btnToolFsrNavi12, _btnToolFsrLite, _btnToolFsrFull, _btnToolFsrStock, _btnToolScanGames, _btnToolAddGame;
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

        public MainForm(bool startInTray, EventWaitHandle wakeEvent = null)
        {
            _startInTray = startInTray;
            _allowVisible = !startInTray;
            _wakeEvent = wakeEvent;
            _wmWake = RegisterWindowMessage("BC160_UPDATER_WAKE_V4");

            FormBorderStyle = FormBorderStyle.None;
            StartPosition   = FormStartPosition.CenterScreen;
            Size            = new Size(980, 630);
            BackColor       = Theme.BgWindow;
            ForeColor       = Theme.TextPrimary;
            Font            = Theme.FontBody;
            Text            = "AMD BC-160 Software";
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
            BuildLanguagePage();

            SetLanguage(Loc.Current);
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
            }

            if (_wakeEvent != null)
            {
                var wakeThread = new Thread(() =>
                {
                    WaitHandle[] handles = { _wakeEvent, _exitEvent };
                    while (true)
                    {
                        int signaled = WaitHandle.WaitAny(handles);
                        if (signaled == 1) break;
                        try
                        {
                            if (!IsDisposed && IsHandleCreated)
                                BeginInvoke(new Action(BringToFrontWindow));
                        }
                        catch { }
                    }
                }) { IsBackground = true, Name = "BC160_WakeListener" };
                wakeThread.Start();
            }
        }

        protected override void SetVisibleCore(bool value)
        {
            if (!_allowVisible && value)
            {
                if (!IsHandleCreated) CreateHandle();
                value = false;
            }
            base.SetVisibleCore(value);
        }

        protected override void WndProc(ref Message m)
        {
            if (_wmWake != 0 && (uint)m.Msg == _wmWake)
            {
                BringToFrontWindow();
                return;
            }
            if (m.Msg == WM_SHOWWINDOW && m.WParam != IntPtr.Zero && !_allowVisible)
            {
                _allowVisible = true;
                BeginInvoke(new Action(BringToFrontWindow));
            }
            base.WndProc(ref m);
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

            _miOpen   = new ToolStripMenuItem(Loc.T("tray_open"), null, (s, e) => BringToFrontWindow());
            _miCheck  = new ToolStripMenuItem(Loc.T("tray_check"), null, async (s, e) => { BringToFrontWindow(); SwitchTab(0); await CheckForUpdatesAsync(false); });
            _miReady  = new ToolStripMenuItem(Loc.T("tab_ready"), null, (s, e) => { BringToFrontWindow(); SwitchTab(1); });
            _miTools  = new ToolStripMenuItem(Loc.T("tab_tools"), null, (s, e) => { BringToFrontWindow(); SwitchTab(2); });
            _miBackup = new ToolStripMenuItem(Loc.T("tab_backups"), null, (s, e) => { BringToFrontWindow(); SwitchTab(3); });
            _miVerify = new ToolStripMenuItem(Loc.T("tab_verify"), null, (s, e) => { BringToFrontWindow(); SwitchTab(4); });
            _miLog    = new ToolStripMenuItem(Loc.T("tab_sendlog"), null, (s, e) => { BringToFrontWindow(); SwitchTab(6); });
            _miLang   = new ToolStripMenuItem(Loc.T("tab_lang"), null, (s, e) => { BringToFrontWindow(); SwitchTab(7); });
            _miExit   = new ToolStripMenuItem(Loc.T("tray_exit"), null, (s, e) => { _forceExit = true; _tray.Visible = false; Application.Exit(); });

            menu.Items.Add(_miOpen);
            menu.Items.Add(_miCheck);
            menu.Items.Add(_miReady);
            menu.Items.Add(_miTools);
            menu.Items.Add(_miBackup);
            menu.Items.Add(_miVerify);
            menu.Items.Add(_miLog);
            menu.Items.Add(_miLang);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_miExit);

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
            if (InvokeRequired) { BeginInvoke(new Action(BringToFrontWindow)); return; }
            _allowVisible = true;
            ShowInTaskbar = true;
            Opacity = 1.0;
            if (WindowState == FormWindowState.Minimized)
                WindowState = FormWindowState.Normal;
            if (!Visible)
            {
                if (!_shownOnce) { _shownOnce = true; CenterToScreen(); }
                Show();
            }
            else
            {
                _shownOnce = true;
                ShowWindow(Handle, 9);
            }
            TopMost = true;
            BringToFront();
            Activate();
            SetForegroundWindow(Handle);
            TopMost = false;
            RefreshLocalState();
            SwitchTab(_activeTab);
            PerformLayout();
            Invalidate(true);
            Update();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_forceExit && e.CloseReason == CloseReason.UserClosing && Engine.GetBoolPref("AutostartTray", Engine.IsAutostartEnabled()))
            {
                e.Cancel = true;
                _allowVisible = false;
                Hide();
                ShowInTaskbar = false;
                return;
            }
            try { _exitEvent.Set(); } catch { }
            if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
            if (_icoIdle != null) _icoIdle.Dispose();
            if (_icoUpdate != null) _icoUpdate.Dispose();
            try { _exitEvent.Dispose(); } catch { }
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

            _tabUpdates  = K(MakeTabLabel("ОБНОВЛЕНИЯ", 136, 0), "tab_updates");
            _tabReady    = K(MakeTabLabel("ПРОВЕРКА ПК", 240, 1), "tab_ready");
            _tabTools    = K(MakeTabLabel("ИНСТРУМЕНТЫ", 372, 2), "tab_tools");
            _tabBackups  = K(MakeTabLabel("БЭКАПЫ", 488, 3), "tab_backups");
            _tabVerify   = K(MakeTabLabel("АУДИТ", 564, 4), "tab_verify");
            _tabSystem   = K(MakeTabLabel("СИСТЕМА", 654, 5), "tab_system");
            _tabSendLog  = K(MakeTabLabel("ПОДДЕРЖКА", 734, 6), "tab_sendlog");
            _tabLang     = K(MakeTabLabel("ЯЗЫКИ", 790, 7), "tab_lang");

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

            _header.Controls.AddRange(new Control[] { _lblBrand, _tabUpdates, _tabReady, _tabTools, _tabBackups, _tabVerify, _tabSystem, _tabSendLog, _tabLang, _tabUnderline, _btnMin, _btnClose });
            Controls.Add(_header);
            LayoutHeaderTabs();
        }

        private void LayoutHeaderTabs()
        {
            if (_lblBrand == null || _tabUpdates == null) return;
            int x = _lblBrand.Left + _lblBrand.PreferredWidth + 18;
            Label[] tabs = { _tabUpdates, _tabReady, _tabTools, _tabBackups, _tabVerify, _tabSystem, _tabSendLog, _tabLang };
            int maxRight = Width - 100;
            foreach (var tb in tabs) tb.Font = Theme.FontTab;
            int gap = 15;
            int totalW = 0;
            foreach (var tb in tabs) totalW += tb.PreferredWidth;
            if (x + totalW + gap * (tabs.Length - 1) > maxRight) gap = 11;
            if (x + totalW + gap * (tabs.Length - 1) > maxRight)
            {
                foreach (var tb in tabs) tb.Font = Theme.FontSection;
                totalW = 0;
                foreach (var tb in tabs) totalW += tb.PreferredWidth;
                gap = 10;
            }
            if (x + totalW + gap * (tabs.Length - 1) > maxRight) gap = 7;
            foreach (var tb in tabs)
            {
                tb.Location = new Point(x, 16);
                x += tb.PreferredWidth + gap;
            }
            Label cur = tabs[Math.Max(0, Math.Min(tabs.Length - 1, _activeTab))];
            _tabUnderline.Location = new Point(cur.Left, 46);
            _tabUnderline.Width = cur.PreferredWidth;
        }

        private void SetLanguage(string code)
        {
            Loc.SetLanguage(code);
            foreach (var a in _i18n) a();
            if (_miOpen   != null) _miOpen.Text   = Loc.T("tray_open");
            if (_miCheck  != null) _miCheck.Text  = Loc.T("tray_check");
            if (_miReady  != null) _miReady.Text  = Loc.T("tab_ready");
            if (_miTools  != null) _miTools.Text  = Loc.T("tab_tools");
            if (_miBackup != null) _miBackup.Text = Loc.T("tab_backups");
            if (_miVerify != null) _miVerify.Text = Loc.T("tab_verify");
            if (_miLog    != null) _miLog.Text    = Loc.T("tab_sendlog");
            if (_miLang   != null) _miLang.Text   = Loc.T("tab_lang");
            if (_miExit   != null) _miExit.Text   = Loc.T("tray_exit");
            if (_lvBackups != null && _lvBackups.Columns.Count >= 6)
            {
                _lvBackups.Columns[0].Text = Loc.T("col_date");
                _lvBackups.Columns[1].Text = Loc.T("col_desc");
                _lvBackups.Columns[2].Text = Loc.T("col_kmd");
                _lvBackups.Columns[5].Text = Loc.T("col_size");
                _lvBackups.Invalidate();
            }
            if (_lblMaxBackupsVal != null && Engine.GetMaxBackups() <= 0)
                _lblMaxBackupsVal.Text = RLoc.T("no_limit");
            UpdateLangButtons();
            RefreshSupportLocalization();
            LayoutHeaderTabs();
            if (_local != null) RefreshLocalState();
            if (_readyReport != null) RenderReadinessReport();
            if (_remote != null && string.IsNullOrEmpty(_remote.ErrorMessage))
            {
                string chg = IsRu ? (_remote.ChangelogRu ?? _remote.ChangelogEn ?? "") : (_remote.ChangelogEn ?? _remote.ChangelogRu ?? "");
                _txtChangelog.Text = chg.Replace("\\r\\n", "\n").Replace("\\n", "\n").Replace("\r\n", "\n").Replace("\n", "\r\n");
            }
            SwitchTab(_activeTab);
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
            Panel[] pages = { _pageUpdates, _pageReady, _pageTools, _pageBackups, _pageVerify, _pageSystem, _pageSendLog, _pageLang };
            SuspendLayout();
            for (int i = 0; i < pages.Length; i++)
            {
                if (pages[i] != null) pages[i].Visible = (i == idx);
            }
            ResumeLayout(true);

            Panel activePage = pages[Math.Max(0, Math.Min(pages.Length - 1, idx))];
            if (activePage != null)
            {
                activePage.BringToFront();
                activePage.PerformLayout();
                activePage.Invalidate(true);
            }

            _tabUpdates.ForeColor = idx == 0 ? Color.White : Theme.TextSecondary;
            _tabReady.ForeColor   = idx == 1 ? Color.White : Theme.TextSecondary;
            _tabTools.ForeColor   = idx == 2 ? Color.White : Theme.TextSecondary;
            _tabBackups.ForeColor = idx == 3 ? Color.White : Theme.TextSecondary;
            _tabVerify.ForeColor  = idx == 4 ? Color.White : Theme.TextSecondary;
            _tabSystem.ForeColor  = idx == 5 ? Color.White : Theme.TextSecondary;
            _tabSendLog.ForeColor = idx == 6 ? Color.White : Theme.TextSecondary;
            _tabLang.ForeColor    = idx == 7 ? Color.White : Theme.TextSecondary;

            Label[] tabs = { _tabUpdates, _tabReady, _tabTools, _tabBackups, _tabVerify, _tabSystem, _tabSendLog, _tabLang };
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
            var hdrCfg = K(new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(14, 12), AutoSize = true }, "card_inst_drv");
            _kvConfigPanel = new Panel { Location = new Point(14, 38), Size = new Size(277, 282), BackColor = Theme.BgPanel };
            cardCfg.Controls.Add(hdrCfg);
            cardCfg.Controls.Add(_kvConfigPanel);

            var cardPrefs = new SharpPanel { Location = new Point(20, 362), Size = new Size(305, 198) };
            var hdrPrefs = K(new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(14, 12), AutoSize = true }, "card_prefs");
            cardPrefs.Controls.Add(hdrPrefs);

            _togAutostart = AddToggleRowK(cardPrefs, "pref_autostart", 42, Engine.IsAutostartEnabled());
            _togAutostart.CheckedChanged += (s, e) =>
            {
                Engine.SetAutostart(_togAutostart.Checked);
                Engine.SetBoolPref("AutostartTray", _togAutostart.Checked);
            };

            _togNotify = AddToggleRowK(cardPrefs, "pref_notify", 80, Engine.GetBoolPref("WinNotify", true));
            _togNotify.CheckedChanged += (s, e) => Engine.SetBoolPref("WinNotify", _togNotify.Checked);

            _togAutoBackup = AddToggleRowK(cardPrefs, "pref_autobak", 118, Engine.GetBoolPref("AutoBackup", true));
            _togAutoBackup.CheckedChanged += (s, e) => Engine.SetBoolPref("AutoBackup", _togAutoBackup.Checked);

            _togDesktopMenu = AddToggleRowK(cardPrefs, "pref_deskmenu", 156, Engine.IsDesktopMenuEnabled());
            _togDesktopMenu.CheckedChanged += (s, e) => Engine.SetDesktopMenu(_togDesktopMenu.Checked);

            // Right column: Update card (340 + 618 = 958)
            _cardUpdate = new SharpPanel { Location = new Point(340, 18), Size = new Size(618, 542), LeftAccent = Theme.Border };

            _lblUpdBannerTitle = new Label
            {
                Text      = Loc.T("upd_checking"),
                Font      = Theme.FontTitle,
                ForeColor = Theme.TextPrimary,
                Location  = new Point(20, 18),
                Size      = new Size(578, 28)
            };
            _lblUpdBannerSub = new Label
            {
                Text      = "github.com/" + Engine.RepoSlug,
                Font      = Theme.FontSmall,
                ForeColor = Theme.TextSecondary,
                Location  = new Point(20, 48),
                Size      = new Size(578, 20)
            };

            var lblChgHdr = K(new Label
            {
                Font      = Theme.FontSection,
                ForeColor = Theme.TextSecondary,
                Location  = new Point(20, 82),
                AutoSize  = true
            }, "lbl_changelog");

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
                Text        = ""
            };
            ApplyDarkTheme(_txtChangelog);
            chgBox.Controls.Add(_txtChangelog);

            var lblDirHdr = K(new Label
            {
                Font      = Theme.FontSection,
                ForeColor = Theme.TextSecondary,
                Location  = new Point(20, 364),
                AutoSize  = true
            }, "lbl_instdir");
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

            _btnBrowseDir = K(new FlatButton { IsPrimary = false, Location = new Point(496, 384), Size = new Size(102, 30) }, "btn_browse");
            _btnBrowseDir.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog { SelectedPath = GetTargetInstallDir() })
                {
                    if (fbd.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                    {
                        Engine.SetStringPref("InstallTargetDir", fbd.SelectedPath);
                        _txtInstallDir.Text = fbd.SelectedPath;
                    }
                }
            };

            _pbDownload = new FlatProgressBar { Location = new Point(20, 428), Size = new Size(578, 6), Value = 0 };
            _lblUpdProgress = K(new Label
            {
                Font      = Theme.FontMono,
                ForeColor = Theme.TextSecondary,
                Location  = new Point(20, 440),
                Size      = new Size(578, 22)
            }, "upd_ready");

            _btnPrimaryAction = K(new FlatButton
            {
                IsPrimary = true,
                Location  = new Point(20, 480),
                Size      = new Size(275, 36)
            }, "btn_check_upd");
            _btnPrimaryAction.Click += async (s, e) => await OnPrimaryUpdateClickAsync();

            _btnCheckNow = K(new FlatButton
            {
                IsPrimary = false,
                Location  = new Point(307, 480),
                Size      = new Size(165, 36)
            }, "btn_check_now");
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

        private AdrenalinToggle AddToggleRowK(Control parent, string key, int y, bool init)
        {
            var lbl = K(new Label { Font = Theme.FontBody, ForeColor = Theme.TextPrimary, Location = new Point(14, y), Size = new Size(230, 22) }, key);
            var tog = new AdrenalinToggle { Location = new Point(252, y + 1), Checked = init };
            parent.Controls.Add(lbl);
            parent.Controls.Add(tog);
            return tog;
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
                Text = Loc.T("ready_scanning"),
                UseMnemonic = false
            };
            _lblReadyStats = new Label
            {
                Location = new Point(18, 41), Size = new Size(510, 18),
                Font = Theme.FontMono, ForeColor = Theme.TextSecondary,
                Text = Loc.T("ready_sub"),
                UseMnemonic = false
            };

            _btnReadyFix = K(new FlatButton { IsPrimary = true, Location = new Point(538, 18), Size = new Size(166, 34), Enabled = false }, "btn_fix");
            _btnReadyFix.Click += async (s, e) => await FixReadinessSettingsAsync();

            _btnReadyRecheck = K(new FlatButton { IsPrimary = false, Location = new Point(712, 18), Size = new Size(116, 34) }, "btn_recheck");
            _btnReadyRecheck.Click += async (s, e) => await RunReadinessCheckAsync();

            _btnReadyCopy = K(new FlatButton { IsPrimary = false, Location = new Point(836, 18), Size = new Size(88, 34) }, "btn_copy");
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
                _readyReport.OkCount, _readyReport.WarnCount, _readyReport.FailCount, RLoc.T("r_autofix"), _readyReport.FixableCount);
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
            _lblReadyStats.Text = RLoc.T("st_ready_fix");
            _btnReadyFix.Enabled = false;
            _btnReadyRecheck.Enabled = false;
            await RunPsIntoBoxAsync("-NoProfile -ExecutionPolicy Bypass -File \"" + ps1 + "\" -Lang " + PsLang + " -GuiAction ApplyHotfix", Path.GetDirectoryName(ps1), _txtToolsLog);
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
            c1.Controls.Add(K(new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(16, 12), AutoSize = true }, "card_maint"));

            AddToolRowK(c1, "tool_audio_desc",  "tool_audio_btn",  44,  true,  () => LaunchAudioTool());
            AddToolRowK(c1, "tool_repair_desc", "tool_repair_btn", 100, false, async () => await RunToolActionAsync("RepairAdrenalin"));
            AddToolRowK(c1, "tool_inst_desc",   "tool_inst_btn",   156, false, () => LaunchInstallerExe());
            AddToolRowK(c1, "tool_wipe_desc",   "tool_wipe_btn",   212, false, async () =>
            {
                if (MessageBox.Show(RLoc.T("msg_wipe_q"), Loc.T("tool_wipe_btn"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                    await RunToolActionAsync("CleanAmdOnly");
            });

            // Right card: Dynamic Live Mode Switches (500 x 268)
            var c2 = new SharpPanel { Location = new Point(458, 18), Size = new Size(500, 268) };
            c2.Controls.Add(K(new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(16, 12), AutoSize = true }, "card_toggles"));

            AddDynToggleRowK(c2, "tog_hybrid", "(Hybrid Mode)", 64, out _dtHybrid, out _stHybrid,
                async on => await RunToolActionAsync(on ? "ToggleHybridOn" : "ToggleHybridOff"));
            AddDynToggleRowK(c2, "tog_mpo", "(Windows MPO)", 128, out _dtMpo, out _stMpo,
                async on => await RunToolActionAsync(on ? "ToggleMpoOff" : "ToggleMpoOn"));
            AddDynToggleRowK(c2, "tog_bootwake", "(AM5 BootWake)", 192, out _dtBootWake, out _stBootWake,
                async on => await RunToolActionAsync(on ? "InstallBootWake" : "RemoveBootWake"));

            // Middle strip: Auto-FSR 4 controls
            var c3 = new SharpPanel { Location = new Point(20, 298), Size = new Size(938, 96) };
            _lblFsrHeader = new Label { Text = Loc.T("fsr_hdr"), Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(16, 12), AutoSize = true, UseMnemonic = false };
            c3.Controls.Add(_lblFsrHeader);

            _btnToolFsrNavi12 = new FlatButton { Text = "FSR 4.1.2 NAVI 12", Location = new Point(16, 42), Size = new Size(152, 36) };
            _btnToolFsrNavi12.Click += async (s, e) => await SwitchFsr4AutoModeAsync("navi12", "SetFsr4Navi12");
            _btnToolFsrLite   = new FlatButton { Text = "FSR 4.1.2 LITE", Location = new Point(176, 42), Size = new Size(130, 36) };
            _btnToolFsrLite.Click   += async (s, e) => await SwitchFsr4AutoModeAsync("lite", "SetFsr4Lite");
            _btnToolFsrFull   = new FlatButton { Text = "FSR 4.1.2 FULL", Location = new Point(314, 42), Size = new Size(130, 36) };
            _btnToolFsrFull.Click   += async (s, e) => await SwitchFsr4AutoModeAsync("full", "SetFsr4Full");
            _btnToolFsrStock  = K(new FlatButton { Location = new Point(452, 42), Size = new Size(114, 36) }, "btn_fsr_off");
            _btnToolFsrStock.Click  += async (s, e) => await RunToolActionAsync("SetFsr4Stock");
            _btnToolScanGames = K(new FlatButton { Location = new Point(574, 42), Size = new Size(170, 36) }, "btn_scan_games");
            _btnToolScanGames.Click += async (s, e) => await RunFsr4AutoCmdAsync("--scan", "ScanFsr4Games");
            _btnToolAddGame   = K(new FlatButton { Location = new Point(752, 42), Size = new Size(170, 36) }, "btn_add_game");
            _btnToolAddGame.Click   += async (s, e) => await AddManualFsr4GameAsync();
            c3.Controls.AddRange(new Control[] { _btnToolFsrNavi12, _btnToolFsrLite, _btnToolFsrFull, _btnToolFsrStock, _btnToolScanGames, _btnToolAddGame });

            // Bottom live log for Tools
            _lblToolsStatus = K(new Label
            {
                Font      = Theme.FontMono,
                ForeColor = Theme.TextSecondary,
                Location  = new Point(20, 404),
                Size      = new Size(938, 20)
            }, "tools_log_ready");
            var logBox = new SharpPanel { Location = new Point(20, 428), Size = new Size(938, 132), BackColor = Theme.BgInput };
            _txtToolsLog = K(new TextBox
            {
                Location    = new Point(10, 8),
                Size        = new Size(918, 116),
                Multiline   = true,
                ReadOnly    = true,
                ScrollBars  = ScrollBars.Vertical,
                BackColor   = Theme.BgInput,
                ForeColor   = Color.FromArgb(205, 205, 205),
                BorderStyle = BorderStyle.None,
                Font        = Theme.FontMono
            }, "tools_log_ready");
            ApplyDarkTheme(_txtToolsLog);
            logBox.Controls.Add(_txtToolsLog);

            _pageTools.Controls.AddRange(new Control[] { c1, c2, c3, _lblToolsStatus, logBox });
            Controls.Add(_pageTools);
        }

        private void AddToolRowK(Control parent, string descKey, string btnKey, int y, bool primary, Action onClick)
        {
            parent.Controls.Add(K(new Label { Font = Theme.FontSmall, ForeColor = Theme.TextPrimary, Location = new Point(16, y + 4), Size = new Size(232, 36) }, descKey));
            var b = K(new FlatButton { IsPrimary = primary, Location = new Point(252, y + 4), Size = new Size(156, 34) }, btnKey);
            b.Click += (s, e) => onClick();
            parent.Controls.Add(b);
            if (y < 200)
                parent.Controls.Add(new Panel { Location = new Point(16, y + 46), Size = new Size(392, 1), BackColor = Theme.Divider });
        }

        private void AddDynToggleRowK(Control parent, string key, string techLabel, int y, out AdrenalinToggle tog, out Label stLbl, Action<bool> onToggle)
        {
            parent.Controls.Add(K(new Label { Font = Theme.FontBody, ForeColor = Theme.TextPrimary, Location = new Point(16, y), Size = new Size(346, 18) }, key));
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
            SetDynVisual(_dtHybrid,   _stHybrid,   _local.HybridModeActive, Loc.T("on"), Loc.T("off"));
            SetDynVisual(_dtMpo,      _stMpo,      _local.MpoDisabled,      Loc.T("val_mpo_off"), Loc.T("val_stock"));
            SetDynVisual(_dtBootWake, _stBootWake, _local.BootWakeActive,   Loc.T("on"), Loc.T("off"));

            if (_lblToolsStatus != null && !string.IsNullOrEmpty(_local.LegacyNvidia))
            {
                _lblToolsStatus.ForeColor = Theme.WarnAmber;
                _lblToolsStatus.Text = "[!] Legacy NVIDIA (" + _local.LegacyNvidia + ") < 470.00";
            }

            if (_togDesktopMenu != null)
                _togDesktopMenu.SetCheckedSilent(Engine.IsDesktopMenuEnabled());

            if (_btnToolFsrLite != null)
            {
                string m = _local.Fsr4ShortMode ?? "none";
                if (_btnToolFsrNavi12 != null) { _btnToolFsrNavi12.IsPrimary = (m == "navi12"); _btnToolFsrNavi12.Invalidate(); }
                _btnToolFsrLite.IsPrimary  = (m == "lite");  _btnToolFsrLite.Invalidate();
                _btnToolFsrFull.IsPrimary  = (m == "full");  _btnToolFsrFull.Invalidate();
                _btnToolFsrStock.IsPrimary = (m == "stock"); _btnToolFsrStock.Invalidate();
                _lblFsrHeader.Text = Loc.T("fsr_hdr") + (_local.Fsr4Mode ?? Loc.T("off"));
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
            foreach (var b in new[] { _btnToolFsrNavi12, _btnToolFsrLite, _btnToolFsrFull, _btnToolFsrStock, _btnToolScanGames, _btnToolAddGame, _btnVerifyEac, _btnVerifyDiag })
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
            _lblToolsStatus.Text = RLoc.F("st_running", actionName);
            int code = await RunPsIntoBoxAsync("-NoProfile -ExecutionPolicy Bypass -File \"" + ps1 + "\" -Lang " + PsLang + " -GuiAction " + actionName, Path.GetDirectoryName(ps1), _txtToolsLog);
            RefreshLocalState();
            _lblToolsStatus.ForeColor = (code == 0) ? Theme.OkGreen : Theme.WarnAmber;
            _lblToolsStatus.Text = (code == 0) ? RLoc.F("st_applied", actionName) : RLoc.F("st_exit_code", code);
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
            _txtVerifyLog.AppendText(RLoc.T("st_audit_run") + "\r\n\r\n");
            await RunPsIntoBoxAsync("-NoProfile -ExecutionPolicy Bypass -File \"" + ps1 + "\" -Lang " + PsLang + " -GuiAction " + actionName, Path.GetDirectoryName(ps1), _txtVerifyLog);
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

        private string FindFsr4AutoExe()
        {
            string c1 = Path.Combine(Engine.CustomRoot, "BC160_FSR4_Auto.exe");
            if (File.Exists(c1)) return c1;
            string c2 = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"Data\FSR4_Lite\BC160_FSR4_Auto.exe");
            if (File.Exists(c2)) return c2;
            if (_local != null && !string.IsNullOrEmpty(_local.InstallDir))
            {
                string c3 = Path.Combine(_local.InstallDir, @"Data\FSR4_Lite\BC160_FSR4_Auto.exe");
                if (File.Exists(c3)) return c3;
            }
            return null;
        }

        private async Task SwitchFsr4AutoModeAsync(string modeArg, string fallbackPsAction)
        {
            if (_isBusy) return;
            string autoExe = FindFsr4AutoExe();
            if (_local != null && _local.Fsr4AutoMode && !string.IsNullOrEmpty(autoExe) && _local.Fsr4ShortMode != "stock")
            {
                await RunFsr4AutoCmdAsync("--set-mode " + modeArg, fallbackPsAction);
                return;
            }
            await RunToolActionAsync(fallbackPsAction);
        }

        private async Task RunFsr4AutoCmdAsync(string autoArgs, string fallbackPsAction)
        {
            if (_isBusy) return;
            string autoExe = FindFsr4AutoExe();
            if (string.IsNullOrEmpty(autoExe))
            {
                if (!string.IsNullOrEmpty(fallbackPsAction)) { await RunToolActionAsync(fallbackPsAction); return; }
                MessageBox.Show("BC160_FSR4_Auto.exe не найден. Переустановите пакет драйвера.", "FSR 4 Авто-прокси", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _isBusy = true;
            SetToolsUiEnabled(false);
            _txtToolsLog.Clear();
            _lblToolsStatus.ForeColor = Theme.WarnAmber;
            _lblToolsStatus.Text = "Выполняется: BC160_FSR4_Auto " + autoArgs + "...";
            int code = -1;
            try
            {
                code = await Task.Run(() =>
                {
                    var psi = new ProcessStartInfo(autoExe, autoArgs)
                    {
                        WorkingDirectory       = Path.GetDirectoryName(autoExe),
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
                            BeginInvoke(new Action(() =>
                            {
                                _txtToolsLog.AppendText(line + "\r\n");
                                _txtToolsLog.SelectionStart = _txtToolsLog.TextLength;
                                _txtToolsLog.ScrollToCaret();
                            }));
                        };
                        p.OutputDataReceived += (s, e) => onLine(e.Data);
                        p.ErrorDataReceived  += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) onLine("[ERR] " + e.Data); };
                        p.BeginOutputReadLine();
                        p.BeginErrorReadLine();
                        p.WaitForExit(45000);
                        return p.ExitCode;
                    }
                });
            }
            catch (Exception ex) { _txtToolsLog.AppendText("[ERROR] " + ex.Message + "\r\n"); }
            finally
            {
                _isBusy = false;
                SetToolsUiEnabled(true);
            }
            RefreshLocalState();
            _lblToolsStatus.ForeColor = (code == 0) ? Theme.OkGreen : Theme.WarnAmber;
            _lblToolsStatus.Text = (code == 0) ? "[OK]" : ("[WARN] Exit " + code);
        }

        private async Task AddManualFsr4GameAsync()
        {
            if (_isBusy) return;
            using (var fbd = new FolderBrowserDialog { Description = "Выберите папку с .exe одиночной игры (для ручного включения FSR 4 / фикса UE5)" })
            {
                if (fbd.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                {
                    await RunFsr4AutoCmdAsync("--enable-game \"" + fbd.SelectedPath + "\"", null);
                }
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
            _btnCreateBackup = K(new FlatButton { IsPrimary = true, Location = new Point(12, 10), Size = new Size(165, 34) }, "btn_create_bak");
            _btnCreateBackup.Click += async (s, e) => await RunCreateBackupAsync("Manual backup");

            _btnRestoreBackup = K(new FlatButton { IsPrimary = false, Location = new Point(189, 10), Size = new Size(185, 34) }, "btn_restore_bak");
            _btnRestoreBackup.Click += async (s, e) => await RunRestoreSelectedAsync();

            _btnDeleteBackup = K(new FlatButton { IsPrimary = false, Location = new Point(386, 10), Size = new Size(105, 34) }, "btn_del_bak");
            _btnDeleteBackup.Click += (s, e) => DeleteSelectedBackup();

            _btnOpenBackupDir = K(new FlatButton { IsPrimary = false, Location = new Point(784, 10), Size = new Size(142, 34) }, "btn_open_dir");
            _btnOpenBackupDir.Click += (s, e) =>
            {
                string root = Engine.GetBackupsRoot();
                Directory.CreateDirectory(root);
                try { Process.Start("explorer.exe", root); } catch { }
            };

            bar.Controls.AddRange(new Control[] { _btnCreateBackup, _btnRestoreBackup, _btnDeleteBackup, _btnOpenBackupDir });

            // Backup Storage Settings Bar
            var cfgBar = new SharpPanel { Location = new Point(20, 82), Size = new Size(938, 52) };
            cfgBar.Controls.Add(K(new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(14, 18), AutoSize = true }, "lbl_bakdir"));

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

            _btnBrowseBackupDir = K(new FlatButton { IsPrimary = false, Location = new Point(554, 11), Size = new Size(92, 30) }, "btn_browse");
            _btnBrowseBackupDir.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog { SelectedPath = Engine.GetBackupsRoot() })
                {
                    if (fbd.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                    {
                        Engine.SetBackupsRoot(fbd.SelectedPath);
                        _txtBackupDir.Text = fbd.SelectedPath;
                        AppendBackupLog(fbd.SelectedPath);
                        RefreshBackupList();
                    }
                }
            };

            cfgBar.Controls.Add(K(new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(666, 18), AutoSize = true }, "lbl_maxbak"));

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
                _lblMaxBackupsVal.Text = (v <= 0) ? RLoc.T("no_limit") : v.ToString();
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

            var lblLog = K(new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(20, 412), AutoSize = true }, "lbl_backup_log");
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
                Text        = Engine.GetBackupsRoot()
            };
            ApplyDarkTheme(_txtBackupLog);
            logBox.Controls.Add(_txtBackupLog);

            _pageBackups.Controls.AddRange(new Control[] { bar, cfgBar, listHost, lblLog, logBox });
            Controls.Add(_pageBackups);
        }

        // =====================================================================
        // TAB 4: АУДИТ
        // =====================================================================
        private void BuildVerifyPage()
        {
            _pageVerify = new Panel { Location = new Point(1, 49), Size = new Size(Width - 2, Height - 50), BackColor = Theme.BgWindow, Visible = false };

            var bar = new SharpPanel { Location = new Point(20, 18), Size = new Size(938, 56) };
            _btnVerifyEac = K(new FlatButton { IsPrimary = true, Location = new Point(12, 11), Size = new Size(225, 34) }, "btn_verify_eac");
            _btnVerifyEac.Click += async (s, e) => await RunVerifyIntoBoxAsync("VerifyEac");

            _btnVerifyDiag = K(new FlatButton { IsPrimary = false, Location = new Point(249, 11), Size = new Size(230, 34) }, "btn_diag");
            _btnVerifyDiag.Click += async (s, e) => await RunVerifyIntoBoxAsync("CollectDiag");

            var btnToSend = K(new FlatButton { IsPrimary = false, Location = new Point(491, 11), Size = new Size(155, 34) }, "btn_send_log");
            btnToSend.Click += (s, e) => SwitchTab(6);

            var btnOpenLogs = K(new FlatButton { IsPrimary = false, Location = new Point(740, 11), Size = new Size(186, 34) }, "btn_open_logs");
            btnOpenLogs.Click += (s, e) =>
            {
                string ld = Path.Combine(Engine.CustomRoot, "Logs");
                Directory.CreateDirectory(ld);
                try { Process.Start("explorer.exe", ld); } catch { }
            };
            bar.Controls.AddRange(new Control[] { _btnVerifyEac, _btnVerifyDiag, btnToSend, btnOpenLogs });

            var box = new SharpPanel { Location = new Point(20, 86), Size = new Size(938, 474), BackColor = Theme.BgInput };
            _txtVerifyLog = K(new TextBox
            {
                Location    = new Point(12, 10),
                Size        = new Size(914, 454),
                Multiline   = true,
                ReadOnly    = true,
                ScrollBars  = ScrollBars.Vertical,
                BackColor   = Theme.BgInput,
                ForeColor   = Theme.TextPrimary,
                BorderStyle = BorderStyle.None,
                Font        = Theme.FontMono
            }, "verify_hint");
            ApplyDarkTheme(_txtVerifyLog);
            box.Controls.Add(_txtVerifyLog);

            _pageVerify.Controls.AddRange(new Control[] { bar, box });
            Controls.Add(_pageVerify);
        }

        // =====================================================================
        // TAB 5: СИСТЕМА
        // =====================================================================
        private void BuildSystemPage()
        {
            _pageSystem = new Panel { Location = new Point(1, 49), Size = new Size(Width - 2, Height - 50), BackColor = Theme.BgWindow, Visible = false };

            var card = new SharpPanel { Location = new Point(20, 18), Size = new Size(938, 486) };
            var lbl = K(new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(16, 14), AutoSize = true }, "lbl_sys_hdr");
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

            _btnRefreshSys = K(new FlatButton { IsPrimary = true, Location = new Point(20, 518), Size = new Size(180, 36) }, "btn_refresh");
            _btnRefreshSys.Click += (s, e) => RefreshLocalState();

            _btnOpenCustomDir = new FlatButton { Text = @"C:\AMD_UMD_CUSTOM", IsPrimary = false, Location = new Point(212, 518), Size = new Size(210, 36) };
            _btnOpenCustomDir.Click += (s, e) =>
            {
                Directory.CreateDirectory(Engine.CustomRoot);
                try { Process.Start("explorer.exe", Engine.CustomRoot); } catch { }
            };

            _pageSystem.Controls.AddRange(new Control[] { card, _btnRefreshSys, _btnOpenCustomDir });
            Controls.Add(_pageSystem);
        }

        // =====================================================================
        // TAB 6: ПОДДЕРЖКА (Multi-Chat Support Agent with Live Animations & Pop-ups)
        // =====================================================================
        private void BuildSendLogPage()
        {
            _pageSendLog = new Panel { Location = new Point(1, 49), Size = new Size(Width - 2, Height - 50), BackColor = Theme.BgWindow, Visible = false };

            // Left sidebar: Chats + Telegram contact + Export .txt (250 x 542)
            var cardLeft = new SharpPanel { Location = new Point(20, 18), Size = new Size(250, 542) };

            _btnAiNewChat = new FlatButton { Text = SLoc.T("new_chat"), IsPrimary = true, Location = new Point(12, 12), Size = new Size(226, 34) };
            _btnAiNewChat.Click += (s, e) => StartNewSupportChat();

            _lblChatsHdr = new Label { Text = SLoc.T("chats_hdr"), Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(12, 56), AutoSize = true, UseMnemonic = false };

            _chatHistoryList = new ChatHistoryListControl
            {
                Location = new Point(4, 78),
                Size     = new Size(242, 310),
                IsRu     = IsRu
            };
            _chatHistoryList.SessionSelected += id => SelectSupportChat(id);
            _chatHistoryList.SessionDeleted  += id => DeleteSupportChat(id);

            var sepBottom = new Panel { Location = new Point(12, 394), Size = new Size(226, 1), BackColor = Theme.Divider };

            _lblAiSysSummary = new Label
            {
                Text = "AMD BC-160",
                Font = Theme.FontSmall,
                ForeColor = Theme.TextMuted,
                Location = new Point(12, 402),
                Size = new Size(226, 28),
                UseMnemonic = false
            };

            var lblTg = K(new Label { Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, Location = new Point(12, 434), AutoSize = true }, "lbl_tg");
            var tgBox = new SharpPanel { Location = new Point(12, 452), Size = new Size(226, 28), BackColor = Theme.BgInput };
            _txtContact = new TextBox
            {
                Location    = new Point(8, 5),
                Size        = new Size(210, 19),
                BackColor   = Theme.BgInput,
                ForeColor   = Theme.TextPrimary,
                BorderStyle = BorderStyle.None,
                Font        = Theme.FontBody,
                Text        = ""
            };
            tgBox.Controls.Add(_txtContact);

            _btnSaveLog = K(new FlatButton { IsPrimary = false, Location = new Point(12, 492), Size = new Size(226, 34) }, "btn_save_txt");
            _btnSaveLog.Click += async (s, e) => await RunSaveLocalLogOnlyAsync();

            cardLeft.Controls.AddRange(new Control[] { _btnAiNewChat, _lblChatsHdr, _chatHistoryList, sepBottom, _lblAiSysSummary, lblTg, tgBox, _btnSaveLog });

            // Right main animated chat workspace (674 x 542)
            var cardRight = new SharpPanel { Location = new Point(284, 18), Size = new Size(674, 542) };

            _lblChatHdr = new Label { Text = SLoc.T("chat_hdr"), Font = Theme.FontSection, ForeColor = Theme.TextPrimary, Location = new Point(16, 13), AutoSize = true, UseMnemonic = false };
            _btnAiPrivacy = new FlatButton
            {
                Text      = SLoc.T("privacy_btn"),
                Font      = Theme.FontSmall,
                Location  = new Point(268, 8),
                Size      = new Size(156, 24),
                IsPrimary = false
            };
            _btnAiPrivacy.Click += (s, e) =>
            {
                using (var dlg = new SupportPrivacyDialog())
                    dlg.ShowDialog(this);
            };
            _lblAiStatus = new Label
            {
                Text      = SLoc.T("online"),
                Font      = Theme.FontSmall,
                ForeColor = Theme.OkGreen,
                Location  = new Point(432, 12),
                Size      = new Size(226, 18),
                TextAlign = ContentAlignment.MiddleRight,
                UseMnemonic = false
            };

            _aiChatBox = new SharpPanel { Location = new Point(14, 38), Size = new Size(646, 408), BackColor = Color.FromArgb(16, 16, 18) };
            _chatFeed = new ChatFeedControl
            {
                Location = new Point(1, 1),
                Size     = new Size(644, 406),
                Anchor   = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                IsRu     = IsRu
            };
            _chatFeed.QuickPromptClicked += async prompt =>
            {
                if (_aiBusy) return;
                _txtAiInput.Text = prompt;
                await SendAiUserMessageAsync();
            };
            _chatFeed.TextCopied += msg => ShowSupportPopup(SLoc.T("copied"), msg, Theme.OkGreen);
            _aiChatBox.Controls.Add(_chatFeed);

            // Inline confirmation strip for proposed system fixes
            _pnlFixConfirm = new SharpPanel
            {
                Location    = new Point(14, 344),
                Size        = new Size(646, 102),
                BackColor   = Color.FromArgb(26, 22, 24),
                BorderColor = Theme.AmdRed,
                LeftAccent  = Theme.AmdRed,
                Visible     = false
            };
            _lblFixConfirmTitle = new Label
            {
                Font      = Theme.FontBodyBold,
                ForeColor = Theme.WarnAmber,
                Location  = new Point(14, 8),
                Size      = new Size(618, 18),
                UseMnemonic = false
            };
            _lblFixConfirmBody = new Label
            {
                Font      = Theme.FontSmall,
                ForeColor = Theme.TextPrimary,
                Location  = new Point(14, 27),
                Size      = new Size(618, 36),
                UseMnemonic = false
            };
            _btnFixApply = new FlatButton { Text = SLoc.T("apply_fix"), IsPrimary = true, Location = new Point(14, 66), Size = new Size(196, 28) };
            _btnFixApply.Click += async (s, e) => await ApplyPendingFixesAsync();
            _btnFixSkip = new FlatButton { Text = SLoc.T("skip_fix"), IsPrimary = false, Location = new Point(220, 66), Size = new Size(130, 28) };
            _btnFixSkip.Click += (s, e) => CancelPendingFixes();
            _pnlFixConfirm.Controls.AddRange(new Control[] { _lblFixConfirmTitle, _lblFixConfirmBody, _btnFixApply, _btnFixSkip });

            var inputBox = new SharpPanel { Location = new Point(14, 456), Size = new Size(518, 72), BackColor = Theme.BgInput };
            _txtAiInput = new TextBox
            {
                Location    = new Point(10, 8),
                Size        = new Size(498, 56),
                Multiline   = true,
                ScrollBars  = ScrollBars.Vertical,
                BackColor   = Theme.BgInput,
                ForeColor   = Theme.TextPrimary,
                BorderStyle = BorderStyle.None,
                Font        = Theme.FontBody
            };
            _txtAiInput.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter && !e.Shift)
                {
                    e.SuppressKeyPress = true;
                    await SendAiUserMessageAsync();
                }
            };
            ApplyDarkTheme(_txtAiInput);
            inputBox.Controls.Add(_txtAiInput);

            _btnAiSend = new FlatButton { Text = SLoc.T("send"), IsPrimary = true, Location = new Point(542, 456), Size = new Size(118, 72) };
            _btnAiSend.Click += async (s, e) => await SendAiUserMessageAsync();

            _supportToast = new SupportToastPopup();

            cardRight.Controls.AddRange(new Control[] { _lblChatHdr, _btnAiPrivacy, _lblAiStatus, _aiChatBox, _pnlFixConfirm, inputBox, _btnAiSend, _supportToast });

            _pageSendLog.Controls.Add(cardLeft);
            _pageSendLog.Controls.Add(cardRight);
            Controls.Add(_pageSendLog);

            LoadSupportChats();
        }

        private void RefreshSupportLocalization()
        {
            if (_btnAiNewChat != null) { _btnAiNewChat.Text = SLoc.T("new_chat"); _btnAiNewChat.Invalidate(); }
            if (_lblChatsHdr != null)  _lblChatsHdr.Text = SLoc.T("chats_hdr");
            if (_lblChatHdr != null)   _lblChatHdr.Text = SLoc.T("chat_hdr");
            if (_btnAiPrivacy != null) { _btnAiPrivacy.Text = SLoc.T("privacy_btn"); _btnAiPrivacy.Invalidate(); }
            if (_btnAiSend != null)    { _btnAiSend.Text = SLoc.T("send"); _btnAiSend.Invalidate(); }
            if (_btnFixApply != null)  { _btnFixApply.Text = SLoc.T("apply_fix"); _btnFixApply.Invalidate(); }
            if (_btnFixSkip != null)   { _btnFixSkip.Text = SLoc.T("skip_fix"); _btnFixSkip.Invalidate(); }
            if (_lblAiStatus != null && !_aiBusy)
            {
                _lblAiStatus.ForeColor = Theme.OkGreen;
                _lblAiStatus.Text = SLoc.T("online");
            }
            if (_chatFeed != null) { _chatFeed.IsRu = IsRu; _chatFeed.NotifyEntriesChanged(false); }
            if (_chatHistoryList != null) { _chatHistoryList.IsRu = IsRu; _chatHistoryList.Invalidate(); }
        }

        private void ShowSupportPopup(string title, string body, Color accent, bool alsoTray = false)
        {
            if (_supportToast != null && !_supportToast.IsDisposed && _supportToast.Parent != null)
            {
                _supportToast.ShowToast(_supportToast.Parent, title, body, accent);
            }
            if (alsoTray && _tray != null && (!Visible || WindowState == FormWindowState.Minimized))
            {
                try { _tray.ShowBalloonTip(3500, title, body, ToolTipIcon.Info); } catch { }
            }
        }

        private void LoadSupportChats()
        {
            _chatSessions = SupportChatStore.LoadAll();
            StartNewSupportChat();
        }

        private void StartNewSupportChat()
        {
            if (_aiBusy) return;
            _activeChat = new SupportChatSession
            {
                Id        = Guid.NewGuid().ToString("N"),
                Title     = SLoc.T("new_dialog"),
                UpdatedAt = DateTime.Now.ToString("HH:mm"),
                Status    = "active"
            };
            _aiPendingFixes.Clear();
            _aiSnapshot = "";
            _aiCachedFullDiag = "";
            HideFixConfirmBanner();
            if (_chatFeed != null)
            {
                _chatFeed.SetThinking(false);
                _chatFeed.SetEntries(_activeChat.UiEntries, true);
            }
            if (_chatHistoryList != null)
                _chatHistoryList.SetSessions(_chatSessions, _activeChat.Id);
            if (_lblAiStatus != null)
            {
                _lblAiStatus.ForeColor = Theme.OkGreen;
                _lblAiStatus.Text = SLoc.T("online");
            }
        }

        private void SelectSupportChat(string id)
        {
            if (_aiBusy) return;
            foreach (var s in _chatSessions)
            {
                if (string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    _activeChat = s;
                    _aiPendingFixes.Clear();
                    HideFixConfirmBanner();
                    if (_chatFeed != null)
                    {
                        _chatFeed.SetThinking(false);
                        _chatFeed.SetEntries(_activeChat.UiEntries, true);
                    }
                    if (_chatHistoryList != null)
                        _chatHistoryList.SetSessions(_chatSessions, _activeChat.Id);
                    return;
                }
            }
        }

        private void DeleteSupportChat(string id)
        {
            if (_aiBusy) return;
            _chatSessions.RemoveAll(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
            SupportChatStore.SaveAll(_chatSessions);
            if (_activeChat != null && string.Equals(_activeChat.Id, id, StringComparison.OrdinalIgnoreCase))
                StartNewSupportChat();
            else if (_chatHistoryList != null)
                _chatHistoryList.SetSessions(_chatSessions, _activeChat != null ? _activeChat.Id : "");
        }

        private void EnsureActiveChatInHistory(string firstText)
        {
            if (_activeChat == null) StartNewSupportChat();
            if (string.IsNullOrEmpty(_activeChat.FirstUserIssue))
            {
                _activeChat.FirstUserIssue = firstText;
                string shortTitle = firstText.Replace("\r", " ").Replace("\n", " ").Trim();
                if (shortTitle.Length > 34) shortTitle = shortTitle.Substring(0, 34) + "…";
                _activeChat.Title = shortTitle;
            }
            _activeChat.UpdatedAt = DateTime.Now.ToString("HH:mm");
            int idx = _chatSessions.FindIndex(x => x.Id == _activeChat.Id);
            if (idx >= 0) _chatSessions.RemoveAt(idx);
            _chatSessions.Insert(0, _activeChat);
            SupportChatStore.SaveAll(_chatSessions);
            if (_chatHistoryList != null)
                _chatHistoryList.SetSessions(_chatSessions, _activeChat.Id);
        }

        private void ShowFixConfirmBanner(List<AiProposedFix> fixes)
        {
            _aiPendingFixes = fixes ?? new List<AiProposedFix>();
            if (_aiPendingFixes.Count == 0) { HideFixConfirmBanner(); return; }

            var sb = new StringBuilder();
            for (int i = 0; i < _aiPendingFixes.Count; i++)
            {
                var f = _aiPendingFixes[i];
                if (i > 0) sb.Append("  •  ");
                sb.Append(f.Title);
                if (!string.IsNullOrWhiteSpace(f.Reason)) sb.Append(" — " + f.Reason);
            }

            _lblFixConfirmTitle.Text = SLoc.F("confirm_hdr", _aiPendingFixes.Count);
            _lblFixConfirmBody.Text = sb.ToString();
            _aiChatBox.Size = new Size(646, 298);
            _pnlFixConfirm.Visible = true;
            _pnlFixConfirm.BringToFront();
            if (_supportToast != null) _supportToast.BringToFront();
            if (_chatFeed != null) _chatFeed.ScrollToBottom();
        }

        private void HideFixConfirmBanner()
        {
            if (_pnlFixConfirm != null) _pnlFixConfirm.Visible = false;
            if (_aiChatBox != null) _aiChatBox.Size = new Size(646, 408);
        }

        private void SetAiUiBusy(bool busy, string statusText = "", Color? statusColor = null)
        {
            _aiBusy = busy;
            if (_btnAiSend != null) _btnAiSend.Enabled = !busy;
            if (_btnAiNewChat != null) _btnAiNewChat.Enabled = !busy;
            if (_btnSaveLog != null) _btnSaveLog.Enabled = !busy;
            if (_btnFixApply != null) _btnFixApply.Enabled = !busy;
            if (_btnFixSkip != null) _btnFixSkip.Enabled = !busy;
            if (_txtAiInput != null) _txtAiInput.Enabled = !busy;
            if (!string.IsNullOrEmpty(statusText) && _lblAiStatus != null)
            {
                _lblAiStatus.ForeColor = statusColor.HasValue ? statusColor.Value : Theme.TextSecondary;
                _lblAiStatus.Text = statusText;
            }
        }

        private async Task SendAiUserMessageAsync()
        {
            if (_aiBusy) return;
            string userText = _txtAiInput != null ? _txtAiInput.Text.Trim() : "";
            if (string.IsNullOrWhiteSpace(userText)) return;

            _txtAiInput.Text = "";
            HideFixConfirmBanner();
            _aiPendingFixes.Clear();

            EnsureActiveChatInHistory(userText);
            _activeChat.UiEntries.Add(new UiChatEntry
            {
                Kind         = "user",
                Title        = SLoc.T("you"),
                Text         = userText,
                Timestamp    = DateTime.Now.ToString("HH:mm"),
                AnimProgress = 0f
            });
            _activeChat.ApiHistory.Add(new AiChatMsg { Role = "user", Text = userText });
            _chatFeed.NotifyEntriesChanged(true);

            await RunAiAgentLoopAsync();
        }

        private async Task RunAiAgentLoopAsync()
        {
            SetAiUiBusy(true, SLoc.T("checking"), Theme.WarnAmber);
            try
            {
                if (_remote == null || (_remote.AiSupportUrls.Count == 0 && _remote.LogUploadUrls.Count == 0))
                {
                    try { _remote = await Task.Run(() => Engine.FetchManifest(_local ?? Engine.CollectLocalStatus())); }
                    catch { }
                }

                if (string.IsNullOrEmpty(_aiSnapshot))
                {
                    _chatFeed.SetThinking(true, SLoc.T("snap_reading"));
                    _aiSnapshot = await Task.Run(() => AiAgentToolbox.BuildCompactSystemSnapshot(_local));
                }

                var endpoints = AiSupportClient.ResolveEndpoints(_remote);

                // Up to 3 automatic agent read-tool rounds per user message
                for (int round = 0; round < 4; round++)
                {
                    _chatFeed.SetThinking(true, round == 0 ? SLoc.T("thinking") : SLoc.T("diag_processing"));
                    SetAiUiBusy(true, SLoc.T("analyzing"), Theme.WarnAmber);

                    AiTurnResult turn = await Task.Run(() => AiSupportClient.SendTurn(endpoints, Loc.Current, _aiSnapshot, _activeChat.ApiHistory));

                    if (!turn.Ok)
                    {
                        _chatFeed.SetThinking(false);
                        _activeChat.UiEntries.Add(new UiChatEntry
                        {
                            Kind         = "assistant",
                            Title        = SLoc.T("support_name"),
                            Text         = turn.Error + "\r\n" + SLoc.T("save_fallback"),
                            Status       = "error",
                            Timestamp    = DateTime.Now.ToString("HH:mm"),
                            AnimProgress = 0f,
                            VisibleChars = 0
                        });
                        _chatFeed.NotifyEntriesChanged(true);
                        ShowSupportPopup(SLoc.T("conn_err_t"), turn.Error, Theme.AmdRed);
                        SetAiUiBusy(false, SLoc.T("offline"), Theme.AmdRed);
                        return;
                    }

                    // Store assistant reply in API history
                    if (!string.IsNullOrWhiteSpace(turn.Reply))
                        _activeChat.ApiHistory.Add(new AiChatMsg { Role = "assistant", Text = turn.Reply });

                    // AUTOMATIC AGENTIC READ TOOLS (with live animated progress card!)
                    if (turn.ReadTools != null && turn.ReadTools.Count > 0 && round < 3)
                    {
                        _chatFeed.SetThinking(false);
                        var actEntry = new UiChatEntry
                        {
                            Kind         = "activity",
                            Title        = SLoc.T("running_diag"),
                            Status       = "running",
                            Timestamp    = DateTime.Now.ToString("HH:mm"),
                            AnimProgress = 0f
                        };
                        foreach (var call in turn.ReadTools)
                            actEntry.Steps.Add("RUN|" + AiAgentToolbox.DescribeReadTool(call.Name));
                        _activeChat.UiEntries.Add(actEntry);
                        _chatFeed.NotifyEntriesChanged(true);

                        var toolResults = new StringBuilder();
                        toolResults.AppendLine("[TOOL_RESULTS]");
                        for (int ti = 0; ti < turn.ReadTools.Count; ti++)
                        {
                            var call = turn.ReadTools[ti];
                            string desc = AiAgentToolbox.DescribeReadTool(call.Name);
                            SetAiUiBusy(true, "● " + desc + "...", Theme.WarnAmber);

                            string cachedCopy = _aiCachedFullDiag;
                            string resText = await Task.Run(() => AiAgentToolbox.ExecuteReadTool(call, _local, PsLang, ref cachedCopy));
                            _aiCachedFullDiag = cachedCopy;

                            bool isErr = resText.StartsWith("[tool error");
                            actEntry.Steps[ti] = (isErr ? "ERR|" : "OK|") + desc;
                            _chatFeed.NotifyEntriesChanged(true);

                            toolResults.AppendLine("--- TOOL: " + call.Name + " ---");
                            toolResults.AppendLine(resText);
                        }
                        toolResults.AppendLine("[/TOOL_RESULTS]");

                        actEntry.Status = "done";
                        actEntry.Title  = SLoc.T("diag_done");
                        _chatFeed.NotifyEntriesChanged(true);

                        _activeChat.ApiHistory.Add(new AiChatMsg { Role = "user", Text = toolResults.ToString() });
                        continue;
                    }

                    // Final visible assistant bubble for this turn
                    _chatFeed.SetThinking(false);

                    string bubbleTitle = SLoc.T("support_name");
                    if (turn.Status == "resolved")
                    {
                        bubbleTitle = SLoc.T("support_resolved");
                        _activeChat.Status = "resolved";
                    }
                    else if (turn.Status == "not_driver")
                    {
                        bubbleTitle = SLoc.T("support_not_driver");
                        _activeChat.Status = "not_driver";
                    }
                    else if (turn.Status == "escalate_driver")
                    {
                        bubbleTitle = SLoc.T("support_driver_bug");
                    }

                    if (!string.IsNullOrWhiteSpace(turn.Reply))
                    {
                        _activeChat.UiEntries.Add(new UiChatEntry
                        {
                            Kind         = "assistant",
                            Title        = bubbleTitle,
                            Text         = turn.Reply,
                            Status       = turn.Status,
                            Timestamp    = DateTime.Now.ToString("HH:mm"),
                            AnimProgress = 0f,
                            VisibleChars = 0
                        });
                        _chatFeed.NotifyEntriesChanged(true);
                    }

                    _activeChat.UpdatedAt = DateTime.Now.ToString("HH:mm");
                    SupportChatStore.SaveAll(_chatSessions);
                    if (_chatHistoryList != null) _chatHistoryList.SetSessions(_chatSessions, _activeChat.Id);

                    // Pop-up notifications for key outcomes
                    if (turn.ProposedFixes != null && turn.ProposedFixes.Count > 0)
                    {
                        ShowFixConfirmBanner(turn.ProposedFixes);
                        ShowSupportPopup(SLoc.T("fix_found_t"), SLoc.T("fix_found_b"), Theme.WarnAmber, true);
                        SetAiUiBusy(false, SLoc.T("await_confirm"), Theme.WarnAmber);
                        return;
                    }

                    if (turn.Escalation != null && turn.Escalation.ShouldEscalate && !_activeChat.Escalated)
                    {
                        await EscalateToTelegramAsync(turn.Escalation);
                        return;
                    }

                    if (turn.Status == "not_driver")
                        ShowSupportPopup(SLoc.T("not_drv_t"), SLoc.T("not_drv_b"), Theme.WarnAmber, true);
                    else if (turn.Status == "resolved")
                        ShowSupportPopup(SLoc.T("resolved_t"), SLoc.T("resolved_b"), Theme.OkGreen, true);

                    SetAiUiBusy(false, SLoc.T("online"), Theme.OkGreen);
                    return;
                }

                _chatFeed.SetThinking(false);
                SetAiUiBusy(false, SLoc.T("online"), Theme.OkGreen);
            }
            catch (Exception ex)
            {
                _chatFeed.SetThinking(false);
                _activeChat.UiEntries.Add(new UiChatEntry
                {
                    Kind         = "assistant",
                    Title        = SLoc.T("error_st"),
                    Text         = ex.Message,
                    Status       = "error",
                    Timestamp    = DateTime.Now.ToString("HH:mm"),
                    AnimProgress = 0f
                });
                _chatFeed.NotifyEntriesChanged(true);
                ShowSupportPopup(SLoc.T("error_st"), ex.Message, Theme.AmdRed);
                SetAiUiBusy(false, SLoc.T("error_st"), Theme.AmdRed);
            }
        }

        private async Task ApplyPendingFixesAsync()
        {
            if (_aiBusy || _aiPendingFixes == null || _aiPendingFixes.Count == 0) return;
            var toRun = new List<AiProposedFix>(_aiPendingFixes);
            _aiPendingFixes.Clear();
            HideFixConfirmBanner();

            SetAiUiBusy(true, SLoc.T("applying"), Theme.WarnAmber);
            var actEntry = new UiChatEntry
            {
                Kind         = "activity",
                Title        = SLoc.T("applying_fixes"),
                Status       = "running",
                Timestamp    = DateTime.Now.ToString("HH:mm"),
                AnimProgress = 0f
            };
            foreach (var fx in toRun) actEntry.Steps.Add("RUN|" + fx.Title);
            _activeChat.UiEntries.Add(actEntry);
            _chatFeed.NotifyEntriesChanged(true);

            var sb = new StringBuilder();
            sb.AppendLine("[FIX_RESULTS]");
            int okCount = 0;

            try
            {
                for (int i = 0; i < toRun.Count; i++)
                {
                    var fix = toRun[i];
                    bool ok = false;
                    string outTxt = await Task.Run(() => AiAgentToolbox.ExecuteFixTool(fix, _local, PsLang, out ok));
                    if (ok) okCount++;
                    _activeChat.FixesTried.Add(fix.Name + (ok ? ":OK" : ":ERR"));
                    actEntry.Steps[i] = (ok ? "OK|" : "ERR|") + fix.Title;
                    _chatFeed.NotifyEntriesChanged(true);
                    sb.AppendLine("--- FIX: " + fix.Name + " (ok=" + ok + ") ---");
                    sb.AppendLine(outTxt);
                }
                sb.AppendLine("[/FIX_RESULTS]");

                actEntry.Status = "done";
                actEntry.Title  = (okCount == toRun.Count) ? SLoc.T("fixes_applied") : SLoc.T("fixes_warn");
                _chatFeed.NotifyEntriesChanged(true);

                ShowSupportPopup(
                    actEntry.Title,
                    SLoc.F("fixes_count", okCount, toRun.Count),
                    okCount == toRun.Count ? Theme.OkGreen : Theme.WarnAmber, true);

                RefreshLocalState();
                _aiSnapshot = await Task.Run(() => AiAgentToolbox.BuildCompactSystemSnapshot(_local));
                _activeChat.ApiHistory.Add(new AiChatMsg { Role = "user", Text = sb.ToString() });
                SupportChatStore.SaveAll(_chatSessions);
            }
            catch (Exception ex)
            {
                actEntry.Status = "done";
                actEntry.Steps.Add("ERR|" + ex.Message);
                _chatFeed.NotifyEntriesChanged(true);
                ShowSupportPopup(SLoc.T("error_st"), ex.Message, Theme.AmdRed);
                SetAiUiBusy(false, SLoc.T("error_st"), Theme.AmdRed);
                return;
            }

            await RunAiAgentLoopAsync();
        }

        private void CancelPendingFixes()
        {
            if (_aiBusy) return;
            _aiPendingFixes.Clear();
            HideFixConfirmBanner();
            _activeChat.ApiHistory.Add(new AiChatMsg { Role = "user", Text = "[USER_ACTION] User declined the proposed fixes." });
            ShowSupportPopup(SLoc.T("skipped_t"), SLoc.T("skipped_b"), Theme.TextSecondary);
            SetAiUiBusy(false, SLoc.T("online"), Theme.OkGreen);
        }

        private async Task EscalateToTelegramAsync(AiEscalation esc)
        {
            SetAiUiBusy(true, SLoc.T("sending_report"), Theme.WarnAmber);
            var actEntry = new UiChatEntry
            {
                Kind         = "activity",
                Title        = SLoc.T("sending_report"),
                Status       = "running",
                Timestamp    = DateTime.Now.ToString("HH:mm"),
                AnimProgress = 0f
            };
            actEntry.Steps.Add("RUN|" + SLoc.T("esc_step_build"));
            actEntry.Steps.Add("RUN|" + SLoc.T("esc_step_send"));
            _activeChat.UiEntries.Add(actEntry);
            _chatFeed.NotifyEntriesChanged(true);

            try
            {
                string contact = _txtContact != null ? _txtContact.Text.Trim() : "";
                string cat     = !string.IsNullOrWhiteSpace(esc.Category) ? esc.Category : "Other";
                string verdict = !string.IsNullOrWhiteSpace(esc.DriverVerdict) ? esc.DriverVerdict : "Подозрение на проблему драйвера BC-160";
                string susp    = !string.IsNullOrWhiteSpace(esc.Suspicion) ? esc.Suspicion : "";
                string tried   = !string.IsNullOrWhiteSpace(esc.FixesTried) ? esc.FixesTried : string.Join(", ", _activeChat.FixesTried.ToArray());

                string fullReport = _aiCachedFullDiag;
                if (string.IsNullOrWhiteSpace(fullReport))
                {
                    fullReport = await Task.Run(() => Engine.BuildDiagnosticReport(cat, contact, _activeChat.FirstUserIssue, true, true));
                    _aiCachedFullDiag = fullReport;
                }
                actEntry.Steps[0] = "OK|" + SLoc.T("esc_step_build_ok");
                _chatFeed.NotifyEntriesChanged(true);

                string logDir = Path.Combine(Engine.CustomRoot, "Logs");
                Directory.CreateDirectory(logDir);
                string fileName = "BC160_AI_Report_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt";
                string filePath = Path.Combine(logDir, fileName);
                File.WriteAllText(filePath, fullReport, new UTF8Encoding(true));

                var relayUrls = (_remote != null && _remote.LogUploadUrls != null && _remote.LogUploadUrls.Count > 0)
                    ? _remote.LogUploadUrls
                    : new List<string> { "https://bc160-log-relay.vercel.app/api/upload" };

                await Task.Run(() => Engine.UploadLogToRelay(
                    relayUrls, cat, contact, _activeChat.FirstUserIssue, filePath,
                    "ai_support", verdict, susp, tried));

                actEntry.Steps[1] = "OK|" + SLoc.T("esc_step_send_ok");
                actEntry.Status = "done";
                actEntry.Title  = SLoc.T("sent_dev");

                _activeChat.Escalated = true;
                _activeChat.Status = "escalated";
                _activeChat.UiEntries.Add(new UiChatEntry
                {
                    Kind         = "assistant",
                    Title        = SLoc.T("sent_dev"),
                    Text         = SLoc.T("sum_lbl") + verdict + "\r\n" +
                                   (string.IsNullOrWhiteSpace(susp) ? "" : (SLoc.T("susp_lbl") + susp + "\r\n")) +
                                   SLoc.T("local_copy_lbl") + filePath + "`",
                    Status       = "resolved",
                    Timestamp    = DateTime.Now.ToString("HH:mm"),
                    AnimProgress = 0f,
                    VisibleChars = 0
                });
                _chatFeed.NotifyEntriesChanged(true);
                SupportChatStore.SaveAll(_chatSessions);
                if (_chatHistoryList != null) _chatHistoryList.SetSessions(_chatSessions, _activeChat.Id);

                ShowSupportPopup(SLoc.T("sent_dev"), SLoc.T("sent_dev_body"), Theme.OkGreen, true);
                SetAiUiBusy(false, SLoc.T("escalated_st"), Theme.OkGreen);
            }
            catch (Exception ex)
            {
                actEntry.Steps[1] = "ERR|" + ex.Message;
                actEntry.Status = "done";
                _chatFeed.NotifyEntriesChanged(true);
                ShowSupportPopup(SLoc.T("upload_err_t"), ex.Message, Theme.AmdRed);
                SetAiUiBusy(false, SLoc.T("error_st"), Theme.AmdRed);
            }
        }

        private async Task RunSaveLocalLogOnlyAsync()
        {
            if (_aiBusy) return;
            SetAiUiBusy(true, SLoc.T("checking"), Theme.WarnAmber);
            try
            {
                string contact = _txtContact != null ? _txtContact.Text.Trim() : "";
                string desc = (_activeChat != null && !string.IsNullOrWhiteSpace(_activeChat.FirstUserIssue)) ? _activeChat.FirstUserIssue : "Local diagnostic export";
                string report = await Task.Run(() => Engine.BuildDiagnosticReport("Local Export", contact, desc, true, true));
                _aiCachedFullDiag = report;

                string logDir = Path.Combine(Engine.CustomRoot, "Logs");
                Directory.CreateDirectory(logDir);
                string fileName = "BC160_Report_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt";
                string filePath = Path.Combine(logDir, fileName);
                File.WriteAllText(filePath, report, new UTF8Encoding(true));

                string deskPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), fileName);
                try { File.Copy(filePath, deskPath, true); filePath = deskPath; } catch { }

                ShowSupportPopup(SLoc.T("saved_t"), fileName, Theme.OkGreen);
                Process.Start("explorer.exe", "/select,\"" + filePath + "\"");
                SetAiUiBusy(false, SLoc.T("online"), Theme.OkGreen);
            }
            catch (Exception ex)
            {
                ShowSupportPopup(SLoc.T("error_st"), ex.Message, Theme.AmdRed);
                SetAiUiBusy(false, SLoc.T("error_st"), Theme.AmdRed);
            }
        }

        // =====================================================================
        // TAB 7: ЯЗЫКИ / LANGUAGES
        // =====================================================================
        private void BuildLanguagePage()
        {
            _pageLang = new Panel { Location = new Point(1, 49), Size = new Size(Width - 2, Height - 50), BackColor = Theme.BgWindow, Visible = false };

            var card = new SharpPanel { Location = new Point(20, 18), Size = new Size(938, 542) };
            card.Controls.Add(K(new Label { Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Location = new Point(20, 18), AutoSize = true }, "lang_header"));
            card.Controls.Add(K(new Label { Font = Theme.FontBody, ForeColor = Theme.TextSecondary, Location = new Point(20, 42), Size = new Size(898, 22) }, "lang_sub"));

            _lblLangActive = new Label { Font = Theme.FontBodyBold, ForeColor = Theme.OkGreen, Location = new Point(20, 72), Size = new Size(898, 22), UseMnemonic = false };
            card.Controls.Add(_lblLangActive);
            card.Controls.Add(new Panel { Location = new Point(20, 102), Size = new Size(898, 1), BackColor = Theme.Divider });

            int cols = 3;
            int btnW = 286;
            int btnH = 54;
            int gapX = 20;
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

            _pageLang.Controls.Add(card);
            Controls.Add(_pageLang);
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
            try { _local = Engine.CollectLocalStatus(); }
            catch { if (_local == null) _local = new LocalStatus(); }
            if (_txtInstallDir != null) _txtInstallDir.Text = GetTargetInstallDir();

            _kvConfigPanel.SuspendLayout();
            _kvConfigPanel.Controls.Clear();
            AddKvRow(_kvConfigPanel, Loc.T("ver_pkg"),  "v" + _local.PackageVersion, 0);
            AddKvRow(_kvConfigPanel, Loc.T("ver_ed"),   _local.Edition, 1);
            AddKvRow(_kvConfigPanel, Loc.T("ver_kmd"),  _local.KernelLabel, 2);
            AddKvRow(_kvConfigPanel, Loc.T("ver_umd"),  _local.UmdVersion, 3);
            AddKvRow(_kvConfigPanel, Loc.T("ver_fsr"),  _local.Fsr4Mode, 4, _local.Fsr4Mode.Contains("FSR 4") ? Theme.OkGreen : Theme.TextPrimary);
            AddKvRow(_kvConfigPanel, Loc.T("ver_key"),  string.IsNullOrEmpty(_local.BcKeyIndex) ? Loc.T("val_notinst") : ("BC-160 [" + _local.BcKeyIndex + "]"), 5);
            AddKvRow(_kvConfigPanel, Loc.T("ver_sppt"), _local.SpptBytes >= 1000 ? (_local.SpptBytes + " B") : "VBIOS", 6);
            AddKvRow(_kvConfigPanel, Loc.T("ver_dp"),   _local.HybridModeActive ? "Hybrid" : (_local.DceVm == 1 ? "Mini-DP (DCEVM)" : "Standard"), 7, Theme.OkGreen);
            _kvConfigPanel.ResumeLayout(true);
            _kvConfigPanel.Invalidate(true);

            if (_lblAiSysSummary != null)
            {
                string topo = _local.HybridModeActive ? "Hybrid" : (_local.DceVm == 1 ? "Mini-DP" : "Standard");
                _lblAiSysSummary.Text = "v" + _local.PackageVersion + " | KMD " + _local.DriverVer + "\r\n" + topo + " | " + _local.Fsr4Mode;
            }

            var sb = new StringBuilder();
            sb.AppendLine("  GPU              : " + _local.DriverDesc);
            sb.AppendLine("  Registry         : HKLM\\" + _local.BcKeyPath);
            sb.AppendLine("  WHQL KMD         : " + _local.DriverVer + " (" + _local.KernelLabel + ")");
            sb.AppendLine("  INF              : " + _local.InfPath);
            sb.AppendLine("  DriverStore      : " + _local.DriverStoreDir);
            sb.AppendLine("  Package          : v" + _local.PackageVersion + " (" + _local.Edition + ")");
            sb.AppendLine("  UMD              : " + _local.UmdVersion);
            sb.AppendLine("  FSR 4            : " + _local.Fsr4Mode);
            sb.AppendLine("  SPPT             : " + (_local.SpptBytes >= 1000 ? (_local.SpptBytes + " B") : "VBIOS"));
            sb.AppendLine("  Flags            : DceVm=" + (_local.DceVm >= 0 ? _local.DceVm.ToString() : "-") + " | BACO=" + (_local.BacoSupport >= 0 ? _local.BacoSupport.ToString() : "-") + " | GfxOff=" + (_local.GfxOffControl >= 0 ? _local.GfxOffControl.ToString() : "-") + " | BackStore=" + (_local.BackingStore >= 0 ? _local.BackingStore.ToString() : "-") + " | KMD_Tdr=" + (_local.KmdTdrDelay >= 0 ? _local.KmdTdrDelay.ToString() : "-"));
            if (!string.IsNullOrEmpty(_local.LegacyNvidia))
                sb.AppendLine("  [!] NVIDIA <470  : " + _local.LegacyNvidia);
            sb.AppendLine("  Mini-DP Audio    : " + (_local.DpAudioUnlocked ? Loc.T("val_unlocked") : Loc.T("val_hidden")));
            sb.AppendLine("  Desktop Menu     : " + (Engine.IsDesktopMenuEnabled() ? Loc.T("on") : Loc.T("off")));
            sb.AppendLine("  Backups          : " + Engine.GetBackupsRoot() + " (" + (Engine.GetMaxBackups() == 0 ? RLoc.T("no_limit") : Engine.GetMaxBackups().ToString()) + ")");
            sb.AppendLine("  Autostart        : " + (Engine.IsAutostartEnabled() ? Loc.T("on") : Loc.T("off")));
            sb.AppendLine("  7-Zip            : " + (Engine.Find7zExe() ?? "-"));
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
                _lblUpdBannerTitle.Text = Loc.T("upd_checking");
                _lblUpdProgress.Text = "update_manifest.json...";
            }

            var manifest = await Task.Run(() => Engine.FetchManifest(_local));
            _remote = manifest;

            if (!string.IsNullOrEmpty(manifest.ErrorMessage))
            {
                if (!fromBackground)
                {
                    _cardUpdate.LeftAccent = Theme.WarnAmber;
                    _cardUpdate.Invalidate();
                    _lblUpdBannerTitle.Text = Loc.T("upd_err");
                    _lblUpdBannerSub.Text = manifest.ErrorMessage;
                    _lblUpdProgress.Text = "";
                }
                return;
            }

            bool hasNew = Engine.CompareVersions(manifest.LatestVersion, _local.PackageVersion) > 0;
            string sizeStr = manifest.ExpectedSize > 0
                ? (manifest.ExpectedSize >= 1048576 ? string.Format("{0:N1} MB", manifest.ExpectedSize / 1048576.0) : string.Format("{0:N0} KB", manifest.ExpectedSize / 1024.0))
                : "?";
            string kindStr = manifest.ForceCleanInstall
                ? "Clean Install (.7z)"
                : (manifest.IsDelta ? "Hotfix (.zip)" : "Full (.7z)");

            string chgRaw = IsRu ? (manifest.ChangelogRu ?? manifest.ChangelogEn ?? "") : (manifest.ChangelogEn ?? manifest.ChangelogRu ?? "");
            _txtChangelog.Text = chgRaw.Replace("\\r\\n", "\n").Replace("\\n", "\n").Replace("\r\n", "\n").Replace("\n", "\r\n");

            if (hasNew)
            {
                _cardUpdate.LeftAccent = Theme.AmdRed;
                _cardUpdate.Invalidate();
                _lblUpdBannerTitle.Text = Loc.T("upd_avail") + " v" + manifest.LatestVersion;
                _lblUpdBannerSub.Text = string.Format("v{0} -> v{1}  |  {2} ({3})  |  {4}",
                    _local.PackageVersion, manifest.LatestVersion, kindStr, sizeStr, manifest.KmdVersions);
                _btnPrimaryAction.Text = Loc.T("btn_download_upd") + " v" + manifest.LatestVersion;
                _lblUpdProgress.Text = Loc.T("upd_ready");
                _tray.Icon = _icoUpdate;
                _tray.Text = "BC-160: v" + manifest.LatestVersion;

                if (Engine.GetBoolPref("WinNotify", true) && _lastNotifiedVer != manifest.LatestVersion)
                {
                    _lastNotifiedVer = manifest.LatestVersion;
                    _tray.ShowBalloonTip(7000,
                        "AMD BC-160 v" + manifest.LatestVersion,
                        kindStr + " (" + sizeStr + ")",
                        manifest.ForceCleanInstall ? ToolTipIcon.Warning : ToolTipIcon.Info);
                }
            }
            else
            {
                _cardUpdate.LeftAccent = Theme.OkGreen;
                _cardUpdate.Invalidate();
                _lblUpdBannerTitle.Text = Loc.T("upd_uptodate") + " (v" + _local.PackageVersion + ")";
                _lblUpdBannerSub.Text = string.Format("GitHub: v{0}  |  UMD {1}  |  {2}",
                    manifest.LatestVersion, manifest.UmdVersion, manifest.KmdVersions);
                _btnPrimaryAction.Text = Loc.T("btn_reinstall_upd") + " v" + manifest.LatestVersion;
                _lblUpdProgress.Text = Loc.T("upd_ready");
                _tray.Icon = _icoIdle;
                _tray.Text = "AMD BC-160 Software (v" + _local.PackageVersion + ")";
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
                string szTxt = _remote.ExpectedSize > 0 ? string.Format("{0:N1} MB", _remote.ExpectedSize / 1048576.0) : "";
                string msg = _remote.ForceCleanInstall
                    ? (IsRu ? ("v" + _remote.LatestVersion + " (" + szTxt + ") требует чистой переустановки (авто-бэкап создастся перед стартом).\n\nНачать загрузку?")
                            : ("v" + _remote.LatestVersion + " (" + szTxt + ") requires Clean Install (auto-backup will be created first).\n\nStart download?"))
                    : (IsRu ? ("Скачать пакет v" + _remote.LatestVersion + " (" + szTxt + ") и открыть установщик?")
                            : ("Download package v" + _remote.LatestVersion + " (" + szTxt + ") and launch installer?"));
                var ask = MessageBox.Show(msg, "AMD BC-160 Software",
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
            _btnCheckNow.Text = Loc.T("btn_cancel");
            _pbDownload.Value = 0;

            string fileName = Path.GetFileName(new Uri(_remote.DownloadUrl).LocalPath);
            string dstFile = Path.Combine(dlDir, fileName);

            try
            {
                // Step 1: Auto-Backup (always forced ON for major breaking releases!)
                if (_togAutoBackup.Checked || _remote.ForceCleanInstall)
                {
                    _lblUpdProgress.Text = RLoc.T("upd_creating_bak");
                    await Task.Run(() => Engine.CreateBackup("Auto backup before v" + _remote.LatestVersion, AppendBackupLog));
                    RefreshBackupList();
                }

                // Step 2: Stream download with live MB/s & ETA
                await Task.Run(() => DownloadFileWithProgress(_remote.DownloadUrl, dstFile, _dlCts.Token));

                // Step 3: SHA-256 verification
                if (!string.IsNullOrEmpty(_remote.ExpectedSha256))
                {
                    _lblUpdProgress.Text = RLoc.T("upd_checking_sha");
                    string actual = await Task.Run(() => Engine.ComputeSha256(dstFile));
                    if (!string.Equals(actual, _remote.ExpectedSha256.Trim(), StringComparison.OrdinalIgnoreCase))
                        throw new Exception("SHA-256 mismatch!\nExpected: " + _remote.ExpectedSha256 + "\nActual: " + actual);
                }

                // Step 4: Extract & apply or launch installer
                if (dstFile.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    string extractDir = Path.Combine(dlDir, "Extracted");
                    if (Directory.Exists(extractDir)) try { Directory.Delete(extractDir, true); } catch { }
                    Directory.CreateDirectory(extractDir);
                    _lblUpdProgress.Text = RLoc.T("upd_extracting");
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
                _lblUpdProgress.Text = RLoc.T("upd_dl_cancel");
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
                _btnCheckNow.Text = Loc.T("btn_check_now");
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
                        string eta = (total > 0 && mbps > 0.01) ? string.Format("~{0:N0}s", ((total - got) / 1048576.0) / mbps) : "...";
                        string status = string.Format("{0:N1} / {1:N1} MB  |  {2:N2} MB/s ({3:N0} Mbps)  |  ETA {4}",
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
                    if (fn.Equals("BC160_FSR4_Auto.exe", StringComparison.OrdinalIgnoreCase))
                        try { SafeFileOverwrite(f, Path.Combine(Engine.CustomRoot, fn)); } catch { }
                    else if (fn.Equals("BC160_dxgi_proxy.dll", StringComparison.OrdinalIgnoreCase) || fn.Equals("BC160_version_proxy.dll", StringComparison.OrdinalIgnoreCase))
                        try { SafeFileOverwrite(f, Path.Combine(Engine.CustomRoot, "FSR4_Proxy", fn)); } catch { }
                    else if (fn.Equals("amd_fidelityfx_upscaler_dx12.dll", StringComparison.OrdinalIgnoreCase) || fn.Equals("amd_fidelityfx_upscaler_dx12_lite.dll", StringComparison.OrdinalIgnoreCase) || fn.Equals("cyboman-fsr4.ini", StringComparison.OrdinalIgnoreCase))
                        try { SafeFileOverwrite(f, Path.Combine(Engine.CustomRoot, "FSR4_Navi12", fn)); } catch { }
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
                    _lblUpdProgress.Text = "v" + _remote.LatestVersion + "...";
                    Application.DoEvents();
                    var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"" + ps1 + "\" -Lang " + PsLang + " -GuiAction ApplyHotfix")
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
                    ? RLoc.F("upd_done_restart", _remote.LatestVersion)
                    : RLoc.F("upd_done", _remote.LatestVersion);
                if (_remote != null && Engine.CompareVersions(_remote.LatestVersion, _local.PackageVersion) <= 0)
                {
                    _cardUpdate.LeftAccent = Theme.OkGreen;
                    _lblUpdBannerTitle.Text = Loc.T("upd_uptodate") + " (v" + _local.PackageVersion + ")";
                    _lblUpdBannerSub.Text = string.Format("GitHub: v{0}  |  UMD {1}  |  {2}",
                        _remote.LatestVersion, _remote.UmdVersion, _remote.KmdVersions);
                    _btnPrimaryAction.Text = Loc.T("btn_reinstall_upd") + " v" + _remote.LatestVersion;
                    _tray.Icon = _icoIdle;
                    _tray.Text = "AMD BC-160 Software (v" + _local.PackageVersion + ")";
                    _cardUpdate.Invalidate();
                }
                _tray.ShowBalloonTip(3500, "AMD BC-160 v" + _remote.LatestVersion, RLoc.F("upd_done", _remote.LatestVersion), ToolTipIcon.Info);

                // Automatic self-restart into the newly installed BC160_Updater.exe!
                if (updaterSelfUpdated)
                {
                    try
                    {
                        string curExe = Process.GetCurrentProcess().MainModule.FileName;
                        string customExe = Path.Combine(Engine.CustomRoot, "BC160_Updater.exe");
                        string targetExe = File.Exists(curExe) ? curExe : customExe;
                        if (File.Exists(targetExe))
                        {
                            _lblUpdProgress.Text = SLoc.F("upd_restarting", _remote.LatestVersion);
                            Application.DoEvents();
                            Process.Start(new ProcessStartInfo(targetExe, "--wait-restart")
                            {
                                WorkingDirectory = Path.GetDirectoryName(targetExe),
                                UseShellExecute  = true
                            });
                            _forceExit = true;
                            if (_tray != null) _tray.Visible = false;
                            Application.Exit();
                        }
                    }
                    catch { }
                }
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
                MessageBox.Show(RLoc.T("bak_select_first"), "AMD BC-160 Software", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var meta = _lvBackups.SelectedItems[0].Tag as BackupMeta;
            if (meta == null) return;

            var ask = MessageBox.Show(
                RLoc.F("bak_confirm_res", meta.CreatedAt, meta.Label),
                Loc.T("btn_restore_bak"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (ask != DialogResult.Yes) return;

            _isBusy = true;
            _btnCreateBackup.Enabled = false;
            _btnRestoreBackup.Enabled = false;
            try
            {
                await Task.Run(() => Engine.RestoreBackup(meta, AppendBackupLog));
                RefreshLocalState();
                var reb = MessageBox.Show(RLoc.T("bak_done_reboot"), Loc.T("btn_restore_bak"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (reb == DialogResult.Yes)
                    Process.Start("shutdown.exe", "/r /t 3");
            }
            catch (Exception ex)
            {
                AppendBackupLog("[ERR] " + ex.Message);
                MessageBox.Show(ex.Message, "AMD BC-160 Software", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
            if (MessageBox.Show(RLoc.F("bak_confirm_del", meta.Label, meta.CreatedAt), Loc.T("btn_del_bak"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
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
        private const string WakeEventName = "Global\\BC160_Adrenalin_Updater_Wake_v4";

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern uint RegisterWindowMessage(string lpString);
        [DllImport("user32.dll")]
        static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wp, IntPtr lp);

        [STAThread]
        static void Main(string[] args)
        {
            bool trayMode = false;
            bool waitRestart = false;
            foreach (var a in args)
            {
                if (string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase)) trayMode = true;
                if (string.Equals(a, "--wait-restart", StringComparison.OrdinalIgnoreCase)) waitRestart = true;
            }

            if (!Engine.IsAdministrator())
            {
                try
                {
                    var psi = new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName)
                    {
                        Arguments = trayMode ? "--tray" : (waitRestart ? "--wait-restart" : ""),
                        UseShellExecute = true,
                        Verb = "runas"
                    };
                    Process.Start(psi);
                }
                catch { }
                return;
            }

            // Clean up any leftover .old_* executables from previous self-updates
            try
            {
                string selfDir = Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName);
                foreach (var old in Directory.GetFiles(selfDir, "BC160_Updater.exe.old_*"))
                    try { File.Delete(old); } catch { }
            }
            catch { }

            Mutex mutex = null;
            bool createdNew = false;
            int maxTries = waitRestart ? 40 : 1; // wait up to 6s for previous instance to exit on auto-restart
            for (int attempt = 0; attempt < maxTries; attempt++)
            {
                mutex = new Mutex(true, MutexName, out createdNew);
                if (createdNew) break;
                mutex.Dispose();
                mutex = null;
                if (attempt + 1 < maxTries) Thread.Sleep(150);
            }

            using (mutex)
            {
                if (!createdNew)
                {
                    if (!trayMode)
                    {
                        bool signaled = false;
                        try
                        {
                            using (var ev = EventWaitHandle.OpenExisting(WakeEventName))
                            {
                                signaled = ev.Set();
                            }
                        }
                        catch { }

                        if (!signaled)
                        {
                            uint wmWake = RegisterWindowMessage("BC160_UPDATER_WAKE_V4");
                            IntPtr existing = FindWindow(null, "AMD BC-160 Software");
                            if (existing != IntPtr.Zero && wmWake != 0)
                                PostMessage(existing, wmWake, IntPtr.Zero, IntPtr.Zero);
                        }
                    }
                    return;
                }

                using (var wakeEvent = new EventWaitHandle(false, EventResetMode.AutoReset, WakeEventName))
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.Run(new MainForm(trayMode, wakeEvent));
                }
            }
        }
    }
}
