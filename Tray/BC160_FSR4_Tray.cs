// BC160_FSR4_Tray.exe v3.1 — AMD Software: Adrenalin Edition Styled FSR 4 Switcher + Global Hotkey
// Flat dark Adrenalin UI (#121212 / #1C1C1C / #ED1C24), sharp 0px corners, RU/EN language switcher,
// custom global hotkey capture (RegisterHotKey), dark tray context menu, zero-reboot DLL swap.
// by @Ex1zeQuat

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BC160Fsr4Tray
{
    internal enum FsrMode { Stock, Lite412, Full412 }

    // =========================================================================
    // Adrenalin Flat Dark Theme + Klavika/Effra Auto-Loader
    // =========================================================================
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

        public static readonly Color TextPrimary   = Color.FromArgb(242, 242, 242);
        public static readonly Color TextSecondary = Color.FromArgb(158, 158, 158);
        public static readonly Color TextMuted     = Color.FromArgb(110, 110, 110);
        public static readonly Color OkGreen       = Color.FromArgb(52, 199, 89);
        public static readonly Color FullBlue      = Color.FromArgb(68, 148, 255);
        public static readonly Color WarnAmber     = Color.FromArgb(235, 175, 45);

        public static readonly PrivateFontCollection CustomFonts = new PrivateFontCollection();
        public static readonly Font FontBrand, FontSection, FontTitle, FontBody, FontBodyBold, FontSmall, FontMono;

        static Theme()
        {
            string[] dirs = {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Fonts"),
                @"C:\AMD_UMD_Custom\Fonts"
            };
            foreach (var d in dirs)
            {
                if (!Directory.Exists(d)) continue;
                foreach (var f in Directory.GetFiles(d, "*.*"))
                    if (f.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".otf", StringComparison.OrdinalIgnoreCase))
                        try { CustomFonts.AddFontFile(f); } catch { }
            }
            string hFam = PickFont(new[] { "Klavika", "Effra", "Segoe UI" });
            string bFam = PickFont(new[] { "Effra", "Klavika", "Segoe UI" });

            FontBrand    = MakeFont(hFam, 10.5f, FontStyle.Bold);
            FontSection  = MakeFont(hFam, 8.25f, FontStyle.Bold);
            FontTitle    = MakeFont(hFam, 11.5f, FontStyle.Bold);
            FontBody     = MakeFont(bFam, 9.0f,  FontStyle.Regular);
            FontBodyBold = MakeFont(bFam, 9.0f,  FontStyle.Bold);
            FontSmall    = MakeFont(bFam, 8.0f,  FontStyle.Regular);
            FontMono     = new Font("Consolas", 9.5f, FontStyle.Bold);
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
            DoubleBuffered = true;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(BorderColor, 1))
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            if (!LeftAccent.IsEmpty)
                using (var br = new SolidBrush(LeftAccent))
                    e.Graphics.FillRectangle(br, 0, 0, 3, Height);
        }
    }

    internal sealed class FlatButton : Control
    {
        private bool _hover, _down;
        public bool IsPrimary  { get; set; }
        public bool IsSelected { get; set; }
        public Color AccentColor { get; set; }

        public FlatButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = Theme.FontBodyBold;
            AccentColor = Theme.AmdRed;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Color bg, fg, bd;
            if (IsPrimary)
            {
                bg = _down ? Theme.AmdRedDown : (_hover ? Theme.AmdRedHover : AccentColor);
                fg = Color.White; bd = bg;
            }
            else if (IsSelected)
            {
                bg = _hover ? Color.FromArgb(56, 26, 28) : Theme.BgSelected;
                fg = Color.White; bd = AccentColor;
            }
            else
            {
                bg = _down ? Theme.BtnSecDown : (_hover ? Theme.BtnSecHover : Theme.BtnSec);
                fg = Theme.TextPrimary; bd = _hover ? Color.FromArgb(95, 95, 95) : Theme.BorderLight;
            }

            using (var br = new SolidBrush(bg)) g.FillRectangle(br, ClientRectangle);
            using (var pen = new Pen(bd, 1)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            if (IsSelected && !IsPrimary)
                using (var ab = new SolidBrush(AccentColor)) g.FillRectangle(ab, 0, 0, 3, Height);

            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class ModeCardButton : Control
    {
        private bool _hover, _down;
        public string TitleText { get; set; }
        public string SubText   { get; set; }
        public string BadgeText { get; set; }
        public Color  Accent    { get; set; }
        public bool   IsActive  { get; set; }

        public ModeCardButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Accent = Theme.OkGreen;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Color bg = IsActive
                ? (_hover ? Color.FromArgb(38, 38, 38) : Color.FromArgb(32, 32, 32))
                : (_down ? Theme.BtnSecDown : (_hover ? Color.FromArgb(36, 36, 36) : Theme.BgPanel));
            Color bd = IsActive ? Accent : (_hover ? Color.FromArgb(85, 85, 85) : Theme.Border);

            using (var br = new SolidBrush(bg)) g.FillRectangle(br, ClientRectangle);
            using (var pen = new Pen(bd, 1)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            if (IsActive)
                using (var ab = new SolidBrush(Accent)) g.FillRectangle(ab, 0, 0, 4, Height);

            // Badge square on left
            var badgeRect = new Rectangle(14, 12, 34, 30);
            using (var bb = new SolidBrush(IsActive ? Accent : Color.FromArgb(46, 46, 46)))
                g.FillRectangle(bb, badgeRect);
            TextRenderer.DrawText(g, BadgeText ?? "", Theme.FontBodyBold, badgeRect, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

            // Function title & technical subtitle
            var tRect = new Rectangle(58, 9, Width - 130, 20);
            var sRect = new Rectangle(58, 28, Width - 74, 18);
            TextRenderer.DrawText(g, TitleText ?? "", Theme.FontBodyBold, tRect, Theme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, SubText ?? "", Theme.FontSmall, sRect, Theme.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            // Active pill on right
            if (IsActive)
            {
                var stRect = new Rectangle(Width - 88, 10, 74, 18);
                TextRenderer.DrawText(g, "ACTIVE", Theme.FontSection, stRect, Accent,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            }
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
        public void SetCheckedSilent(bool value) { if (_checked != value) { _checked = value; Invalidate(); } }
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
            Color track = _checked ? Theme.AmdRed : Color.FromArgb(62, 62, 62);
            using (var br = new SolidBrush(track)) g.FillRectangle(br, 0, 0, Width, Height);
            using (var pen = new Pen(_checked ? Theme.AmdRed : Theme.BorderLight, 1)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            int tx = _checked ? (Width - 16) : 2;
            using (var tb = new SolidBrush(Color.White)) g.FillRectangle(tb, tx, 2, 14, Height - 4);
        }
    }

    // Dark Adrenalin ContextMenuStrip Renderer
    internal sealed class DarkAdrenalinColorTable : ProfessionalColorTable
    {
        public override Color MenuBorder { get { return Theme.BorderLight; } }
        public override Color MenuItemBorder { get { return Theme.AmdRed; } }
        public override Color MenuItemSelected { get { return Color.FromArgb(46, 20, 22); } }
        public override Color ToolStripDropDownBackground { get { return Theme.BgHeader; } }
        public override Color ImageMarginGradientBegin { get { return Theme.BgHeader; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.BgHeader; } }
        public override Color ImageMarginGradientEnd { get { return Theme.BgHeader; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.BgHeader; } }
        public override Color CheckBackground { get { return Theme.AmdRed; } }
        public override Color CheckSelectedBackground { get { return Theme.AmdRed; } }
    }

    internal sealed class DarkAdrenalinMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkAdrenalinMenuRenderer() : base(new DarkAdrenalinColorTable()) { RoundedEdges = false; }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Theme.TextPrimary : Theme.TextSecondary;
            base.OnRenderItemText(e);
        }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var r = new Rectangle(e.ImageRectangle.X + 2, e.ImageRectangle.Y + 2, 12, 12);
            using (var br = new SolidBrush(Theme.AmdRed)) e.Graphics.FillRectangle(br, r);
        }
    }

    // =========================================================================
    // FSR 4 Swap & Settings Engine (proven zero-reboot DLL swapper)
    // =========================================================================
    internal static class FsrEngine
    {
        public const string ClassRegSub = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
        public const string UserPrefKey = @"Software\BC160_FSR4_Tray";
        public const string CustomRoot  = @"C:\AMD_UMD_Custom";
        public const string UmdDir      = @"C:\AMD_UMD_Custom\26.11.2";
        public const string AssetsDir   = @"C:\AMD_UMD_Custom\FSR4_Assets";
        public const string BackupDir   = @"C:\AMD_UMD_Custom\Backup_FSR4";
        public const string TaskName    = "BC160_FSR4_Tray";

        private static readonly byte[] PatXcStock = {
            0x8D,0x41,0xDC,0x83,0xF8,0x03,0x76,0x0F,0x83,0xF9,0x29,0x74,0x0A,
            0xC7,0x87,0x54,0x2B,0x00,0x00,0x00,0x00,0x00,0x00
        };
        private static readonly byte[] PatXcPatched = {
            0x8D,0x41,0xDC,0x83,0xF8,0x03,0xEB,0x0F,0x83,0xF9,0x29,0x74,0x0A,
            0xC7,0x87,0x54,0x2B,0x00,0x00,0x00,0x00,0x00,0x00
        };
        private static readonly byte[] PatFfxLiteStock = {
            0x32,0xC9,0x81,0xFA,0x90,0x00,0x00,0x00,0x75,0xE0,0xFF,0xC8,0x83,0xF8,0x7E,0x77,0xD9
        };
        private static readonly byte[] PatFfxLitePatched = {
            0x32,0xC9,0x81,0xFA,0x8F,0x00,0x00,0x00,0x75,0xE0,0xFF,0xC8,0x83,0xF8,0x7E,0x77,0xD9
        };
        private static readonly byte[] PatFfxFullStock = {
            0x81,0x7C,0x24,0x34,0x8F,0x00,0x00,0x00,0x75,0x10,0x8B,0x4C,0x24,0x30,
            0x83,0xC1,0xD8,0x83,0xF9,0x27,0x77,0x04
        };
        private static readonly byte[] PatFfxFullPatched = {
            0x81,0x7C,0x24,0x34,0x8F,0x00,0x00,0x00,0x75,0x10,0x8B,0x4C,0x24,0x30,
            0x83,0xC1,0xD8,0x83,0xF9,0x27,0x90,0x90
        };

        public static bool IsAdministrator()
        {
            try { using (var id = WindowsIdentity.GetCurrent()) return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator); }
            catch { return false; }
        }

        public static FsrMode LoadLastFsrMode()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(UserPrefKey, false))
                {
                    string v = k != null ? (k.GetValue("LastFsrMode") as string) : null;
                    if (string.Equals(v, "Full412", StringComparison.OrdinalIgnoreCase)) return FsrMode.Full412;
                }
            }
            catch { }
            return FsrMode.Lite412;
        }

        public static void SaveLastFsrMode(FsrMode mode)
        {
            if (mode == FsrMode.Stock) return;
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(UserPrefKey))
                    if (k != null) k.SetValue("LastFsrMode", mode == FsrMode.Full412 ? "Full412" : "Lite412", RegistryValueKind.String);
            }
            catch { }
        }

        public static string LoadLang()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(UserPrefKey, false))
                {
                    string v = k != null ? (k.GetValue("UiLang") as string) : null;
                    if (v == "ru" || v == "en") return v;
                }
            }
            catch { }
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("ru", StringComparison.OrdinalIgnoreCase) ? "ru" : "en";
        }

        public static void SaveLang(string lang)
        {
            try { using (var k = Registry.CurrentUser.CreateSubKey(UserPrefKey)) if (k != null) k.SetValue("UiLang", lang, RegistryValueKind.String); }
            catch { }
        }

        public static void LoadHotkey(out bool enabled, out uint mods, out uint vk, out bool cycleAll)
        {
            enabled  = true;
            mods     = 0x0001 | 0x0002; // MOD_ALT | MOD_CONTROL
            vk       = (uint)Keys.F4;   // Ctrl + Alt + F4 default
            cycleAll = false;
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(UserPrefKey, false))
                {
                    if (k != null)
                    {
                        object en = k.GetValue("HotkeyEnabled");
                        if (en is int) enabled = ((int)en != 0);
                        object md = k.GetValue("HotkeyMods");
                        if (md is int) mods = (uint)(int)md;
                        object kv = k.GetValue("HotkeyVk");
                        if (kv is int) vk = (uint)(int)kv;
                        object cy = k.GetValue("HotkeyCycleAll");
                        if (cy is int) cycleAll = ((int)cy != 0);
                    }
                }
            }
            catch { }
        }

        public static void SaveHotkey(bool enabled, uint mods, uint vk, bool cycleAll)
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(UserPrefKey))
                {
                    if (k != null)
                    {
                        k.SetValue("HotkeyEnabled",  enabled ? 1 : 0,  RegistryValueKind.DWord);
                        k.SetValue("HotkeyMods",     (int)mods,        RegistryValueKind.DWord);
                        k.SetValue("HotkeyVk",       (int)vk,          RegistryValueKind.DWord);
                        k.SetValue("HotkeyCycleAll", cycleAll ? 1 : 0, RegistryValueKind.DWord);
                    }
                }
            }
            catch { }
        }

        public static string FormatHotkey(uint mods, uint vk, bool isRu)
        {
            if (vk == 0) return isRu ? "Не назначено" : "Not assigned";
            var sb = new StringBuilder();
            if ((mods & 0x0002) != 0) sb.Append("Ctrl + ");
            if ((mods & 0x0001) != 0) sb.Append("Alt + ");
            if ((mods & 0x0004) != 0) sb.Append("Shift + ");
            if ((mods & 0x0008) != 0) sb.Append("Win + ");
            sb.Append(((Keys)vk).ToString());
            return sb.ToString();
        }

        public static string FindBc160KeyName()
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
                                                string cand = ClassRegSub + "\\" + idx;
                                                using (var chk = Registry.LocalMachine.OpenSubKey(cand, false))
                                                    if (chk != null) return cand;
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

            using (var root = Registry.LocalMachine.OpenSubKey(ClassRegSub, false))
            {
                if (root == null) return null;
                string firstAmd = null;
                foreach (var sub in root.GetSubKeyNames())
                {
                    if (sub.Length != 4) continue;
                    using (var k = root.OpenSubKey(sub, false))
                    {
                        if (k == null) continue;
                        var id = (k.GetValue("MatchingDeviceId") as string) ?? "";
                        if (id.IndexOf("ven_1002", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            if (firstAmd == null) firstAmd = ClassRegSub + "\\" + sub;
                            if (id.IndexOf("7360", StringComparison.OrdinalIgnoreCase) >= 0) return ClassRegSub + "\\" + sub;
                        }
                    }
                }
                return firstAmd;
            }
        }

        private static string GetDriverStoreFfxPath(string bcKeyPath)
        {
            string drvVer = "";
            if (!string.IsNullOrEmpty(bcKeyPath))
            {
                try { using (var k = Registry.LocalMachine.OpenSubKey(bcKeyPath, false)) drvVer = (k != null ? (k.GetValue("DriverVersion") as string) : "") ?? ""; }
                catch { }
            }
            string[] svcOrder = drvVer.StartsWith("32.0.21045.", StringComparison.OrdinalIgnoreCase)
                ? new[] { "amduw23g-206089-9b4af6e9", "amduw23g", "amdwddmg" }
                : ((drvVer.StartsWith("31.0.24033.", StringComparison.OrdinalIgnoreCase) || drvVer.StartsWith("32.0.13031.", StringComparison.OrdinalIgnoreCase))
                    ? new[] { "amduw23g", "amduw23g-206089-9b4af6e9", "amdwddmg" }
                    : new[] { "amdwddmg", "amduw23g-206089-9b4af6e9", "amduw23g" });

            foreach (var sn in svcOrder)
            {
                try
                {
                    using (var svc = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + sn, false))
                    {
                        var img = svc != null ? svc.GetValue("ImagePath") as string : null;
                        if (!string.IsNullOrEmpty(img))
                        {
                            if (img.StartsWith(@"\SystemRoot\", StringComparison.OrdinalIgnoreCase))
                                img = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), img.Substring(12));
                            else if (img.StartsWith(@"System32\", StringComparison.OrdinalIgnoreCase))
                                img = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), img);
                            var dir = Path.GetDirectoryName(img);
                            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) return Path.Combine(dir, "amdxcffx64.dll");
                        }
                    }
                }
                catch { }
            }
            return null;
        }

        private static bool CheckBytesAt(string path, int offset, byte[] pat)
        {
            if (!File.Exists(path)) return false;
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (fs.Length < offset + pat.Length) return false;
                    byte[] buf = new byte[pat.Length];
                    fs.Seek(offset, SeekOrigin.Begin);
                    if (fs.Read(buf, 0, buf.Length) != buf.Length) return false;
                    for (int i = 0; i < pat.Length; i++) if (buf[i] != pat[i]) return false;
                    return true;
                }
            }
            catch { return false; }
        }

        private static int FindBytes(byte[] hay, byte[] ndl)
        {
            for (int i = 0; i <= hay.Length - ndl.Length; i++)
            {
                if (hay[i] != ndl[0]) continue;
                bool ok = true;
                for (int j = 1; j < ndl.Length; j++) if (hay[i + j] != ndl[j]) { ok = false; break; }
                if (ok) return i;
            }
            return -1;
        }

        private static bool IsNative26Driver(string bcKeyPath)
        {
            if (string.IsNullOrEmpty(bcKeyPath)) return false;
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(bcKeyPath, false))
                {
                    string dv = (k != null ? (k.GetValue("DriverVersion") as string) : "") ?? "";
                    return dv.StartsWith("32.0.21045.", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch { return false; }
        }

        private static bool IsActiveXcPatched()
        {
            string xc = Path.Combine(UmdDir, "amdxc64.dll");
            try
            {
                string kp = FindBc160KeyName();
                if (!string.IsNullOrEmpty(kp))
                {
                    if (IsNative26Driver(kp))
                    {
                        string dsFfx = GetDriverStoreFfxPath(kp);
                        string dsDir = dsFfx != null ? Path.GetDirectoryName(dsFfx) : null;
                        string dsXc  = dsDir != null ? Path.Combine(dsDir, "amdxc64.dll") : null;
                        if (!string.IsNullOrEmpty(dsXc) && File.Exists(dsXc))
                            xc = dsXc;
                    }
                    else
                    {
                        using (var k = Registry.LocalMachine.OpenSubKey(kp, false))
                        {
                            var cur = k != null ? (k.GetValue("UserModeDriverName") as string[]) : null;
                            if (cur != null && cur.Length >= 4 && !string.IsNullOrEmpty(cur[3]) && File.Exists(cur[3]))
                                xc = cur[3];
                        }
                    }
                }
            }
            catch { }
            if (!File.Exists(xc)) return false;
            if (CheckBytesAt(xc, 0x26B7E2, PatXcPatched)) return true;
            if (CheckBytesAt(xc, 0x26B7E2, PatXcStock)) return false;
            try { return FindBytes(File.ReadAllBytes(xc), PatXcPatched) >= 0; }
            catch { return false; }
        }

        public static FsrMode DetectCurrentMode()
        {
            if (!IsActiveXcPatched()) return FsrMode.Stock;
            string activeFfx = Path.Combine(UmdDir, "amdxcffx64.dll");
            try
            {
                string kp = FindBc160KeyName();
                if (!string.IsNullOrEmpty(kp) && IsNative26Driver(kp))
                {
                    string dsFfx = GetDriverStoreFfxPath(kp);
                    if (!string.IsNullOrEmpty(dsFfx) && File.Exists(dsFfx)) activeFfx = dsFfx;
                }
            }
            catch { }
            if (CheckBytesAt(activeFfx, 0x111F14, PatFfxLitePatched)) return FsrMode.Lite412;
            if (CheckBytesAt(activeFfx, 0x112949, PatFfxFullPatched)) return FsrMode.Full412;
            try
            {
                if (File.Exists(activeFfx))
                {
                    byte[] all = File.ReadAllBytes(activeFfx);
                    if (FindBytes(all, PatFfxLitePatched) >= 0) return FsrMode.Lite412;
                    if (FindBytes(all, PatFfxFullPatched) >= 0) return FsrMode.Full412;
                }
            }
            catch { }
            return FsrMode.Lite412;
        }

        private static void RunHidden(string exe, string args)
        {
            var psi = new ProcessStartInfo(exe, args) { CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden };
            using (var p = Process.Start(psi)) if (p != null) p.WaitForExit(10000);
        }

        private static void GrantAccess(string path)
        {
            if (string.IsNullOrEmpty(path) || (!File.Exists(path) && !Directory.Exists(path))) return;
            RunHidden("takeown.exe", "/f \"" + path + "\" /a");
            RunHidden("icacls.exe", "\"" + path + "\" /grant *S-1-5-32-544:F");
        }

        private static void SafeReplace(string src, string dst)
        {
            string oldBase = dst + ".old_";
            string dir = Path.GetDirectoryName(dst);
            string nm  = Path.GetFileName(dst);
            try { foreach (var f in Directory.GetFiles(dir, nm + ".old_*")) try { File.Delete(f); } catch { } } catch { }
            if (File.Exists(dst))
            {
                try { File.Delete(dst); }
                catch { File.Move(dst, oldBase + Environment.TickCount); }
            }
            File.Copy(src, dst, true);
        }

        private static string FindAsset(string fileName)
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string dsFfx = GetDriverStoreFfxPath(FindBc160KeyName());
            string dsDir = dsFfx != null ? Path.GetDirectoryName(dsFfx) : "";
            string[] cands = {
                Path.Combine(AssetsDir, fileName),
                Path.Combine(BackupDir, fileName),
                Path.Combine(UmdDir, fileName),
                string.IsNullOrEmpty(dsDir) ? "" : Path.Combine(dsDir, fileName),
                Path.Combine(exeDir, fileName),
                Path.Combine(exeDir, @"Data\KMD_26.11.2\WT6A_INF\B026794", fileName),
                Path.Combine(exeDir, @"Data\UMD_26.11.2", fileName)
            };
            foreach (var c in cands) if (!string.IsNullOrEmpty(c) && File.Exists(c)) return c;
            return null;
        }

        // Pass 0x37 guard inside amdxc64.dll 26.11.2 (8.18.10.0500, 82,423,096 B):
        // RVA 0x05B1D1B (FO 0x05B111B): 0F 84 B6 00 00 00 (je 0x5B1DD7) -> E9 B7 00 00 00 90 (jmp 0x5B1DD7; nop)
        private const uint RvaP37Je     = 0x05B1D1B;
        private const uint RvaP37Target = 0x05B1DD7;
        private const uint RvaV1Cave    = 0x0181B8F0;
        private static readonly byte[] PatP37Orig = { 0x0F,0x84,0xB6,0x00,0x00,0x00 };
        private static readonly byte[] PatP37Skip = { 0xE9,0xB7,0x00,0x00,0x00,0x90 };
        private static readonly byte[] PatP37Pre  = { 0xBA,0x37,0x00,0x00,0x00,0x49,0x8B,0xCE,0xE8,0xA7,0xA2,0xFF,0xFF,0x84,0xC0 };
        private static readonly byte[] PatP37Tgt  = { 0x49,0x8B,0x9E,0x48,0x02,0x00,0x00,0x48 };
        private static readonly byte[] PatV1Cave  = { 0x40,0x32,0xF6,0x45,0x33,0xF6,0xC7,0x45,0xAF,0x00,0x00,0x00,0x00 };

        private static int PeRvaToOffset(byte[] b, uint rva)
        {
            if (b == null || b.Length < 0x100) return -1;
            int pe = BitConverter.ToInt32(b, 0x3C);
            if (pe <= 0 || pe + 24 >= b.Length) return -1;
            int n = BitConverter.ToUInt16(b, pe + 6), os = BitConverter.ToUInt16(b, pe + 20);
            int so = pe + 24 + os;
            for (int i = 0; i < n; i++)
            {
                int o = so + i * 40;
                if (o + 40 > b.Length) break;
                uint va = BitConverter.ToUInt32(b, o + 12), vs = BitConverter.ToUInt32(b, o + 8);
                uint rp = BitConverter.ToUInt32(b, o + 20), rs = BitConverter.ToUInt32(b, o + 16);
                if (rva >= va && rva < va + Math.Max(vs, rs)) return (int)(rp + (rva - va));
            }
            return -1;
        }

        private static bool MatchBytesAt(byte[] b, int fo, byte[] exp)
        {
            if (fo < 0 || fo + exp.Length > b.Length) return false;
            for (int i = 0; i < exp.Length; i++) if (b[fo + i] != exp[i]) return false;
            return true;
        }

        private static uint CalcPeChecksum(byte[] b)
        {
            int pe = BitConverter.ToInt32(b, 0x3C);
            int csumOff = pe + 24 + 64;
            ulong sum = 0;
            for (int i = 0; i < b.Length; i += 2)
            {
                if (i == csumOff || i == csumOff + 2) continue;
                uint w = (i + 1 < b.Length) ? (uint)(b[i] | (b[i + 1] << 8)) : b[i];
                sum += w;
                sum = (sum & 0xFFFFUL) + (sum >> 16);
            }
            sum = (sum & 0xFFFFUL) + (sum >> 16);
            return (uint)(sum + (ulong)b.Length);
        }

        private static bool IsCleanV2Fsr4Xc(string path)
        {
            if (!File.Exists(path)) return false;
            try
            {
                byte[] b = File.ReadAllBytes(path);
                if (b.Length != 82423096) return true; // non-26.11.2 fallback
                if (b[0x26B7E8] != 0xEB || b[0x26B7E9] != 0x0F) return false;
                if (MatchBytesAt(b, PeRvaToOffset(b, RvaV1Cave), PatV1Cave)) return false;
                return MatchBytesAt(b, PeRvaToOffset(b, RvaP37Je - 15), PatP37Pre)
                    && MatchBytesAt(b, PeRvaToOffset(b, RvaP37Target), PatP37Tgt)
                    && MatchBytesAt(b, PeRvaToOffset(b, RvaP37Je), PatP37Skip);
            }
            catch { return false; }
        }

        private static void EnsureAssetsReady(bool isRu, out string stockXc, out string fsr4Xc, out string stockFfx, out string liteFfx, out string fullFfx)
        {
            Directory.CreateDirectory(AssetsDir);
            Directory.CreateDirectory(UmdDir);
            stockXc  = Path.Combine(AssetsDir, "amdxc64_stock.dll");
            fsr4Xc   = Path.Combine(AssetsDir, "amdxc64_fsr4.dll");
            stockFfx = Path.Combine(AssetsDir, "amdxcffx64_stock.dll");
            liteFfx  = Path.Combine(AssetsDir, "amdxcffx64_lite412.dll");
            fullFfx  = Path.Combine(AssetsDir, "amdxcffx64_full412.dll");

            if (!File.Exists(stockXc))
            {
                string src = FindAsset("amdxc64.dll.orig") ?? FindAsset("amdxc64.dll") ?? Path.Combine(UmdDir, "amdxc64.dll");
                if (File.Exists(src) && CheckBytesAt(src, 0x26B7E2, PatXcStock)) File.Copy(src, stockXc, true);
            }
            if (!File.Exists(stockXc))
                throw new Exception(isRu ? "Не найден оригинальный amdxc64_stock.dll. Установите драйвер через BC160_Installer.exe." : "Missing original amdxc64_stock.dll. Run BC160_Installer.exe first.");

            if (!IsCleanV2Fsr4Xc(fsr4Xc))
            {
                byte[] pb = File.ReadAllBytes(stockXc);
                int si = FindBytes(pb, PatXcStock);
                if (si < 0) throw new Exception("FsrOverride pattern not found in amdxc64.dll.");
                pb[si + 6] = 0xEB;
                if (pb.Length == 82423096
                    && MatchBytesAt(pb, PeRvaToOffset(pb, RvaP37Je - 15), PatP37Pre)
                    && MatchBytesAt(pb, PeRvaToOffset(pb, RvaP37Target), PatP37Tgt)
                    && MatchBytesAt(pb, PeRvaToOffset(pb, RvaP37Je), PatP37Orig))
                {
                    Array.Copy(PatP37Skip, 0, pb, PeRvaToOffset(pb, RvaP37Je), PatP37Skip.Length);
                }
                int pe = BitConverter.ToInt32(pb, 0x3C);
                uint csum = CalcPeChecksum(pb);
                Array.Copy(BitConverter.GetBytes(csum), 0, pb, pe + 24 + 64, 4);
                File.WriteAllBytes(fsr4Xc, pb);
            }

            if (!File.Exists(stockFfx))
            {
                string src = FindAsset("amdxcffx64_amd.dll") ?? FindAsset("amdxcffx64.dll") ?? Path.Combine(UmdDir, "amdxcffx64.dll");
                if (File.Exists(src) && CheckBytesAt(src, 0x111F14, PatFfxLiteStock) && CheckBytesAt(src, 0x112949, PatFfxFullStock))
                    File.Copy(src, stockFfx, true);
            }
            if (!File.Exists(stockFfx))
                throw new Exception(isRu ? "Не найден оригинальный amdxcffx64_stock.dll. Установите драйвер через BC160_Installer.exe." : "Missing original amdxcffx64_stock.dll. Run BC160_Installer.exe first.");

            if (!File.Exists(liteFfx))
            {
                byte[] lb = File.ReadAllBytes(stockFfx);
                int li = FindBytes(lb, PatFfxLiteStock);
                if (li < 0) throw new Exception("FSR4Lite_Int8 pattern not found.");
                lb[li + 4] = 0x8F;
                File.WriteAllBytes(liteFfx, lb);
            }
            if (!File.Exists(fullFfx))
            {
                byte[] fb = File.ReadAllBytes(stockFfx);
                int fi = FindBytes(fb, PatFfxFullStock);
                if (fi < 0) throw new Exception("FSR4_Int8_Navi2 pattern not found.");
                fb[fi + 20] = 0x90; fb[fi + 21] = 0x90;
                File.WriteAllBytes(fullFfx, fb);
            }
        }

        public static void ApplyMode(FsrMode mode, bool isRu)
        {
            string keyPath = FindBc160KeyName();
            if (keyPath == null)
                throw new Exception(isRu ? "Видеокарта AMD BC-160 (DEV_7360) не найдена в реестре." : "AMD BC-160 (DEV_7360) not found in registry.");

            string activeXc  = Path.Combine(UmdDir, "amdxc64.dll");
            string activeFfx = Path.Combine(UmdDir, "amdxcffx64.dll");
            string dsFfx     = GetDriverStoreFfxPath(keyPath);
            string dsDir     = dsFfx != null ? Path.GetDirectoryName(dsFfx) : null;

            string stockXc, fsr4Xc, stockFfx, liteFfx, fullFfx;
            EnsureAssetsReady(isRu, out stockXc, out fsr4Xc, out stockFfx, out liteFfx, out fullFfx);

            using (var k = Registry.LocalMachine.OpenSubKey(keyPath, true))
            {
                string drvVer = (k.GetValue("DriverVersion") as string) ?? "";
                bool isNative26 = drvVer.StartsWith("32.0.21045.", StringComparison.OrdinalIgnoreCase);
                var cur = k.GetValue("UserModeDriverName") as string[];

                string dsXc = dsDir != null ? Path.Combine(dsDir, "amdxc64.dll") : null;

                if (isNative26 && dsDir != null && Directory.Exists(dsDir))
                {
                    // Native 26.11.2: ALWAYS keep UserModeDriverName[3] on the stock DriverStore path
                    // (dxgkrnl caches UserModeDriverName at adapter start!) and SafeReplace in-place for true zero-reboot swap.
                    if (cur != null && cur.Length >= 4 && !string.Equals(cur[3], dsXc, StringComparison.OrdinalIgnoreCase))
                    {
                        cur[3] = dsXc;
                        k.SetValue("UserModeDriverName", cur, RegistryValueKind.MultiString);
                    }
                    GrantAccess(dsDir);
                    if (File.Exists(dsXc))  GrantAccess(dsXc);
                    if (File.Exists(dsFfx)) GrantAccess(dsFfx);

                    if (mode == FsrMode.Stock)
                    {
                        SafeReplace(stockXc, dsXc);
                        SafeReplace(stockFfx, dsFfx);
                        if (File.Exists(activeXc))  try { SafeReplace(stockXc, activeXc); } catch { }
                        if (File.Exists(activeFfx)) try { SafeReplace(stockFfx, activeFfx); } catch { }
                        using (var umd = k.OpenSubKey("UMD", true))
                            if (umd != null) try { umd.DeleteValue("FsrOverride", false); } catch { }
                    }
                    else
                    {
                        string chosenFfx = (mode == FsrMode.Full412) ? fullFfx : liteFfx;
                        SafeReplace(chosenFfx, dsFfx);
                        SafeReplace(fsr4Xc, dsXc);
                        try { SafeReplace(chosenFfx, activeFfx); } catch { }
                        try { SafeReplace(fsr4Xc, activeXc); } catch { }
                        using (var umd = k.CreateSubKey("UMD"))
                            if (umd != null) umd.SetValue("FsrOverride", new byte[] { 0x31, 0x00 }, RegistryValueKind.Binary);
                        SaveLastFsrMode(mode);
                    }
                }
                else if (mode == FsrMode.Stock)
                {
                    if (cur != null && cur.Length >= 4 && !string.Equals(cur[3], activeXc, StringComparison.OrdinalIgnoreCase))
                    {
                        cur[3] = activeXc;
                        k.SetValue("UserModeDriverName", cur, RegistryValueKind.MultiString);
                    }
                    SafeReplace(stockXc, activeXc);
                    SafeReplace(stockFfx, activeFfx);
                    using (var umd = k.OpenSubKey("UMD", true))
                        if (umd != null) try { umd.DeleteValue("FsrOverride", false); } catch { }
                    if (dsFfx != null && Directory.Exists(dsDir))
                    {
                        string origDs = Path.Combine(BackupDir, "amdxcffx64.driverstore.orig");
                        GrantAccess(dsDir);
                        if (File.Exists(origDs)) { GrantAccess(dsFfx); SafeReplace(origDs, dsFfx); }
                        else if (File.Exists(dsFfx)) { GrantAccess(dsFfx); try { File.Delete(dsFfx); } catch { } }
                    }
                }
                else
                {
                    if (cur != null && cur.Length >= 4 && !string.Equals(cur[3], activeXc, StringComparison.OrdinalIgnoreCase))
                    {
                        cur[3] = activeXc;
                        k.SetValue("UserModeDriverName", cur, RegistryValueKind.MultiString);
                    }
                    string chosenFfx = (mode == FsrMode.Full412) ? fullFfx : liteFfx;
                    SafeReplace(chosenFfx, activeFfx);
                    if (dsFfx != null && Directory.Exists(dsDir))
                    {
                        GrantAccess(dsDir);
                        if (File.Exists(dsFfx)) GrantAccess(dsFfx);
                        SafeReplace(chosenFfx, dsFfx);
                    }
                    SafeReplace(fsr4Xc, activeXc);
                    using (var umd = k.CreateSubKey("UMD"))
                        if (umd != null) umd.SetValue("FsrOverride", new byte[] { 0x31, 0x00 }, RegistryValueKind.Binary);
                    SaveLastFsrMode(mode);
                }
            }
        }

        public static bool IsAutostartEnabled()
        {
            return File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"System32\Tasks\" + TaskName));
        }

        public static void SetAutostart(bool enable)
        {
            if (!enable)
            {
                RunHidden("schtasks.exe", "/delete /tn \"" + TaskName + "\" /f");
                return;
            }
            string targetExe = Path.Combine(CustomRoot, "BC160_FSR4_Tray.exe");
            string curExe = Process.GetCurrentProcess().MainModule.FileName;
            if (!string.Equals(curExe, targetExe, StringComparison.OrdinalIgnoreCase))
            {
                Directory.CreateDirectory(CustomRoot);
                try { File.Copy(curExe, targetExe, true); } catch { targetExe = curExe; }
            }
            RunHidden("schtasks.exe", "/create /tn \"" + TaskName + "\" /tr \"\\\"" + targetExe + "\\\" --tray\" /sc onlogon /rl highest /f");
        }
    }

    // =========================================================================
    // Main Adrenalin FSR 4 Switcher Window + Global Hotkey + Dark Tray Icon
    // =========================================================================
    internal sealed class SwitcherForm : Form
    {
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wp, int lp);
        [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll", SetLastError = true)] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll", SetLastError = true)] static extern bool DestroyIcon(IntPtr hIcon);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION       = 0x2;
        private const int WM_HOTKEY        = 0x0312;
        private const int HOTKEY_ID        = 0xBC16;

        private string _lang;
        private bool _hkEnabled, _hkCycleAll, _capturingKey, _allowRealClose, _startHidden;
        private uint _hkMods, _hkVk;

        private NotifyIcon _tray;
        private Icon _icoGreen, _icoBlue, _icoRed;
        private ToolStripMenuItem _miStatus, _miOpen, _miLite, _miFull, _miStock, _miAutostart, _miExit;

        private Panel _header;
        private Label _lblBrand, _lblLangRu, _lblLangEn, _lblStatusTitle, _lblStatusSub;
        private SharpPanel _bannerCard, _hotkeyCard;
        private ModeCardButton _cardLite, _cardFull, _cardStock;
        private Label _lblHkSection, _lblHkEnable, _lblHkCycle, _lblHkBox, _lblAutoStart, _lblHint;
        private AdrenalinToggle _togHkEnable, _togHkCycle, _togAutostart;
        private FlatButton _btnSetKey, _btnClearKey;

        private bool IsRu { get { return _lang == "ru"; } }
        private string T(string ru, string en) { return IsRu ? ru : en; }

        public SwitcherForm(bool startHidden)
        {
            _startHidden = startHidden;
            _lang = FsrEngine.LoadLang();
            FsrEngine.LoadHotkey(out _hkEnabled, out _hkMods, out _hkVk, out _hkCycleAll);

            FormBorderStyle = FormBorderStyle.None;
            StartPosition   = FormStartPosition.CenterScreen;
            Size            = new Size(520, 504);
            BackColor       = Theme.BgWindow;
            ForeColor       = Theme.TextPrimary;
            Font            = Theme.FontBody;
            Text            = "BC-160 FSR 4 Switcher";
            DoubleBuffered  = true;
            KeyPreview      = true;
            ShowInTaskbar   = !startHidden;

            BuildUi();
            BuildTray();
            ApplyLocalization();
            RefreshAllStates();
        }

        protected override void SetVisibleCore(bool value)
        {
            if (_startHidden)
            {
                _startHidden = false;
                if (!IsHandleCreated) CreateHandle();
                base.SetVisibleCore(false);
                return;
            }
            base.SetVisibleCore(value);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyGlobalHotkey();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowRealClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HideToTray();
                return;
            }
            try { UnregisterHotKey(Handle, HOTKEY_ID); } catch { }
            if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
            if (_icoGreen != null) _icoGreen.Dispose();
            if (_icoBlue  != null) _icoBlue.Dispose();
            if (_icoRed   != null) _icoRed.Dispose();
            base.OnFormClosing(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(Theme.BorderLight, 1))
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID)
            {
                HandleHotkeyTrigger();
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (_capturingKey)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                if (e.KeyCode == Keys.Escape)
                {
                    StopKeyCapture();
                    return;
                }
                if (e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.ShiftKey || e.KeyCode == Keys.Menu ||
                    e.KeyCode == Keys.LControlKey || e.KeyCode == Keys.RControlKey ||
                    e.KeyCode == Keys.LShiftKey || e.KeyCode == Keys.RShiftKey ||
                    e.KeyCode == Keys.LMenu || e.KeyCode == Keys.RMenu ||
                    e.KeyCode == Keys.LWin || e.KeyCode == Keys.RWin)
                {
                    return; // Wait for non-modifier key
                }

                uint mods = 0;
                if (e.Control) mods |= 0x0002;
                if (e.Alt)     mods |= 0x0001;
                if (e.Shift)   mods |= 0x0004;

                _hkMods = mods;
                _hkVk   = (uint)e.KeyCode;
                _hkEnabled = true;
                _togHkEnable.SetCheckedSilent(true);
                FsrEngine.SaveHotkey(_hkEnabled, _hkMods, _hkVk, _hkCycleAll);
                StopKeyCapture();
                ApplyGlobalHotkey();
                return;
            }
            base.OnKeyDown(e);
        }

        private void BuildUi()
        {
            // Header bar (Adrenalin)
            _header = new Panel { Location = new Point(1, 1), Size = new Size(Width - 2, 46), BackColor = Theme.BgHeader };
            _header.Paint += (s, e) =>
            {
                using (var br = new SolidBrush(Theme.AmdRed)) e.Graphics.FillRectangle(br, 0, 0, 46, 46);
                using (var wb = new SolidBrush(Color.White))
                {
                    Point[] tr = { new Point(14, 13), new Point(32, 13), new Point(32, 31), new Point(26, 25), new Point(26, 19), new Point(20, 19) };
                    Point[] bl = { new Point(13, 22), new Point(20, 22), new Point(20, 27), new Point(25, 27), new Point(25, 33), new Point(13, 33) };
                    e.Graphics.FillPolygon(wb, tr);
                    e.Graphics.FillPolygon(wb, bl);
                }
                using (var pen = new Pen(Theme.Border, 1)) e.Graphics.DrawLine(pen, 0, 45, _header.Width, 45);
            };
            _header.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0); } };

            _lblBrand = new Label { Text = "BC-160 FSR 4 SWITCHER", Font = Theme.FontBrand, ForeColor = Theme.TextPrimary, AutoSize = true, Location = new Point(58, 14), BackColor = Color.Transparent };
            _lblBrand.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0); } };

            // RU | EN toggle in header
            _lblLangRu = new Label { Text = "RU", Font = Theme.FontSection, Location = new Point(Width - 156, 16), AutoSize = true, Cursor = Cursors.Hand, BackColor = Color.Transparent };
            var sep = new Label { Text = "|", Font = Theme.FontSection, ForeColor = Theme.TextMuted, Location = new Point(Width - 134, 16), AutoSize = true, BackColor = Color.Transparent };
            _lblLangEn = new Label { Text = "EN", Font = Theme.FontSection, Location = new Point(Width - 122, 16), AutoSize = true, Cursor = Cursors.Hand, BackColor = Color.Transparent };
            _lblLangRu.Click += (s, e) => SetLanguage("ru");
            _lblLangEn.Click += (s, e) => SetLanguage("en");

            var btnMin = MakeCapBtn("—", Width - 90);
            btnMin.Click += (s, e) => HideToTray();
            var btnClose = MakeCapBtn("×", Width - 46);
            btnClose.Font = new Font("Segoe UI", 13f);
            btnClose.MouseEnter += (s, e) => btnClose.BackColor = Theme.AmdRed;
            btnClose.MouseLeave += (s, e) => btnClose.BackColor = Theme.BgHeader;
            btnClose.Click += (s, e) => HideToTray();

            _header.Controls.AddRange(new Control[] { _lblBrand, _lblLangRu, sep, _lblLangEn, btnMin, btnClose });
            Controls.Add(_header);

            // Live status banner
            _bannerCard = new SharpPanel { Location = new Point(16, 60), Size = new Size(Width - 32, 58), LeftAccent = Theme.OkGreen };
            _lblStatusTitle = new Label { Location = new Point(14, 9), Size = new Size(Width - 62, 20), Font = Theme.FontTitle, ForeColor = Theme.TextPrimary };
            _lblStatusSub   = new Label { Location = new Point(14, 32), Size = new Size(Width - 62, 18), Font = Theme.FontSmall, ForeColor = Theme.TextSecondary };
            _bannerCard.Controls.AddRange(new Control[] { _lblStatusTitle, _lblStatusSub });
            Controls.Add(_bannerCard);

            // 3 Mode Cards (function-first, instant click)
            _cardLite  = new ModeCardButton { Location = new Point(16, 130), Size = new Size(Width - 32, 54), BadgeText = "4L", Accent = Theme.OkGreen };
            _cardFull  = new ModeCardButton { Location = new Point(16, 192), Size = new Size(Width - 32, 54), BadgeText = "4F", Accent = Theme.FullBlue };
            _cardStock = new ModeCardButton { Location = new Point(16, 254), Size = new Size(Width - 32, 54), BadgeText = "AC", Accent = Theme.AmdRed };
            _cardLite.Click  += (s, e) => SwitchMode(FsrMode.Lite412, showBalloon: false);
            _cardFull.Click  += (s, e) => SwitchMode(FsrMode.Full412, showBalloon: false);
            _cardStock.Click += (s, e) => SwitchMode(FsrMode.Stock,   showBalloon: false);
            Controls.AddRange(new Control[] { _cardLite, _cardFull, _cardStock });

            // Hotkey & Autostart Card
            _hotkeyCard = new SharpPanel { Location = new Point(16, 320), Size = new Size(Width - 32, 168) };
            _lblHkSection = new Label { Location = new Point(14, 12), AutoSize = true, Font = Theme.FontSection, ForeColor = Theme.TextSecondary, UseMnemonic = false };

            _lblHkEnable = new Label { Location = new Point(14, 38), Size = new Size(400, 20), Font = Theme.FontBody, ForeColor = Theme.TextPrimary };
            _togHkEnable = new AdrenalinToggle { Location = new Point(Width - 86, 38) };
            _togHkEnable.SetCheckedSilent(_hkEnabled);
            _togHkEnable.CheckedChanged += (s, e) =>
            {
                _hkEnabled = _togHkEnable.Checked;
                FsrEngine.SaveHotkey(_hkEnabled, _hkMods, _hkVk, _hkCycleAll);
                ApplyGlobalHotkey();
            };

            // Keybind display box + Set / Clear buttons
            var keyBoxWrap = new SharpPanel { Location = new Point(14, 66), Size = new Size(258, 30), BackColor = Theme.BgInput };
            _lblHkBox = new Label { Location = new Point(8, 5), Size = new Size(242, 20), Font = Theme.FontMono, ForeColor = Theme.TextPrimary, TextAlign = ContentAlignment.MiddleLeft };
            keyBoxWrap.Controls.Add(_lblHkBox);

            _btnSetKey = new FlatButton { Location = new Point(280, 66), Size = new Size(112, 30), IsPrimary = true };
            _btnSetKey.Click += (s, e) => ToggleKeyCapture();

            _btnClearKey = new FlatButton { Location = new Point(398, 66), Size = new Size(76, 30) };
            _btnClearKey.Click += (s, e) =>
            {
                StopKeyCapture();
                _hkMods = 0; _hkVk = 0; _hkEnabled = false;
                _togHkEnable.SetCheckedSilent(false);
                FsrEngine.SaveHotkey(false, 0, 0, _hkCycleAll);
                ApplyGlobalHotkey();
            };

            _lblHkCycle = new Label { Location = new Point(14, 108), Size = new Size(400, 20), Font = Theme.FontSmall, ForeColor = Theme.TextSecondary };
            _togHkCycle = new AdrenalinToggle { Location = new Point(Width - 86, 106) };
            _togHkCycle.SetCheckedSilent(_hkCycleAll);
            _togHkCycle.CheckedChanged += (s, e) =>
            {
                _hkCycleAll = _togHkCycle.Checked;
                FsrEngine.SaveHotkey(_hkEnabled, _hkMods, _hkVk, _hkCycleAll);
            };

            _lblAutoStart = new Label { Location = new Point(14, 136), Size = new Size(400, 20), Font = Theme.FontSmall, ForeColor = Theme.TextSecondary };
            _togAutostart = new AdrenalinToggle { Location = new Point(Width - 86, 134) };
            _togAutostart.SetCheckedSilent(FsrEngine.IsAutostartEnabled());
            _togAutostart.CheckedChanged += (s, e) =>
            {
                FsrEngine.SetAutostart(_togAutostart.Checked);
                RefreshAllStates();
            };

            _hotkeyCard.Controls.AddRange(new Control[] { _lblHkSection, _lblHkEnable, _togHkEnable, keyBoxWrap, _btnSetKey, _btnClearKey, _lblHkCycle, _togHkCycle, _lblAutoStart, _togAutostart });
            Controls.Add(_hotkeyCard);

            _lblHint = new Label { Location = new Point(16, 492), Size = new Size(Width - 32, 10), Visible = false };
            Controls.Add(_lblHint);
        }

        private Button MakeCapBtn(string text, int x)
        {
            var b = new Button { Text = text, Location = new Point(x, 0), Size = new Size(44, 45), FlatStyle = FlatStyle.Flat, BackColor = Theme.BgHeader, ForeColor = Theme.TextPrimary, TabStop = false, Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Theme.BtnSecHover;
            return b;
        }

        private void BuildTray()
        {
            _icoGreen = CreateSquareBadgeIcon(Color.FromArgb(40, 185, 82),  "4L");
            _icoBlue  = CreateSquareBadgeIcon(Color.FromArgb(52, 130, 240), "4F");
            _icoRed   = CreateSquareBadgeIcon(Color.FromArgb(237, 28, 36),  "AC");

            var menu = new ContextMenuStrip { Renderer = new DarkAdrenalinMenuRenderer(), ShowImageMargin = true, Font = Theme.FontBody };
            _miStatus    = new ToolStripMenuItem("BC-160 FSR 4 Switcher") { Enabled = false, Font = Theme.FontBodyBold };
            _miOpen      = new ToolStripMenuItem("Open", null, (s, e) => ShowFromTray());
            _miLite      = new ToolStripMenuItem("FSR 4.1.2 Lite (4L)", null, (s, e) => SwitchMode(FsrMode.Lite412, showBalloon: true));
            _miFull      = new ToolStripMenuItem("FSR 4.1.2 Full (4F)", null, (s, e) => SwitchMode(FsrMode.Full412, showBalloon: true));
            _miStock     = new ToolStripMenuItem("Stock AMD (AC)", null, (s, e) => SwitchMode(FsrMode.Stock, showBalloon: true));
            _miAutostart = new ToolStripMenuItem("Autostart", null, (s, e) => { FsrEngine.SetAutostart(!FsrEngine.IsAutostartEnabled()); RefreshAllStates(); });
            _miExit      = new ToolStripMenuItem("Exit", null, (s, e) => { _allowRealClose = true; Close(); });

            menu.Items.AddRange(new ToolStripItem[] {
                _miStatus, new ToolStripSeparator(), _miOpen, new ToolStripSeparator(),
                _miLite, _miFull, _miStock, new ToolStripSeparator(),
                _miAutostart, new ToolStripSeparator(), _miExit
            });
            menu.Opening += (s, e) => RefreshAllStates();

            _tray = new NotifyIcon { ContextMenuStrip = menu, Visible = true };
            _tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) ShowFromTray(); };
            _tray.MouseDoubleClick += (s, e) => { if (e.Button == MouseButtons.Left) HandleHotkeyTrigger(); };
        }

        private Icon CreateSquareBadgeIcon(Color fill, string label)
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Transparent);
                using (var br = new SolidBrush(fill)) g.FillRectangle(br, 2, 2, 28, 28);
                using (var pen = new Pen(Color.FromArgb(20, 20, 20), 2f)) g.DrawRectangle(pen, 2, 2, 28, 28);
                using (var font = new Font("Segoe UI", 12.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var tb = new SolidBrush(Color.White))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString(label, font, tb, new RectangleF(1, 2, 30, 29), sf);
                }
                IntPtr h = bmp.GetHicon();
                try { return (Icon)Icon.FromHandle(h).Clone(); }
                finally { DestroyIcon(h); }
            }
        }

        public void ShowFromTray()
        {
            ShowInTaskbar = true;
            Visible = true;
            WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
            RefreshAllStates();
        }

        private void HideToTray()
        {
            StopKeyCapture();
            Visible = false;
            ShowInTaskbar = false;
        }

        private void SetLanguage(string lang)
        {
            _lang = lang;
            FsrEngine.SaveLang(lang);
            ApplyLocalization();
            RefreshAllStates();
        }

        private void ApplyLocalization()
        {
            _lblLangRu.ForeColor = IsRu ? Theme.AmdRed : Theme.TextSecondary;
            _lblLangEn.ForeColor = !IsRu ? Theme.AmdRed : Theme.TextSecondary;

            _cardLite.TitleText  = T("Максимальный FPS — одиночные игры", "Maximum FPS — Single-Player Games");
            _cardLite.SubText    = T("FSR 4.1.2 INT8 Lite (DP4a, нативно без OptiScaler)", "FSR 4.1.2 INT8 Lite (DP4a, native no-OptiScaler)");
            _cardFull.TitleText  = T("Полная модель качества — одиночные игры", "Full Quality Model — Single-Player Games");
            _cardFull.SubText    = T("FSR 4.1.2 INT8 Full (Navi2, тяжелее для GPU)", "FSR 4.1.2 INT8 Full (Navi2, heavier GPU load)");
            _cardStock.TitleText = T("Режим античитов — для онлайн-игр", "Anti-Cheat Mode — For Online Games");
            _cardStock.SubText   = T("Чистая подпись AMD (PUBG / Fortnite / CS2 / EAC / BE / Vanguard)", "Stock Signed AMD (PUBG / Fortnite / CS2 / EAC / BE / Vanguard)");

            _lblHkSection.Text = T("ГОРЯЧАЯ КЛАВИША И АВТОЗАПУСК", "GLOBAL HOTKEY & AUTOSTART");
            _lblHkEnable.Text  = T("Переключать режим горячей клавишей (Global Hotkey)", "Switch mode with global hotkey");
            _btnSetKey.Text    = _capturingKey ? T("НАЖМИТЕ...", "PRESS KEYS...") : T("ЗАДАТЬ", "SET KEY");
            _btnClearKey.Text  = T("СБРОС", "CLEAR");
            _lblHkCycle.Text   = T("Круговое переключение всех 3 режимов (Lite → Full → Stock)", "Cycle all 3 modes (Lite → Full → Stock) instead of 2");
            _lblAutoStart.Text = T("Автозапуск в трее при старте Windows (без UAC)", "Start minimized in tray with Windows (no UAC)");

            _miOpen.Text      = T("Открыть окно настроек", "Open Switcher Window");
            _miLite.Text      = T("FSR 4.1.2 Lite (Одиночные — макс. FPS)", "FSR 4.1.2 Lite (Single-Player — Max FPS)");
            _miFull.Text      = T("FSR 4.1.2 Full (Одиночные — полная модель)", "FSR 4.1.2 Full (Single-Player — Full Model)");
            _miStock.Text     = T("Чистый AMD (Античиты / Онлайн-игры)", "Stock Signed AMD (Anti-Cheat / Online)");
            _miAutostart.Text = T("Автозапуск с Windows", "Start with Windows");
            _miExit.Text      = T("Выход", "Exit");

            UpdateHotkeyLabel();
        }

        private void ToggleKeyCapture()
        {
            if (_capturingKey) { StopKeyCapture(); return; }
            _capturingKey = true;
            try { UnregisterHotKey(Handle, HOTKEY_ID); } catch { }
            _btnSetKey.Text = T("НАЖМИТЕ...", "PRESS KEYS...");
            _lblHkBox.ForeColor = Theme.AmdRed;
            _lblHkBox.Text = T("Нажмите клавиши (Esc — отмена)", "Press combo (Esc to cancel)");
            Focus();
        }

        private void StopKeyCapture()
        {
            _capturingKey = false;
            _btnSetKey.Text = T("ЗАДАТЬ", "SET KEY");
            UpdateHotkeyLabel();
        }

        private void UpdateHotkeyLabel()
        {
            if (_capturingKey) return;
            _lblHkBox.ForeColor = (_hkEnabled && _hkVk != 0) ? Theme.TextPrimary : Theme.TextMuted;
            _lblHkBox.Text = FsrEngine.FormatHotkey(_hkMods, _hkVk, IsRu);
        }

        private void ApplyGlobalHotkey()
        {
            if (!IsHandleCreated) return;
            try { UnregisterHotKey(Handle, HOTKEY_ID); } catch { }
            if (_hkEnabled && _hkVk != 0)
            {
                bool ok = RegisterHotKey(Handle, HOTKEY_ID, _hkMods | 0x4000, _hkVk); // MOD_NOREPEAT
                if (!ok)
                {
                    _lblHkBox.ForeColor = Theme.WarnAmber;
                    _lblHkBox.Text = FsrEngine.FormatHotkey(_hkMods, _hkVk, IsRu) + (IsRu ? " (занято)" : " (in use)");
                    return;
                }
            }
            UpdateHotkeyLabel();
        }

        private void HandleHotkeyTrigger()
        {
            var cur = FsrEngine.DetectCurrentMode();
            FsrMode next;
            if (_hkCycleAll)
            {
                next = cur == FsrMode.Lite412 ? FsrMode.Full412 : (cur == FsrMode.Full412 ? FsrMode.Stock : FsrMode.Lite412);
            }
            else
            {
                next = (cur == FsrMode.Stock) ? FsrEngine.LoadLastFsrMode() : FsrMode.Stock;
            }
            SwitchMode(next, showBalloon: true);
        }

        private void SwitchMode(FsrMode mode, bool showBalloon)
        {
            try
            {
                FsrEngine.ApplyMode(mode, IsRu);
                RefreshAllStates();
                if (showBalloon)
                {
                    string title = mode == FsrMode.Stock ? T("Чистый AMD — Античиты ОК", "Stock AMD — Anti-Cheat Safe")
                                 : (mode == FsrMode.Lite412 ? T("FSR 4.1.2 Lite ВКЛ", "FSR 4.1.2 Lite ON") : T("FSR 4.1.2 Full ВКЛ", "FSR 4.1.2 Full ON"));
                    string msg   = mode == FsrMode.Stock
                                 ? T("Подписанная amdxc64.dll активна. Можно запускать онлайн-игры.", "Signed amdxc64.dll active. Safe for online anti-cheat games.")
                                 : T("Нативный FSR 4.1.2 включён без перезагрузки.", "Native FSR 4.1.2 active immediately (no reboot required).");
                    _tray.ShowBalloonTip(2200, title, msg, ToolTipIcon.Info);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "BC-160 FSR 4 Switcher", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshAllStates()
        {
            var mode = FsrEngine.DetectCurrentMode();
            bool auto = FsrEngine.IsAutostartEnabled();

            _tray.Icon = mode == FsrMode.Stock ? _icoRed : (mode == FsrMode.Full412 ? _icoBlue : _icoGreen);
            _miLite.Checked = (mode == FsrMode.Lite412);
            _miFull.Checked = (mode == FsrMode.Full412);
            _miStock.Checked = (mode == FsrMode.Stock);
            _miAutostart.Checked = auto;
            _togAutostart.SetCheckedSilent(auto);

            _cardLite.IsActive  = (mode == FsrMode.Lite412); _cardLite.Invalidate();
            _cardFull.IsActive  = (mode == FsrMode.Full412); _cardFull.Invalidate();
            _cardStock.IsActive = (mode == FsrMode.Stock);   _cardStock.Invalidate();

            if (mode == FsrMode.Lite412)
            {
                _bannerCard.LeftAccent = Theme.OkGreen;
                _lblStatusTitle.Text = T("АКТИВНО: FSR 4.1.2 INT8 Lite (4L)", "ACTIVE: FSR 4.1.2 INT8 Lite (4L)");
                _lblStatusSub.Text   = T("Одиночные игры (макс. FPS). Перед онлайном переключите на Stock AMD.", "Single-player (max FPS). Switch to Stock AMD before online games.");
                _miStatus.Text       = T("Сейчас: FSR 4.1.2 Lite (4L)", "Active: FSR 4.1.2 Lite (4L)");
                _tray.Text           = "BC-160: FSR 4.1.2 Lite (4L)";
            }
            else if (mode == FsrMode.Full412)
            {
                _bannerCard.LeftAccent = Theme.FullBlue;
                _lblStatusTitle.Text = T("АКТИВНО: FSR 4.1.2 INT8 Full (4F)", "ACTIVE: FSR 4.1.2 INT8 Full (4F)");
                _lblStatusSub.Text   = T("Полная модель Navi2 (одиночные игры). Перед онлайном включите Stock AMD.", "Full Navi2 model (single-player). Switch to Stock AMD before online.");
                _miStatus.Text       = T("Сейчас: FSR 4.1.2 Full (4F)", "Active: FSR 4.1.2 Full (4F)");
                _tray.Text           = "BC-160: FSR 4.1.2 Full (4F)";
            }
            else
            {
                _bannerCard.LeftAccent = Theme.AmdRed;
                _lblStatusTitle.Text = T("АКТИВНО: Чистый AMD — Античиты ОК (AC)", "ACTIVE: Stock Signed AMD — Anti-Cheat OK (AC)");
                _lblStatusSub.Text   = T("Оригинальная подписанная библиотека AMD. Безопасно для EAC / BE / Vanguard.", "Original signed AMD library. Safe for EAC / BattlEye / Vanguard.");
                _miStatus.Text       = T("Сейчас: Чистый AMD (Античиты ОК)", "Active: Stock AMD (Anti-Cheat OK)");
                _tray.Text           = "BC-160: Stock AMD (Anti-Cheat OK)";
            }
            _bannerCard.Invalidate();
        }
    }

    internal static class Program
    {
        private const string MutexName = "Global\\BC160_FSR4_Tray_SingleInstance_v2";
        private const string EventName = "Global\\BC160_FSR4_Tray_ShowEvent_v3";

        [STAThread]
        static void Main(string[] args)
        {
            bool startHidden = false;
            if (args != null)
            {
                foreach (var a in args)
                    if (string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "--silent", StringComparison.OrdinalIgnoreCase))
                        startHidden = true;
            }

            if (!FsrEngine.IsAdministrator())
            {
                try
                {
                    var psi = new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName, startHidden ? "--tray" : "")
                    { UseShellExecute = true, Verb = "runas" };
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
                    if (!startHidden)
                    {
                        try { using (var ev = EventWaitHandle.OpenExisting(EventName)) ev.Set(); } catch { }
                    }
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                var form = new SwitcherForm(startHidden);
                EventWaitHandle showEvt = null;
                try
                {
                    showEvt = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);
                    ThreadPool.RegisterWaitForSingleObject(showEvt, (st, to) =>
                    {
                        try { form.BeginInvoke(new Action(() => form.ShowFromTray())); } catch { }
                    }, null, -1, false);
                }
                catch { }

                Application.Run(form);
                if (showEvt != null) showEvt.Dispose();
            }
        }
    }
}
