// BC160_FSR4_Auto.exe — Zero-Tray Automatic FSR 4.1.2 Game Scanner & NTFS USN Watcher
// Keeps Windows DriverStore 100% Microsoft WHQL signed at all times (Vanguard/FACEIT/EAC/BE/VAC safe!).
// Automatically discovers single-player FSR 3.1+ games across Steam, Epic, GOG, XboxGames, AND pirated/custom
// folders on ANY fixed drive (via NTFS MFT + real-time USN Journal / fallback scan) BEFORE first launch,
// strictly skips any folder containing anti-cheat files, and deploys our 13 KB dxgi.dll (or version.dll) proxy.
//
// CLI modes:
//   --scan                    Scan all drives, deploy proxy to clean SP FSR 3.1+ games, print summary
//   --watch                   Silent background watcher (0% CPU idle, no tray icon, single-instance)
//   --enable-game "<dir>"     Force-enable proxy in a specific game dir (e.g. cracked offline game / UE5)
//   --disable-game "<dir>"    Remove our proxy from a game dir & add to user exclude list
//   --remove-all              Remove all BC160 proxies deployed by this tool
//   --set-mode <lite|full|off> Switch global FSR4 mode (1=Lite, 2=Full, 0=Off) without copying files
//   --status                  Print current mode, watcher & managed games status
//
// by @Ex1zeQuat

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace BC160Fsr4Auto
{
    internal sealed class ManagedGame
    {
        public string Name        = "";
        public string GameRoot    = "";
        public string ExeDir      = "";
        public string ProxyFile   = ""; // dxgi.dll or version.dll
        public string FfxMarker   = "";
        public string Status      = ""; // Active, SkippedAntiCheat, SkippedThirdParty, Excluded, Manual
        public string Reason      = "";
        public string UpdatedAt   = "";
    }

    internal sealed class StateStore
    {
        public int Mode = 3; // 0=Off, 1=Lite, 2=Full, 3=Navi 12
        public List<ManagedGame> Games = new List<ManagedGame>();
        public List<string> ExcludedRoots = new List<string>();
        public List<string> ManualDirs    = new List<string>();
    }

    // =========================================================================
    // Native Win32 NTFS MFT Enumerator + USN Change Journal Reader
    // =========================================================================
    internal static class NtfsNative
    {
        public const uint GENERIC_READ          = 0x80000000;
        public const uint FILE_SHARE_ALL        = 0x00000007;
        public const uint OPEN_EXISTING         = 3;
        public const uint FILE_FLAG_BACKUP      = 0x02000000;

        public const uint FSCTL_QUERY_USN_JOURNAL = 0x000900F4;
        public const uint FSCTL_ENUM_USN_DATA     = 0x000900B3;
        public const uint FSCTL_READ_USN_JOURNAL  = 0x000900BB;

        public const uint USN_REASON_FILE_CREATE     = 0x00000100;
        public const uint USN_REASON_RENAME_NEW_NAME = 0x00002000;
        public const uint USN_REASON_CLOSE           = 0x80000000;

        [StructLayout(LayoutKind.Sequential)]
        public struct USN_JOURNAL_DATA_V0
        {
            public ulong UsnJournalID;
            public long  FirstUsn;
            public long  NextUsn;
            public long  LowestValidUsn;
            public long  MaxUsn;
            public ulong MaximumSize;
            public ulong AllocationDelta;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MFT_ENUM_DATA_V0
        {
            public ulong StartFileReferenceNumber;
            public long  LowUsn;
            public long  HighUsn;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct READ_USN_JOURNAL_DATA_V0
        {
            public long  StartUsn;
            public uint  ReasonMask;
            public uint  ReturnOnlyOnClose;
            public ulong Timeout;
            public ulong BytesToWaitFor;
            public ulong UsnJournalID;
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct FILE_ID_DESCRIPTOR
        {
            [FieldOffset(0)]  public uint  dwSize;
            [FieldOffset(4)]  public int   Type; // 0 = FileIdType
            [FieldOffset(8)]  public long  FileId;
            [FieldOffset(8)]  public Guid  ObjectId; // keeps struct size >= 24 bytes
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern SafeFileHandle CreateFileW(
            string lpFileName, uint dwDesiredAccess, uint dwShareMode, IntPtr lpSecurityAttributes,
            uint dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool DeviceIoControl(
            SafeFileHandle hDevice, uint dwIoControlCode,
            IntPtr lpInBuffer, int nInBufferSize,
            IntPtr lpOutBuffer, int nOutBufferSize,
            out int lpBytesReturned, IntPtr lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern SafeFileHandle OpenFileById(
            SafeFileHandle hVolumeHint, ref FILE_ID_DESCRIPTOR lpFileId,
            uint dwDesiredAccess, uint dwShareMode, IntPtr lpSecurityAttributes, uint dwFlagsAndAttributes);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern uint GetFinalPathNameByHandleW(
            SafeFileHandle hFile, StringBuilder lpszFilePath, uint cchFilePath, uint dwFlags);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool AttachConsole(int dwProcessId);

        public static string ResolveFilePath(SafeFileHandle hVol, ulong frn)
        {
            var desc = new FILE_ID_DESCRIPTOR { dwSize = (uint)Marshal.SizeOf(typeof(FILE_ID_DESCRIPTOR)), Type = 0, FileId = (long)frn };
            using (var hf = OpenFileById(hVol, ref desc, 0, FILE_SHARE_ALL, IntPtr.Zero, FILE_FLAG_BACKUP))
            {
                if (hf == null || hf.IsInvalid) return null;
                var sb = new StringBuilder(1024);
                uint n = GetFinalPathNameByHandleW(hf, sb, (uint)sb.Capacity, 0);
                if (n == 0 || n >= sb.Capacity) return null;
                string p = sb.ToString();
                if (p.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase)) return @"\\" + p.Substring(8);
                if (p.StartsWith(@"\\?\", StringComparison.Ordinal)) return p.Substring(4);
                return p;
            }
        }

        public static bool IsFfxDx12DllName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return false;
            if (!fileName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) return false;
            if (fileName.IndexOf("amd_fidelityfx", StringComparison.OrdinalIgnoreCase) < 0) return false;
            if (fileName.IndexOf("dx12", StringComparison.OrdinalIgnoreCase) < 0) return false;
            // Match amd_fidelityfx_dx12.dll, amd_fidelityfx_loader_dx12.dll, amd_fidelityfx_upscaler_dx12.dll
            if (fileName.Equals("amd_fidelityfx_framegeneration_dx12.dll", StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }

        public static List<string> ScanVolumeMftForFfx(string driveLetter, out bool mftSupported)
        {
            mftSupported = false;
            var results = new List<string>();
            string volPath = @"\\.\" + driveLetter.TrimEnd('\\');
            using (var hVol = CreateFileW(volPath, GENERIC_READ, FILE_SHARE_ALL, IntPtr.Zero, OPEN_EXISTING, FILE_FLAG_BACKUP, IntPtr.Zero))
            {
                if (hVol == null || hVol.IsInvalid) return results;

                // Query journal to get current HighUsn (if no journal, HighUsn = long.MaxValue still works for MFT enum!)
                long highUsn = long.MaxValue;
                int ret;
                IntPtr pJ = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(USN_JOURNAL_DATA_V0)));
                try
                {
                    if (DeviceIoControl(hVol, FSCTL_QUERY_USN_JOURNAL, IntPtr.Zero, 0, pJ, Marshal.SizeOf(typeof(USN_JOURNAL_DATA_V0)), out ret, IntPtr.Zero))
                    {
                        var jd = (USN_JOURNAL_DATA_V0)Marshal.PtrToStructure(pJ, typeof(USN_JOURNAL_DATA_V0));
                        highUsn = jd.NextUsn;
                    }
                }
                finally { Marshal.FreeHGlobal(pJ); }

                const int bufSize = 128 * 1024;
                IntPtr outBuf = Marshal.AllocHGlobal(bufSize);
                IntPtr inBuf  = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(MFT_ENUM_DATA_V0)));
                try
                {
                    var med = new MFT_ENUM_DATA_V0 { StartFileReferenceNumber = 0, LowUsn = 0, HighUsn = highUsn };
                    while (true)
                    {
                        Marshal.StructureToPtr(med, inBuf, false);
                        if (!DeviceIoControl(hVol, FSCTL_ENUM_USN_DATA, inBuf, Marshal.SizeOf(typeof(MFT_ENUM_DATA_V0)), outBuf, bufSize, out ret, IntPtr.Zero))
                            break;
                        mftSupported = true;
                        if (ret <= 8) break;

                        med.StartFileReferenceNumber = (ulong)Marshal.ReadInt64(outBuf, 0);
                        int off = 8;
                        while (off + 60 <= ret)
                        {
                            int recLen = Marshal.ReadInt32(outBuf, off);
                            if (recLen <= 0 || off + recLen > ret) break;
                            short nameLen = Marshal.ReadInt16(outBuf, off + 56);
                            short nameOff = Marshal.ReadInt16(outBuf, off + 58);
                            if (nameLen >= 30 && nameLen <= 120 && off + nameOff + nameLen <= ret)
                            {
                                string nm = Marshal.PtrToStringUni(new IntPtr(outBuf.ToInt64() + off + nameOff), nameLen / 2);
                                if (IsFfxDx12DllName(nm))
                                {
                                    ulong frn = (ulong)Marshal.ReadInt64(outBuf, off + 8);
                                    string full = ResolveFilePath(hVol, frn);
                                    if (!string.IsNullOrEmpty(full) && File.Exists(full))
                                        results.Add(full);
                                }
                            }
                            off += recLen;
                        }
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(inBuf);
                    Marshal.FreeHGlobal(outBuf);
                }
            }
            return results;
        }
    }

    // =========================================================================
    // Core Zero-Tray FSR 4 Auto-Proxy Engine
    // =========================================================================
    internal static class AutoEngine
    {
        public const string CustomRoot      = @"C:\AMD_UMD_Custom";
        public const string ProxyStoreDir   = @"C:\AMD_UMD_Custom\FSR4_Proxy";
        public const string StateFilePath   = @"C:\AMD_UMD_Custom\fsr4_games.json";
        public const string RegSubKeyUser   = @"Software\BC160_FSR4";
        public const string RegSubKeyMach   = @"SOFTWARE\BC160_FSR4";
        public const string ClassRegSub     = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
        public const string ProxyMarker     = "BC160_FSR4_PROXY_V1_EX1ZE";
        public const string WatchTaskName   = "BC160_FSR4_Auto";

        private static readonly HashSet<string> StopParents = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "program files", "program files (x86)", "users", "desktop", "downloads", "documents",
            "games", "игры", "game", "torrents", "torrent", "steamapps", "common",
            "epic games", "gog games", "xboxgames", "steamlibrary", "steam", "programdata", "windows", "appdata"
        };

        private static readonly string[] IgnoredPathTokens = {
            @"\windows\", @"\amd_umd_custom\", @"\driverstore\", @"\$recycle.bin\",
            @"\system volume information\", @"\windowsapps\", @"\package cache\",
            @"\amd-bc160-project", @"\bc160-whql-allinone", @"\_extract_", @"\appdata\local\temp\"
        };

        private static readonly string[] ThirdPartyUpscalerMarkers = {
            "optiscaler.ini", "optiscaler.dll", "optipatcher.asi",
            "dlssg_to_fsr3_amd_is_better.dll"
        };

        private static readonly string[] ExcludedExeTokens = {
            "ffmpeg", "ffprobe", "yt-dlp", "crashreport", "crashhandler", "unrealcef", "cefprocess",
            "unins", "setup", "redist", "vcredist", "dxsetup", "dotnet", "updater", "patcher",
            "modmanager", "ue4ss", "7z", "7za", "easyanticheat", "battleye", "beclient", "beservice",
            "start_protected_game", "epicwebhelper", "eosoverlay", "steamwebhelper", "crashpad", "bugsplat"
        };

        // Strict Anti-Cheat markers (checked in directory & file names inside GameRoot!)
        private static readonly string[] AntiCheatMarkers = {
            "easyanticheat", "start_protected_game.exe", "eac_launcher",
            "battleye", "beservice", "beclient_x64.dll", "beclient2_x64.dll", "_be.exe",
            "eaanticheat", "vgk.sys", "vgc.exe", "riotclient", "valorant",
            "faceit", "randgrid.sys", "hoyokprotect", "mhyprot",
            "anticheatexpert", "ace-base", "sguard", "gameguard", "nprotect",
            "xigncode", "wellbia", "blackcipher", "nexongamesecurity", "equ8", "denuvoanticheat",
            "cs2.exe", "dota2.exe", "r5apex", "tslgame", "fortniteclient", "rustclient.exe",
            "rainbowsix", "overwatch.exe", "destiny2.exe", "escapefromtarkov", "aces.exe",
            "helldivers2.exe", "discovery.exe", "marvel-win64-shipping.exe"
        };

        private static readonly string[] AntiCheatFolderNames = {
            "counter-strike global offensive", "dota 2 beta", "deadlock", "apex legends",
            "pubg", "fortnite", "rust", "tom clancy's rainbow six siege", "overwatch",
            "destiny 2", "escape from tarkov", "war thunder", "world of tanks",
            "world of warships", "warframe", "helldivers 2", "the finals", "marvel rivals",
            "delta force", "arena breakout", "zenless zone zero", "genshin impact",
            "honkai star rail", "wuthering waves", "call of duty", "battlefield", "fc 24", "fc 25", "fc 26"
        };

        public static bool IsAdmin()
        {
            try { using (var id = WindowsIdentity.GetCurrent()) return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator); }
            catch { return false; }
        }

        public static string FindProxyAsset(string fileName)
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] cands = {
                Path.Combine(ProxyStoreDir, fileName),
                Path.Combine(exeDir, fileName),
                Path.Combine(exeDir, @"FSR4_Proxy", fileName),
                Path.Combine(exeDir, @"Data\FSR4_Lite", fileName),
                Path.Combine(CustomRoot, fileName)
            };
            foreach (var c in cands) if (File.Exists(c)) return c;
            return null;
        }

        public static bool IsOurProxyFile(string path)
        {
            if (!File.Exists(path)) return false;
            try
            {
                var fi = new FileInfo(path);
                if (fi.Length < 4096 || fi.Length > 131072) return false;
                byte[] b = File.ReadAllBytes(path);
                string s = Encoding.ASCII.GetString(b);
                return s.IndexOf(ProxyMarker, StringComparison.Ordinal) >= 0;
            }
            catch { return false; }
        }

        public static int ReadCurrentMode()
        {
            int mode = 1;
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(RegSubKeyMach, false))
                    if (k != null && k.GetValue("Mode") is int) mode = (int)k.GetValue("Mode");
            }
            catch { }
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RegSubKeyUser, false))
                    if (k != null && k.GetValue("Mode") is int) mode = (int)k.GetValue("Mode");
            }
            catch { }
            return (mode >= 0 && mode <= 3) ? mode : 3;
        }

        public static void SetGlobalMode(int mode)
        {
            if (mode < 0 || mode > 3) mode = 3;
            try
            {
                using (var k = Registry.LocalMachine.CreateSubKey(RegSubKeyMach))
                {
                    if (k != null)
                    {
                        k.SetValue("Mode", mode, RegistryValueKind.DWord);
                        k.SetValue("Pass37Fix", 1, RegistryValueKind.DWord);
                    }
                }
            }
            catch { }
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(RegSubKeyUser))
                {
                    if (k != null)
                    {
                        k.SetValue("Mode", mode, RegistryValueKind.DWord);
                        k.SetValue("Pass37Fix", 1, RegistryValueKind.DWord);
                    }
                }
            }
            catch { }

            // Sync official AMD Adrenalin native FSR 4 UI & UMD\FsrOverride flags
            if (mode >= 1 && mode <= 3) EnsureBc160FsrOverrideReg();
            EnsureAdrenalinMlsrUiReg(mode >= 1 && mode <= 3);
        }

        public static void EnsureAdrenalinMlsrUiReg(bool enable)
        {
            try
            {
                using (var cn = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\AMD\CN"))
                {
                    if (cn != null)
                    {
                        if (enable)
                        {
                            cn.SetValue("MlsrSupportOverride", 1, RegistryValueKind.DWord);
                            cn.SetValue("MLSR1_0_NA", "false", RegistryValueKind.String);
                            cn.SetValue("MLSR_HYPR_TUNE_UI_SUPPORT_NA", "false", RegistryValueKind.String);
                        }
                        else
                        {
                            try { cn.DeleteValue("MlsrSupportOverride", false); } catch { }
                        }
                    }
                }
            }
            catch { }
        }

        public static void EnsureBc160FsrOverrideReg()
        {
            try
            {
                using (var root = Registry.LocalMachine.OpenSubKey(ClassRegSub, false))
                {
                    if (root == null) return;
                    foreach (var sub in root.GetSubKeyNames())
                    {
                        if (sub.Length != 4) continue;
                        using (var k = root.OpenSubKey(sub, true))
                        {
                            if (k == null) continue;
                            var id = (k.GetValue("MatchingDeviceId") as string) ?? "";
                            if (id.IndexOf("ven_1002", StringComparison.OrdinalIgnoreCase) >= 0 &&
                                id.IndexOf("7360", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                try { k.SetValue("MLSR1_0_NA", "false", RegistryValueKind.String); } catch { }
                                using (var umd = k.CreateSubKey("UMD"))
                                    if (umd != null) umd.SetValue("FsrOverride", new byte[] { 0x31, 0x00 }, RegistryValueKind.Binary);
                            }
                        }
                    }
                }
            }
            catch { }
        }

        public static StateStore LoadState()
        {
            var st = new StateStore { Mode = ReadCurrentMode() };
            try
            {
                if (File.Exists(StateFilePath))
                {
                    var js = new JavaScriptSerializer { MaxJsonLength = 4 * 1024 * 1024 };
                    var loaded = js.Deserialize<StateStore>(File.ReadAllText(StateFilePath, Encoding.UTF8));
                    if (loaded != null)
                    {
                        if (loaded.Games == null) loaded.Games = new List<ManagedGame>();
                        if (loaded.ExcludedRoots == null) loaded.ExcludedRoots = new List<string>();
                        if (loaded.ManualDirs == null) loaded.ManualDirs = new List<string>();
                        loaded.Mode = ReadCurrentMode();
                        return loaded;
                    }
                }
            }
            catch { }
            return st;
        }

        public static void SaveState(StateStore st)
        {
            try
            {
                Directory.CreateDirectory(CustomRoot);
                st.Mode = ReadCurrentMode();
                var js = new JavaScriptSerializer { MaxJsonLength = 4 * 1024 * 1024 };
                File.WriteAllText(StateFilePath, js.Serialize(st), new UTF8Encoding(false));
            }
            catch { }
        }

        private static bool IsIgnoredPath(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath)) return true;
            string lp = fullPath.ToLowerInvariant();
            foreach (var tok in IgnoredPathTokens)
                if (lp.IndexOf(tok, StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        private static bool IsStopParentDir(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return true;
            string trim = dir.TrimEnd('\\');
            if (trim.Length <= 2 && trim.EndsWith(":")) return true; // drive root
            string nm = Path.GetFileName(trim) ?? "";
            return StopParents.Contains(nm);
        }

        private static bool IsValidGameExe(string exePath)
        {
            try
            {
                string nm = Path.GetFileName(exePath).ToLowerInvariant();
                foreach (var bad in ExcludedExeTokens)
                    if (nm.IndexOf(bad, StringComparison.Ordinal) >= 0) return false;
                var fi = new FileInfo(exePath);
                if (fi.Length < 1024 * 1024) return false; // < 1 MB usually stub/helper
                // Check PE x64 (Machine == 0x8664)
                using (var fs = File.OpenRead(exePath))
                {
                    if (fs.Length < 0x100) return false;
                    byte[] hdr = new byte[0x40];
                    fs.Read(hdr, 0, 0x40);
                    if (hdr[0] != 'M' || hdr[1] != 'Z') return false;
                    int pe = BitConverter.ToInt32(hdr, 0x3C);
                    if (pe <= 0 || pe + 6 > fs.Length) return false;
                    fs.Seek(pe, SeekOrigin.Begin);
                    byte[] peb = new byte[6];
                    fs.Read(peb, 0, 6);
                    if (peb[0] != 'P' || peb[1] != 'E') return false;
                    ushort machine = BitConverter.ToUInt16(peb, 4);
                    return machine == 0x8664;
                }
            }
            catch { return false; }
        }

        private static string FindGameRootFromFfx(string ffxPath)
        {
            string cur = Path.GetDirectoryName(ffxPath);
            if (string.IsNullOrEmpty(cur)) return null;

            // Walk up past Unreal/plugin/bin subdirs to reach actual game root (UE5 FidelityFX SDK can be 8+ dirs deep!)
            string best = cur;
            string probe = cur;
            for (int depth = 0; depth < 12; depth++)
            {
                string parent = Path.GetDirectoryName(probe);
                if (string.IsNullOrEmpty(parent) || IsStopParentDir(parent)) break;

                string nm = Path.GetFileName(probe).ToLowerInvariant();
                if (nm == "signedbin" || nm == "fidelityfx" || nm == "kits" || nm == "fidelityfx-sdk" ||
                    nm == "source" || nm == "fsr" || nm == "fsr3" || nm == "fsr4" || nm == "plugins" ||
                    nm == "thirdparty" || nm == "win64" || nm == "binaries" || nm == "bin" || nm == "x64" || nm == "engine")
                {
                    best = parent;
                    probe = parent;
                    continue;
                }

                // If parent has Engine\ or Binaries\ or *.exe directly (e.g. Pagoda -> Dead as Disco [by etiska]!)
                if (Directory.Exists(Path.Combine(parent, "Engine")) ||
                    Directory.Exists(Path.Combine(probe, "Binaries")))
                {
                    best = parent;
                    probe = parent;
                    continue;
                }

                break;
            }
            return best;
        }

        private static string FindBestExeDir(string gameRoot, string ffxDir)
        {
            // Priority 1: valid 64-bit game exe right in ffxDir
            if (!string.IsNullOrEmpty(ffxDir) && Directory.Exists(ffxDir))
            {
                try
                {
                    foreach (var ex in Directory.GetFiles(ffxDir, "*.exe"))
                        if (IsValidGameExe(ex)) return ffxDir;
                }
                catch { }
            }

            // Priority 2: Unreal Engine *-Win64-Shipping.exe
            string bestDir = null;
            long bestScore = -1;
            var stack = new Stack<KeyValuePair<string, int>>();
            stack.Push(new KeyValuePair<string, int>(gameRoot, 0));
            while (stack.Count > 0)
            {
                var item = stack.Pop();
                string d = item.Key;
                int dep = item.Value;
                if (dep > 4) continue;
                try
                {
                    foreach (var ex in Directory.GetFiles(d, "*.exe"))
                    {
                        if (!IsValidGameExe(ex)) continue;
                        string nm = Path.GetFileName(ex).ToLowerInvariant();
                        long sz = new FileInfo(ex).Length;
                        long score = sz;
                        if (nm.EndsWith("-win64-shipping.exe")) score += 5000000000L;
                        else if (d.EndsWith(@"\Binaries\Win64", StringComparison.OrdinalIgnoreCase)) score += 2000000000L;
                        else if (d.EndsWith(@"\bin\x64", StringComparison.OrdinalIgnoreCase) || d.EndsWith(@"\x64", StringComparison.OrdinalIgnoreCase)) score += 1000000000L;
                        if (score > bestScore) { bestScore = score; bestDir = d; }
                    }
                    foreach (var sub in Directory.GetDirectories(d))
                    {
                        string sn = Path.GetFileName(sub).ToLowerInvariant();
                        if (sn == "ue4ss" || sn == "mods" || sn == "tools" || sn == "redist" || sn == "_commonredist" || sn == "directx" || sn == "support") continue;
                        stack.Push(new KeyValuePair<string, int>(sub, dep + 1));
                    }
                }
                catch { }
            }
            return bestDir;
        }

        private static string DetectAntiCheat(string gameRoot)
        {
            if (string.IsNullOrEmpty(gameRoot)) return "Unknown";
            string rootName = (Path.GetFileName(gameRoot.TrimEnd('\\')) ?? "").ToLowerInvariant();
            foreach (var badFolder in AntiCheatFolderNames)
                if (rootName.IndexOf(badFolder, StringComparison.Ordinal) >= 0)
                    return "Online/AC title (" + badFolder + ")";

            var stack = new Stack<KeyValuePair<string, int>>();
            stack.Push(new KeyValuePair<string, int>(gameRoot, 0));
            while (stack.Count > 0)
            {
                var item = stack.Pop();
                string d = item.Key;
                int dep = item.Value;
                if (dep > 4) continue;
                try
                {
                    foreach (var sub in Directory.GetDirectories(d))
                    {
                        string sn = Path.GetFileName(sub).ToLowerInvariant();
                        foreach (var m in AntiCheatMarkers)
                            if (sn.IndexOf(m, StringComparison.Ordinal) >= 0) return "Dir:" + Path.GetFileName(sub);
                        stack.Push(new KeyValuePair<string, int>(sub, dep + 1));
                    }
                    foreach (var f in Directory.GetFiles(d))
                    {
                        string fn = Path.GetFileName(f).ToLowerInvariant();
                        foreach (var m in AntiCheatMarkers)
                            if (fn.IndexOf(m, StringComparison.Ordinal) >= 0) return "File:" + Path.GetFileName(f);
                    }
                }
                catch { }
            }
            return null;
        }

        private static bool HasTempDownloadFiles(string gameRoot)
        {
            try
            {
                foreach (var f in Directory.GetFiles(gameRoot))
                {
                    string fn = f.ToLowerInvariant();
                    if (fn.EndsWith(".!qb") || fn.EndsWith(".part") || fn.EndsWith(".crdownload") || fn.EndsWith(".utpart"))
                        return true;
                }
            }
            catch { }
            return false;
        }

        private static string DetectThirdPartyUpscaler(string exeDir, string gameRoot)
        {
            foreach (var dir in new[] { exeDir, gameRoot })
            {
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
                foreach (var marker in ThirdPartyUpscalerMarkers)
                {
                    if (File.Exists(Path.Combine(dir, marker)))
                        return "Third-party upscaler (" + marker + ")";
                }
            }
            return null;
        }

        public static ManagedGame ProcessFfxHit(string ffxPath, StateStore state, bool forceManual = false)
        {
            if (string.IsNullOrEmpty(ffxPath) || IsIgnoredPath(ffxPath)) return null;
            string ffxDir   = Path.GetDirectoryName(ffxPath);
            string gameRoot = FindGameRootFromFfx(ffxPath);
            if (string.IsNullOrEmpty(gameRoot) || IsStopParentDir(gameRoot)) return null;

            string gameName = Path.GetFileName(gameRoot.TrimEnd('\\'));
            string exeDir   = FindBestExeDir(gameRoot, ffxDir);
            if (string.IsNullOrEmpty(exeDir)) return null;

            var mg = new ManagedGame
            {
                Name      = gameName,
                GameRoot  = gameRoot,
                ExeDir    = exeDir,
                FfxMarker = Path.GetFileName(ffxPath),
                UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            };

            if (!forceManual && state.ExcludedRoots.Exists(x => string.Equals(x, gameRoot, StringComparison.OrdinalIgnoreCase)))
            {
                mg.Status = "Excluded";
                mg.Reason = "Excluded by user";
                RemoveProxyFromDir(exeDir);
                return mg;
            }

            if (!forceManual)
            {
                string acHit = DetectAntiCheat(gameRoot);
                if (!string.IsNullOrEmpty(acHit))
                {
                    mg.Status = "SkippedAntiCheat";
                    mg.Reason = acHit;
                    RemoveProxyFromDir(exeDir);
                    return mg;
                }
                string modHit = DetectThirdPartyUpscaler(exeDir, gameRoot);
                if (!string.IsNullOrEmpty(modHit))
                {
                    mg.Status = "SkippedOptiScaler";
                    mg.Reason = modHit;
                    RemoveProxyFromDir(exeDir);
                    return mg;
                }
            }

            return DeployProxyToDir(mg, forceManual);
        }

        public static ManagedGame DeployProxyToDir(ManagedGame mg, bool isManual)
        {
            string srcDxgi = FindProxyAsset("BC160_dxgi_proxy.dll");
            string srcVer  = FindProxyAsset("BC160_version_proxy.dll");
            if (string.IsNullOrEmpty(srcDxgi))
            {
                mg.Status = "Error";
                mg.Reason = "Missing BC160_dxgi_proxy.dll";
                return mg;
            }

            string dstDxgi = Path.Combine(mg.ExeDir, "dxgi.dll");
            string dstVer  = Path.Combine(mg.ExeDir, "version.dll");

            try
            {
                if (!File.Exists(dstDxgi) || IsOurProxyFile(dstDxgi))
                {
                    // Clean up our fallback version.dll if dxgi.dll slot is free
                    if (IsOurProxyFile(dstVer)) try { File.Delete(dstVer); } catch { }
                    CopyIfDifferent(srcDxgi, dstDxgi);
                    mg.ProxyFile = "dxgi.dll";
                    mg.Status    = isManual ? "Manual" : "Active";
                    mg.Reason    = "OK";
                    return mg;
                }
                if (!string.IsNullOrEmpty(srcVer) && (!File.Exists(dstVer) || IsOurProxyFile(dstVer)))
                {
                    CopyIfDifferent(srcVer, dstVer);
                    mg.ProxyFile = "version.dll";
                    mg.Status    = isManual ? "Manual" : "Active";
                    mg.Reason    = "Fallback version.dll (dxgi.dll occupied by mod)";
                    return mg;
                }
                mg.Status = "SkippedThirdParty";
                mg.Reason = "Both dxgi.dll and version.dll already belong to third-party mods";
            }
            catch (Exception ex)
            {
                mg.Status = "Error";
                mg.Reason = ex.Message;
            }
            return mg;
        }

        private static void CopyIfDifferent(string src, string dst)
        {
            if (File.Exists(dst))
            {
                var sInfo = new FileInfo(src);
                var dInfo = new FileInfo(dst);
                if (sInfo.Length == dInfo.Length)
                {
                    byte[] a = File.ReadAllBytes(src);
                    byte[] b = File.ReadAllBytes(dst);
                    bool same = true;
                    for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) { same = false; break; }
                    if (same) return;
                }
            }
            File.Copy(src, dst, true);
        }

        public static bool RemoveProxyFromDir(string exeDir)
        {
            bool removed = false;
            if (string.IsNullOrEmpty(exeDir) || !Directory.Exists(exeDir)) return false;
            foreach (var fn in new[] { "dxgi.dll", "version.dll" })
            {
                string p = Path.Combine(exeDir, fn);
                if (IsOurProxyFile(p))
                {
                    try { File.Delete(p); removed = true; } catch { }
                }
            }
            return removed;
        }

        private static List<string> FallbackScanKnownGameRoots()
        {
            var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 1) Steam libraries
            try
            {
                string steamPath = null;
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam", false))
                    if (k != null) steamPath = k.GetValue("SteamPath") as string;
                if (string.IsNullOrEmpty(steamPath)) steamPath = @"C:\Program Files (x86)\Steam";
                string vdf = Path.Combine(steamPath.Replace('/', '\\'), @"steamapps\libraryfolders.vdf");
                if (File.Exists(vdf))
                {
                    string txt = File.ReadAllText(vdf);
                    foreach (Match m in Regex.Matches(txt, "\"path\"\\s+\"([^\"]+)\""))
                    {
                        string cmn = Path.Combine(m.Groups[1].Value.Replace("\\\\", "\\"), @"steamapps\common");
                        if (Directory.Exists(cmn)) roots.Add(cmn);
                    }
                }
                string defCmn = Path.Combine(steamPath.Replace('/', '\\'), @"steamapps\common");
                if (Directory.Exists(defCmn)) roots.Add(defCmn);
            }
            catch { }

            // 2) Epic Games manifests
            try
            {
                string epDir = @"C:\ProgramData\Epic\EpicGamesLauncher\Data\Manifests";
                if (Directory.Exists(epDir))
                {
                    foreach (var f in Directory.GetFiles(epDir, "*.item"))
                    {
                        string txt = File.ReadAllText(f);
                        var m = Regex.Match(txt, "\"InstallLocation\"\\s*:\\s*\"([^\"]+)\"");
                        if (m.Success)
                        {
                            string loc = m.Groups[1].Value.Replace("\\\\", "\\");
                            if (Directory.Exists(loc)) roots.Add(loc);
                        }
                    }
                }
            }
            catch { }

            // 3) GOG Galaxy registry
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\GOG.com\Games", false))
                {
                    if (k != null)
                        foreach (var sub in k.GetSubKeyNames())
                            using (var gk = k.OpenSubKey(sub, false))
                            {
                                var p = gk != null ? gk.GetValue("path") as string : null;
                                if (!string.IsNullOrEmpty(p) && Directory.Exists(p)) roots.Add(p);
                            }
                }
            }
            catch { }

            // 4) Non-system drives top-level & common Games folders (pirates / repacks)
            string sysDrive = Path.GetPathRoot(Environment.SystemDirectory);
            foreach (var dr in DriveInfo.GetDrives())
            {
                if (!dr.IsReady || dr.DriveType != DriveType.Fixed) continue;
                string root = dr.RootDirectory.FullName;
                foreach (var sub in new[] { "Games", "Игры", "XboxGames", "SteamLibrary\\steamapps\\common", "Epic Games", "GOG Games" })
                {
                    string c = Path.Combine(root, sub);
                    if (Directory.Exists(c)) roots.Add(c);
                }
                if (!string.Equals(root, sysDrive, StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        foreach (var d in Directory.GetDirectories(root))
                            if (!IsIgnoredPath(d + "\\")) roots.Add(d);
                    }
                    catch { }
                }
            }

            var hits = new List<string>();
            foreach (var r in roots)
            {
                var stack = new Stack<KeyValuePair<string, int>>();
                stack.Push(new KeyValuePair<string, int>(r, 0));
                while (stack.Count > 0)
                {
                    var cur = stack.Pop();
                    if (cur.Value > 11) continue;
                    try
                    {
                        foreach (var f in Directory.GetFiles(cur.Key, "amd_fidelityfx*dx12*.dll"))
                            if (NtfsNative.IsFfxDx12DllName(Path.GetFileName(f))) hits.Add(f);
                        foreach (var sd in Directory.GetDirectories(cur.Key))
                        {
                            string sn = Path.GetFileName(sd).ToLowerInvariant();
                            if (sn == "paks" || sn == "saved" || sn == "movies" || sn == "shaders" || sn == "node_modules" || sn == ".git" || sn == "w64devkit") continue;
                            if (!IsIgnoredPath(sd + "\\")) stack.Push(new KeyValuePair<string, int>(sd, cur.Value + 1));
                        }
                    }
                    catch { }
                }
            }
            return hits;
        }

        private static void UpsertGame(StateStore st, ManagedGame mg)
        {
            if (mg == null) return;
            st.Games.RemoveAll(g => string.Equals(g.ExeDir, mg.ExeDir, StringComparison.OrdinalIgnoreCase));
            st.Games.Add(mg);
        }

        public static StateStore RunFullScan(Action<string> log, bool dryRun = false)
        {
            var sw = Stopwatch.StartNew();
            var st = LoadState();
            if (!dryRun)
            {
                if (st.Mode >= 1 && st.Mode <= 3) EnsureBc160FsrOverrideReg();
                EnsureAdrenalinMlsrUiReg(st.Mode >= 1 && st.Mode <= 3);
            }

            // Clean up entries whose ExeDir no longer exists
            st.Games.RemoveAll(g => string.IsNullOrEmpty(g.ExeDir) || !Directory.Exists(g.ExeDir));

            var ffxHits = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool anyMftFailed = false;

            foreach (var dr in DriveInfo.GetDrives())
            {
                if (!dr.IsReady || dr.DriveType != DriveType.Fixed) continue;
                if (!string.Equals(dr.DriveFormat, "NTFS", StringComparison.OrdinalIgnoreCase)) { anyMftFailed = true; continue; }
                bool mftOk;
                var volHits = NtfsNative.ScanVolumeMftForFfx(dr.Name, out mftOk);
                if (!mftOk) anyMftFailed = true;
                else
                {
                    foreach (var h in volHits) ffxHits.Add(h);
                }
            }

            if (anyMftFailed)
            {
                foreach (var h in FallbackScanKnownGameRoots()) ffxHits.Add(h);
            }

            // Group hits by resolved ExeDir so a game with multiple FFX DLLs is processed once
            var seenExeDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var hit in ffxHits)
            {
                if (dryRun)
                {
                    string ffxDir = Path.GetDirectoryName(hit);
                    string root = FindGameRootFromFfx(hit);
                    string exeDir = !string.IsNullOrEmpty(root) ? FindBestExeDir(root, ffxDir) : null;
                    if (!string.IsNullOrEmpty(exeDir) && seenExeDirs.Add(exeDir))
                    {
                        string ac = DetectAntiCheat(root);
                        if (log != null)
                            log(string.Format("  [DRY] {0} | Root={1} | ExeDir={2} | AC={3}",
                                Path.GetFileName(root.TrimEnd('\\')), root, exeDir, ac ?? "NONE (CLEAN SP)"));
                    }
                    continue;
                }
                var mg = ProcessFfxHit(hit, st, forceManual: false);
                if (mg != null && seenExeDirs.Add(mg.ExeDir))
                {
                    UpsertGame(st, mg);
                    if (log != null)
                        log(string.Format("  [{0}] {1} -> {2} ({3})", mg.Status, mg.Name, mg.ProxyFile != "" ? mg.ProxyFile : "-", mg.Reason));
                }
            }

            if (dryRun)
            {
                sw.Stop();
                if (log != null) log(string.Format("[DRY] Found {0} game(s) in {1:0.00}s (MFT fallback={2})", seenExeDirs.Count, sw.Elapsed.TotalSeconds, anyMftFailed));
                return st;
            }

            // Re-sync manual dirs
            foreach (var md in st.ManualDirs)
            {
                if (!Directory.Exists(md) || seenExeDirs.Contains(md)) continue;
                var mg = new ManagedGame
                {
                    Name      = Path.GetFileName(md.TrimEnd('\\')),
                    GameRoot  = md,
                    ExeDir    = md,
                    FfxMarker = "(manual)",
                    UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };
                mg = DeployProxyToDir(mg, isManual: true);
                UpsertGame(st, mg);
            }

            SaveState(st);
            sw.Stop();
            if (log != null)
            {
                int act = 0, skAc = 0;
                foreach (var g in st.Games) { if (g.Status == "Active" || g.Status == "Manual") act++; else if (g.Status == "SkippedAntiCheat") skAc++; }
                log(string.Format("[OK] Scan complete in {0:0.00}s | Active={1} | AntiCheatSkipped={2} | Mode={3}",
                    sw.Elapsed.TotalSeconds, act, skAc, st.Mode == 3 ? "Navi 12 4.1.2" : (st.Mode == 2 ? "Full 4.1.2" : (st.Mode == 1 ? "Lite 4.1.2" : "Off"))));
            }
            return st;
        }

        // =====================================================================
        // Real-Time NTFS USN Journal Watcher (0% CPU idle, catches new pirates BEFORE 1st launch!)
        // =====================================================================
        private sealed class VolCursor : IDisposable
        {
            public string Drive;
            public SafeFileHandle Handle;
            public ulong JournalId;
            public long NextUsn;
            public void Dispose() { if (Handle != null && !Handle.IsInvalid) Handle.Dispose(); }
        }

        public static void RunBackgroundWatcher()
        {
            bool createdNew;
            using (var mtx = new Mutex(true, @"Global\BC160_FSR4_Auto_Watcher", out createdNew))
            {
                if (!createdNew) return; // already running

                // Initial fast scan shortly after startup
                Thread.Sleep(3000);
                try { RunFullScan(null); } catch { }

                var cursors = new List<VolCursor>();
                var pendingPaths = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                Action initCursors = () =>
                {
                    foreach (var c in cursors) c.Dispose();
                    cursors.Clear();
                    foreach (var dr in DriveInfo.GetDrives())
                    {
                        if (!dr.IsReady || dr.DriveType != DriveType.Fixed) continue;
                        if (!string.Equals(dr.DriveFormat, "NTFS", StringComparison.OrdinalIgnoreCase)) continue;
                        string vp = @"\\.\" + dr.Name.TrimEnd('\\');
                        var h = NtfsNative.CreateFileW(vp, NtfsNative.GENERIC_READ, NtfsNative.FILE_SHARE_ALL, IntPtr.Zero, NtfsNative.OPEN_EXISTING, NtfsNative.FILE_FLAG_BACKUP, IntPtr.Zero);
                        if (h == null || h.IsInvalid) continue;
                        IntPtr pj = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(NtfsNative.USN_JOURNAL_DATA_V0)));
                        try
                        {
                            int ret;
                            if (NtfsNative.DeviceIoControl(h, NtfsNative.FSCTL_QUERY_USN_JOURNAL, IntPtr.Zero, 0, pj, Marshal.SizeOf(typeof(NtfsNative.USN_JOURNAL_DATA_V0)), out ret, IntPtr.Zero))
                            {
                                var jd = (NtfsNative.USN_JOURNAL_DATA_V0)Marshal.PtrToStructure(pj, typeof(NtfsNative.USN_JOURNAL_DATA_V0));
                                cursors.Add(new VolCursor { Drive = dr.Name, Handle = h, JournalId = jd.UsnJournalID, NextUsn = jd.NextUsn });
                            }
                            else { h.Dispose(); }
                        }
                        finally { Marshal.FreeHGlobal(pj); }
                    }
                };

                initCursors();

                const int bufSz = 64 * 1024;
                IntPtr outBuf = Marshal.AllocHGlobal(bufSz);
                IntPtr inBuf  = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(NtfsNative.READ_USN_JOURNAL_DATA_V0)));
                int tickCount = 0;

                try
                {
                    while (true)
                    {
                        Thread.Sleep(2500); // 0.00% CPU idle, catches new game in < 2.5s after extraction/download!
                        tickCount++;

                        // Refresh drive list occasionally (e.g. newly attached drives) or if no USN access
                        if (cursors.Count == 0)
                        {
                            if (tickCount % 24 == 0) { try { RunFullScan(null); } catch { } }
                            continue;
                        }
                        if (tickCount % 120 == 0) initCursors();

                        foreach (var vc in cursors)
                        {
                            try
                            {
                                var rd = new NtfsNative.READ_USN_JOURNAL_DATA_V0
                                {
                                    StartUsn          = vc.NextUsn,
                                    ReasonMask        = NtfsNative.USN_REASON_FILE_CREATE | NtfsNative.USN_REASON_RENAME_NEW_NAME | NtfsNative.USN_REASON_CLOSE,
                                    ReturnOnlyOnClose = 1,
                                    Timeout           = 0,
                                    BytesToWaitFor    = 0,
                                    UsnJournalID      = vc.JournalId
                                };
                                Marshal.StructureToPtr(rd, inBuf, false);
                                int ret;
                                if (!NtfsNative.DeviceIoControl(vc.Handle, NtfsNative.FSCTL_READ_USN_JOURNAL, inBuf, Marshal.SizeOf(typeof(NtfsNative.READ_USN_JOURNAL_DATA_V0)), outBuf, bufSz, out ret, IntPtr.Zero))
                                    continue;
                                if (ret <= 8) continue;

                                vc.NextUsn = Marshal.ReadInt64(outBuf, 0);
                                int off = 8;
                                while (off + 60 <= ret)
                                {
                                    int recLen = Marshal.ReadInt32(outBuf, off);
                                    if (recLen <= 0 || off + recLen > ret) break;
                                    short nameLen = Marshal.ReadInt16(outBuf, off + 56);
                                    short nameOff = Marshal.ReadInt16(outBuf, off + 58);
                                    if (nameLen >= 30 && nameLen <= 120 && off + nameOff + nameLen <= ret)
                                    {
                                        string nm = Marshal.PtrToStringUni(new IntPtr(outBuf.ToInt64() + off + nameOff), nameLen / 2);
                                        if (NtfsNative.IsFfxDx12DllName(nm))
                                        {
                                            ulong frn = (ulong)Marshal.ReadInt64(outBuf, off + 8);
                                            string full = NtfsNative.ResolveFilePath(vc.Handle, frn);
                                            if (!string.IsNullOrEmpty(full) && !IsIgnoredPath(full))
                                                pendingPaths[full] = 0;
                                        }
                                    }
                                    off += recLen;
                                }
                            }
                            catch { }
                        }

                        if (pendingPaths.Count > 0)
                        {
                            var keys = new List<string>(pendingPaths.Keys);
                            var st = LoadState();
                            bool changed = false;
                            foreach (var p in keys)
                            {
                                if (!File.Exists(p)) { pendingPaths.Remove(p); continue; }
                                string root = FindGameRootFromFfx(p);
                                if (!string.IsNullOrEmpty(root) && HasTempDownloadFiles(root) && pendingPaths[p] < 20)
                                {
                                    pendingPaths[p] = pendingPaths[p] + 1;
                                    continue;
                                }
                                var mg = ProcessFfxHit(p, st, forceManual: false);
                                if (mg != null)
                                {
                                    UpsertGame(st, mg);
                                    changed = true;
                                    pendingPaths.Remove(p);
                                }
                                else if (pendingPaths[p] < 40)
                                {
                                    // Repack/torrent may not have written main .exe yet — retry cleanly
                                    pendingPaths[p] = pendingPaths[p] + 1;
                                }
                                else
                                {
                                    pendingPaths.Remove(p);
                                }
                            }
                            if (changed) SaveState(st);
                        }
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(inBuf);
                    Marshal.FreeHGlobal(outBuf);
                    foreach (var c in cursors) c.Dispose();
                }
            }
        }
    }

    internal static class Program
    {
        private static int Main(string[] args)
        {
            if (args.Length == 0 || string.Equals(args[0], "--watch", StringComparison.OrdinalIgnoreCase))
            {
                AutoEngine.RunBackgroundWatcher();
                return 0;
            }

            if (Console.IsOutputRedirected)
            {
                try { Console.OutputEncoding = new UTF8Encoding(false); } catch { }
            }
            else
            {
                NtfsNative.AttachConsole(-1);
            }

            string cmd = args[0].ToLowerInvariant();
            try
            {
                if (cmd == "--dry-scan")
                {
                    AutoEngine.RunFullScan(line => Console.WriteLine(line), dryRun: true);
                    return 0;
                }
                if (cmd == "--scan")
                {
                    AutoEngine.RunFullScan(line => Console.WriteLine(line));
                    return 0;
                }
                if (cmd == "--set-mode" && args.Length >= 2)
                {
                    string m = args[1].ToLowerInvariant();
                    int v = (m == "navi12" || m == "navi" || m == "3") ? 3
                          : (m == "full" || m == "full412" || m == "2") ? 2
                          : (m == "off" || m == "stock" || m == "0") ? 0 : 1;
                    AutoEngine.SetGlobalMode(v);
                    var st = AutoEngine.LoadState();
                    AutoEngine.SaveState(st);
                    Console.WriteLine("[OK] FSR 4 Auto-Proxy mode set to: " + (v == 3 ? "Navi 12 4.1.2" : (v == 2 ? "Full 4.1.2" : (v == 1 ? "Lite 4.1.2" : "Off"))));
                    return 0;
                }
                if (cmd == "--enable-game" && args.Length >= 2)
                {
                    string dir = args[1].Trim().Trim('"');
                    if (File.Exists(dir)) dir = Path.GetDirectoryName(dir);
                    if (!Directory.Exists(dir)) { Console.WriteLine("[ERROR] Directory not found: " + dir); return 1; }
                    var st = AutoEngine.LoadState();
                    st.ExcludedRoots.RemoveAll(x => string.Equals(x, dir, StringComparison.OrdinalIgnoreCase));
                    if (!st.ManualDirs.Exists(x => string.Equals(x, dir, StringComparison.OrdinalIgnoreCase)))
                        st.ManualDirs.Add(dir);
                    var mg = new ManagedGame
                    {
                        Name      = Path.GetFileName(dir.TrimEnd('\\')),
                        GameRoot  = dir,
                        ExeDir    = dir,
                        FfxMarker = "(manual)",
                        UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                    };
                    mg = AutoEngine.DeployProxyToDir(mg, isManual: true);
                    st.Games.RemoveAll(g => string.Equals(g.ExeDir, mg.ExeDir, StringComparison.OrdinalIgnoreCase));
                    st.Games.Add(mg);
                    AutoEngine.SaveState(st);
                    Console.WriteLine(string.Format("[{0}] {1} -> {2} ({3})", mg.Status, mg.Name, mg.ProxyFile, mg.Reason));
                    return 0;
                }
                if (cmd == "--disable-game" && args.Length >= 2)
                {
                    string dir = args[1].Trim().Trim('"');
                    if (File.Exists(dir)) dir = Path.GetDirectoryName(dir);
                    var st = AutoEngine.LoadState();
                    bool rem = AutoEngine.RemoveProxyFromDir(dir);
                    st.ManualDirs.RemoveAll(x => string.Equals(x, dir, StringComparison.OrdinalIgnoreCase));
                    foreach (var g in st.Games)
                    {
                        if (string.Equals(g.ExeDir, dir, StringComparison.OrdinalIgnoreCase) || string.Equals(g.GameRoot, dir, StringComparison.OrdinalIgnoreCase))
                        {
                            AutoEngine.RemoveProxyFromDir(g.ExeDir);
                            if (!st.ExcludedRoots.Exists(x => string.Equals(x, g.GameRoot, StringComparison.OrdinalIgnoreCase)))
                                st.ExcludedRoots.Add(g.GameRoot);
                            g.Status = "Excluded";
                            g.ProxyFile = "";
                            g.Reason = "Excluded by user";
                            rem = true;
                        }
                    }
                    if (!st.ExcludedRoots.Exists(x => string.Equals(x, dir, StringComparison.OrdinalIgnoreCase)))
                        st.ExcludedRoots.Add(dir);
                    AutoEngine.SaveState(st);
                    Console.WriteLine(rem ? "[OK] Proxy removed and game excluded." : "[OK] Game added to exclude list.");
                    return 0;
                }
                if (cmd == "--remove-all")
                {
                    var st = AutoEngine.LoadState();
                    int n = 0;
                    foreach (var g in st.Games)
                    {
                        if (AutoEngine.RemoveProxyFromDir(g.ExeDir)) n++;
                        g.ProxyFile = "";
                        g.Status = "Removed";
                    }
                    AutoEngine.SaveState(st);
                    Console.WriteLine("[OK] Removed BC160 proxy from " + n + " game(s).");
                    return 0;
                }
                if (cmd == "--status")
                {
                    var st = AutoEngine.LoadState();
                    int act = 0, ac = 0;
                    foreach (var g in st.Games) { if (g.Status == "Active" || g.Status == "Manual") act++; else if (g.Status == "SkippedAntiCheat") ac++; }
                    Console.WriteLine("Mode=" + st.Mode + " ActiveGames=" + act + " AntiCheatSkipped=" + ac);
                    foreach (var g in st.Games)
                        Console.WriteLine(string.Format("  [{0}] {1} | {2} | {3}", g.Status, g.Name, g.ExeDir, g.Reason));
                    return 0;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("[ERROR] " + ex.Message);
                return 2;
            }
            return 0;
        }
    }
}
