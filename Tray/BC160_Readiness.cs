// BC160_Readiness.cs — Shared Platform & Secondary GPU Compatibility Engine (for Installer & Updater)
// Evaluates Display/GPU2 architecture, WDDM version, driver age/version, VRAM, PCIe link, OS build,
// RAM, pagefile, UEFI/Legacy firmware, Fast Startup, power/SMC flags, SPPT, audio, virtual displays,
// driver hygiene, and anti-cheat/signature state. Strictly read-only — never mutates system state.
// by @Ex1zeQuat

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace BC160Readiness
{
    public enum CheckStatus { Ok, Warn, Fail, Info }

    public sealed class CheckItem
    {
        public string Category;   // GPU2, BC160, SYSTEM, DRIVER, SECURITY
        public CheckStatus Status;
        public string TitleRu;
        public string TitleEn;
        public string CurrentRu;
        public string CurrentEn;
        public string DetailRu;
        public string DetailEn;
        public bool   CanAutoFix; // true if ApplyHotfix can fix this registry/config item

        public string Title(bool isRu)   { return isRu ? TitleRu : TitleEn; }
        public string Current(bool isRu) { return isRu ? CurrentRu : CurrentEn; }
        public string Detail(bool isRu)  { return isRu ? DetailRu : DetailEn; }
    }

    public sealed class GpuRecord
    {
        public string ClassIndex   = "";
        public string InstanceId   = "";
        public string Name         = "";
        public string VendorId     = ""; // 1002, 10DE, 8086, etc.
        public string DeviceId     = ""; // 7360, 0A65, etc.
        public string DriverVer    = "";
        public string DriverDate   = ""; // yyyy-MM-dd
        public int    DriverAgeDays = -1;
        public string InfPath      = "";
        public string WddmVer      = ""; // "1.2", "2.3", "3.2"
        public double WddmNum      = 0.0;
        public long   VramMB       = 0;
        public int    ProblemCode  = 0;
        public bool   IsBasicDisp  = false;
        public bool   IsVirtual    = false;
        public bool   IsDisplayOut = false; // active monitor attached to this GPU
        public int    PcieGen      = 0;
        public int    PcieWidth    = 0;
        public int    PcieMaxGen   = 0;
        public int    PcieMaxWidth = 0;
        public string MatchId      = "";
    }

    public sealed class PlatformSnapshot
    {
        public List<GpuRecord> Gpus = new List<GpuRecord>();
        public List<string> VirtualAdapters = new List<string>();
        public int    MonitorCount;
        public bool   DirectMiniDp;
        public bool   HasAudioAB38;

        // OS / Memory / Firmware
        public string OsCaption    = "";
        public int    OsBuild;
        public int    OsUbr;
        public double RamGB;
        public long   PagefileMB;
        public bool   PagefileAuto;
        public double FreeDiskCGB;
        public uint   FirmwareType; // 1=BIOS, 2=UEFI
        public int    Hiberboot    = -1; // 1=FastStartup ON
        public int    HwSchMode    = -1; // 2=HAGS ON
        public int    AspmAc       = -1; // 0=Off, 1=Moderate, 2=Max

        // BC-160 driver & registry knobs
        public string BcDriverVer   = "";
        public int    BcProblemCode = -1;
        public int    DceVm         = -1;
        public int    BackingStore  = -1;
        public int    BacoSupport   = -1;
        public int    BacoUser      = -1;
        public int    GfxOff        = -1;
        public int    GfxCgPg       = -1;
        public int    Ulps          = -1;
        public int    D3ColdOff     = -1;
        public int    TdrDelay      = -1;
        public int    KmdTdr        = -1;
        public int    HybridMode    = -1;
        public int    MultiAdapter  = -1;
        public int    MpoOverlay    = -1; // 5=MPO disabled
        public int    SpptBytes;
        public int    SpptLimitW;
        public int    SpptMaxMv;
        public int    SpptFanAcRpm;
        public int    SpptTargetC;
        public bool   HasGcfDat;
        public bool   GcfHas7360;
        public string BcRevId       = "";
        public string GcfRevs7360   = "";
        public bool   HasRadeonIdLeftovers;
        public bool   BootWakeActive;

        // Security / Signatures
        public bool   TestSigningOn;
        public bool   KmdSignedValid;
        public string KmdSigStatus  = "N/A";
        public bool   XcSignedValid;
        public string XcSigStatus   = "N/A";
        public string Fsr4Mode      = "none"; // lite, full, stock, none
    }

    public sealed class ReadinessReport
    {
        public PlatformSnapshot Snapshot = new PlatformSnapshot();
        public List<CheckItem> Items = new List<CheckItem>();
        public int FailCount;
        public int WarnCount;
        public int OkCount;
        public int FixableCount;

        public string VerdictRu()
        {
            if (FailCount > 0) return "ЕСТЬ КРИТИЧЕСКИЕ ПРОБЛЕМЫ (" + FailCount + " крит., " + WarnCount + " предупр.)";
            if (WarnCount > 0) return "ПЛАТФОРМА РАБОТАЕТ С ОГОВОРКАМИ (" + WarnCount + " предупр.)";
            return "ПЛАТФОРМА ПОЛНОСТЬЮ ГОТОВА ДЛЯ BC-160";
        }
        public string VerdictEn()
        {
            if (FailCount > 0) return "CRITICAL ISSUES FOUND (" + FailCount + " fail, " + WarnCount + " warn)";
            if (WarnCount > 0) return "READY WITH WARNINGS (" + WarnCount + " warn)";
            return "PLATFORM IS FULLY READY FOR BC-160";
        }
        public string BuildTextReport(bool isRu)
        {
            var sb = new StringBuilder();
            sb.AppendLine("================================================================================");
            sb.AppendLine(isRu ? "  ОТЧЁТ СОВМЕСТИМОСТИ ПЛАТФОРМЫ AMD BC-160" : "  AMD BC-160 PLATFORM READINESS REPORT");
            sb.AppendLine("  " + (isRu ? VerdictRu() : VerdictEn()));
            sb.AppendLine("  OK=" + OkCount + " | WARN=" + WarnCount + " | FAIL=" + FailCount + " | " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("================================================================================");
            foreach (var it in Items)
            {
                string tag = it.Status == CheckStatus.Ok ? "[OK]  " : (it.Status == CheckStatus.Warn ? "[WARN]" : (it.Status == CheckStatus.Fail ? "[FAIL]" : "[INFO]"));
                sb.AppendLine(string.Format("{0} [{1}] {2} — {3}", tag, it.Category, it.Title(isRu), it.Current(isRu)));
                if (!string.IsNullOrEmpty(it.Detail(isRu)))
                    sb.AppendLine("       " + it.Detail(isRu));
            }
            return sb.ToString();
        }
    }

    public static class ReadinessChecker
    {
        private const string ClassRegSub = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";

        private static readonly HashSet<string> Am5NativeIds = new HashSet<string>(new[] { "164E", "13C0" });
        private static readonly HashSet<string> Am5Rdna3Ids  = new HashSet<string>(new[] { "15BF", "15C8", "1900", "1901", "150E", "1114", "1681", "1506" });
        private static readonly HashSet<string> Am4VegaIds   = new HashSet<string>(new[] { "15D8", "15DD", "15E7", "1636", "1638", "164C", "694C", "694E", "694F", "164D" });
        private static readonly HashSet<string> RxVegaIds    = new HashSet<string>(new[] { "6860", "6861", "6862", "6863", "6864", "6867", "6868", "6869", "686A", "686B", "686C", "687F", "66A0", "66A1", "66A3", "66A7", "66AF" });
        private static readonly HashSet<string> PolarisIds   = new HashSet<string>(new[] { "67DF", "67FF", "699F", "6FDF", "67EF", "6981", "6985", "6987", "6995", "6997", "67E0", "67E3" });

        [DllImport("kernel32.dll")]
        private static extern bool GetFirmwareType(out uint firmwareType);

        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEM_CODEINTEGRITY_INFORMATION
        {
            public uint Length;
            public uint CodeIntegrityOptions;
        }

        [DllImport("ntdll.dll")]
        private static extern int NtQuerySystemInformation(int infoClass, ref SYSTEM_CODEINTEGRITY_INFORMATION info, int infoLength, out int returnLength);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WINTRUST_FILE_INFO
        {
            public uint cbStruct;
            public string pcwszFilePath;
            public IntPtr hFile;
            public IntPtr pgKnownSubject;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WINTRUST_DATA
        {
            public uint cbStruct;
            public IntPtr pPolicyCallbackData;
            public IntPtr pSIPClientData;
            public uint dwUIChoice;
            public uint fdwRevocationChecks;
            public uint dwUnionChoice;
            public IntPtr pFile;
            public uint dwStateAction;
            public IntPtr hWVTStateData;
            public IntPtr pwszURLReference;
            public uint dwProvFlags;
            public uint dwUIContext;
            public IntPtr pSignatureSettings;
        }

        [DllImport("wintrust.dll", CharSet = CharSet.Unicode)]
        private static extern uint WinVerifyTrust(IntPtr hwnd, ref Guid pgActionID, ref WINTRUST_DATA pWVTData);

        private static bool IsTestSigningEnabledApi()
        {
            try
            {
                var sci = new SYSTEM_CODEINTEGRITY_INFORMATION { Length = (uint)Marshal.SizeOf(typeof(SYSTEM_CODEINTEGRITY_INFORMATION)) };
                int retLen;
                if (NtQuerySystemInformation(103, ref sci, (int)sci.Length, out retLen) == 0)
                    return (sci.CodeIntegrityOptions & 0x02u) != 0; // CODEINTEGRITY_OPTION_TESTSIGN
            }
            catch { }
            return false;
        }

        // =====================================================================
        // Live System Collector (Read-Only)
        // =====================================================================
        public static ReadinessReport RunLiveCheck()
        {
            var snap = CollectSnapshot();
            return Evaluate(snap);
        }

        public static PlatformSnapshot CollectSnapshot()
        {
            var s = new PlatformSnapshot();

            // Firmware (UEFI=2, Legacy BIOS=1) & TestSigning (works non-elevated!)
            try { uint fw; if (GetFirmwareType(out fw)) s.FirmwareType = fw; } catch { }
            s.TestSigningOn = IsTestSigningEnabledApi();

            // System drive C: free space
            try
            {
                var di = new DriveInfo("C:\\");
                if (di.IsReady) s.FreeDiskCGB = di.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
            }
            catch { }

            // OS version & build
            try
            {
                using (var cv = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", false))
                {
                    if (cv != null)
                    {
                        s.OsCaption = (cv.GetValue("ProductName") as string) ?? "";
                        string bStr = (cv.GetValue("CurrentBuildNumber") as string) ?? (cv.GetValue("CurrentBuild") as string) ?? "0";
                        int.TryParse(bStr, out s.OsBuild);
                        object ubr = cv.GetValue("UBR");
                        if (ubr is int) s.OsUbr = (int)ubr;
                        if (s.OsBuild >= 22000 && s.OsCaption.Contains("Windows 10"))
                            s.OsCaption = s.OsCaption.Replace("Windows 10", "Windows 11");
                    }
                }
            }
            catch { }

            // Fast Startup (HiberbootEnabled)
            try
            {
                using (var pk = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager\Power", false))
                    if (pk != null) { object hb = pk.GetValue("HiberbootEnabled"); if (hb is int) s.Hiberboot = (int)hb; }
            }
            catch { }

            // RAM & Pagefile
            try
            {
                using (var ms = new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem"))
                    foreach (ManagementObject mo in ms.Get())
                        if (mo["TotalPhysicalMemory"] != null)
                            s.RamGB = Convert.ToDouble(mo["TotalPhysicalMemory"]) / (1024.0 * 1024.0 * 1024.0);
                using (var ms = new ManagementObjectSearcher("SELECT AutomaticManagedPagefile FROM Win32_ComputerSystem"))
                    foreach (ManagementObject mo in ms.Get())
                        if (mo["AutomaticManagedPagefile"] != null) s.PagefileAuto = Convert.ToBoolean(mo["AutomaticManagedPagefile"]);
            }
            catch { }

            try
            {
                long pfTotal = 0;
                using (var ms = new ManagementObjectSearcher("SELECT AllocatedBaseSize FROM Win32_PageFileUsage"))
                    foreach (ManagementObject mo in ms.Get())
                        if (mo["AllocatedBaseSize"] != null) pfTotal += Convert.ToInt64(mo["AllocatedBaseSize"]);
                s.PagefileMB = pfTotal;
            }
            catch { }

            // Monitor parent GPU detection (PowerShell quick lookup for DEVPKEY_Device_Parent + PCIe Link)
            var monitorParents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var pcieMap = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase); // inst -> [gen, width, maxGen, maxWidth, prob]
            try
            {
                string psCmd =
                    "$ErrorActionPreference='SilentlyContinue'; " +
                    "Get-PnpDevice -Class Monitor -Status OK | ForEach-Object { " +
                    "  $d=(Get-PnpDeviceProperty -InstanceId $_.InstanceId -KeyName 'DEVPKEY_Device_Parent').Data; " +
                    "  if($d){ Write-Output ('MON|' + $d) } " +
                    "}; " +
                    "Get-PnpDevice -Class Display -PresentOnly | ForEach-Object { " +
                    "  $id=$_.InstanceId; " +
                    "  $pr=(Get-PnpDeviceProperty -InstanceId $id -KeyName 'DEVPKEY_Device_ProblemCode').Data; " +
                    "  $cs=(Get-PnpDeviceProperty -InstanceId $id -KeyName 'DEVPKEY_PciDevice_CurrentLinkSpeed').Data; " +
                    "  $cw=(Get-PnpDeviceProperty -InstanceId $id -KeyName 'DEVPKEY_PciDevice_CurrentLinkWidth').Data; " +
                    "  $ms=(Get-PnpDeviceProperty -InstanceId $id -KeyName 'DEVPKEY_PciDevice_MaxLinkSpeed').Data; " +
                    "  $mw=(Get-PnpDeviceProperty -InstanceId $id -KeyName 'DEVPKEY_PciDevice_MaxLinkWidth').Data; " +
                    "  $dr=(Get-PnpDeviceProperty -InstanceId $id -KeyName 'DEVPKEY_Device_Driver').Data; " +
                    "  $dd=(Get-PnpDeviceProperty -InstanceId $id -KeyName 'DEVPKEY_Device_DriverDate').Data; " +
                    "  $ddStr=if($dd){ $dd.ToString('yyyy-MM-dd') }else{''}; " +
                    "  Write-Output ('GPU|' + $id + '|' + $dr + '|' + $pr + '|' + $cs + '|' + $cw + '|' + $ms + '|' + $mw + '|' + $ddStr) " +
                    "}; " +
                    "$a=@(powercfg.exe /q SCHEME_CURRENT SUB_PCIEXPRESS ASPM 2>$null | Select-String '0x[0-9A-Fa-f]{8}'); " +
                    "if($a.Count -ge 2){ Write-Output ('ASPM|' + ($a[-2].Matches[0].Value)) } elseif($a.Count -eq 1){ Write-Output ('ASPM|' + ($a[0].Matches[0].Value)) }; " +
                    "$bcd=bcdedit.exe /enum '{current}' 2>$null; if($bcd -match 'testsigning\\s+Yes'){ Write-Output 'TESTSIGN|1' }";

                var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -Command \"" + psCmd.Replace("\"", "\\\"") + "\"")
                {
                    CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8
                };
                var drvDates = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                var drvIdxMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                using (var p = Process.Start(psi))
                {
                    string outTxt = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(15000);
                    foreach (var raw in outTxt.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        var parts = raw.Split('|');
                        if (parts[0] == "MON" && parts.Length >= 2)
                        {
                            monitorParents.Add(parts[1].Trim());
                            s.MonitorCount++;
                        }
                        else if (parts[0] == "GPU" && parts.Length >= 9)
                        {
                            string id = parts[1].Trim();
                            string dr = parts[2].Trim();
                            int pr=0, cs=0, cw=0, ms=0, mw=0;
                            int.TryParse(parts[3], out pr);
                            int.TryParse(parts[4], out cs);
                            int.TryParse(parts[5], out cw);
                            int.TryParse(parts[6], out ms);
                            int.TryParse(parts[7], out mw);
                            pcieMap[id] = new[] { cs, cw, ms, mw, pr };
                            if (dr.LastIndexOf('\\') >= 0) drvIdxMap[id] = dr.Substring(dr.LastIndexOf('\\') + 1);
                            if (!string.IsNullOrEmpty(parts[8])) drvDates[id] = parts[8].Trim();
                        }
                        else if (parts[0] == "ASPM" && parts.Length >= 2)
                        {
                            int av;
                            string hx = parts[1].Trim().Replace("0x", "").Replace("0X", "");
                            if (int.TryParse(hx, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out av)) s.AspmAc = av;
                        }
                        else if (parts[0] == "TESTSIGN")
                        {
                            s.TestSigningOn = true;
                        }
                    }
                }

                // Populate GpuRecord from registry Class keys
                using (var cls = Registry.LocalMachine.OpenSubKey(ClassRegSub, false))
                {
                    foreach (var kv in pcieMap)
                    {
                        string inst = kv.Key;
                        int[] inf = kv.Value;
                        var m = Regex.Match(inst, @"VEN_([0-9A-Fa-f]{4})&DEV_([0-9A-Fa-f]{4})", RegexOptions.IgnoreCase);
                        var g = new GpuRecord
                        {
                            InstanceId   = inst,
                            VendorId     = m.Success ? m.Groups[1].Value.ToUpperInvariant() : "",
                            DeviceId     = m.Success ? m.Groups[2].Value.ToUpperInvariant() : "",
                            PcieGen      = inf[0],
                            PcieWidth    = inf[1],
                            PcieMaxGen   = inf[2],
                            PcieMaxWidth = inf[3],
                            ProblemCode  = inf[4],
                            IsDisplayOut = monitorParents.Contains(inst)
                        };
                        if (drvIdxMap.ContainsKey(inst)) g.ClassIndex = drvIdxMap[inst];
                        if (drvDates.ContainsKey(inst))
                        {
                            g.DriverDate = drvDates[inst];
                            DateTime dt;
                            if (DateTime.TryParseExact(g.DriverDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                                g.DriverAgeDays = Math.Max(0, (int)(DateTime.Now - dt).TotalDays);
                        }

                        if (!string.IsNullOrEmpty(g.ClassIndex) && cls != null)
                        {
                            using (var k = cls.OpenSubKey(g.ClassIndex, false))
                            {
                                if (k != null)
                                {
                                    g.Name      = (k.GetValue("DriverDesc") as string) ?? "";
                                    g.DriverVer = (k.GetValue("DriverVersion") as string) ?? "";
                                    g.InfPath   = (k.GetValue("InfPath") as string) ?? "";
                                    g.MatchId   = (k.GetValue("MatchingDeviceId") as string) ?? "";
                                    g.VramMB    = ReadVramMB(k);
                                    g.IsBasicDisp = g.InfPath.Equals("display.inf", StringComparison.OrdinalIgnoreCase)
                                                    || g.Name.IndexOf("Basic Display", StringComparison.OrdinalIgnoreCase) >= 0
                                                    || g.Name.IndexOf("Базовый видеоадаптер", StringComparison.OrdinalIgnoreCase) >= 0;
                                }
                            }
                        }

                        // Detect virtual display adapters (IndirectDisplay, Virtual Desktop, Parsec, Spacedesk, etc.)
                        if (string.IsNullOrEmpty(g.VendorId)
                            || g.InstanceId.StartsWith("ROOT\\", StringComparison.OrdinalIgnoreCase)
                            || g.InstanceId.StartsWith("SWD\\", StringComparison.OrdinalIgnoreCase)
                            || Regex.IsMatch(g.Name, "Virtual Desktop|Parsec|spacedesk|Citrix|IddSample|Meta Virtual|Oculus|AnyDesk|TeamViewer|Indirect", RegexOptions.IgnoreCase))
                        {
                            g.IsVirtual = true;
                            if (!string.IsNullOrEmpty(g.Name)) s.VirtualAdapters.Add(g.Name);
                            continue;
                        }

                        g.WddmVer = GuessWddm(g.DriverVer, out g.WddmNum);
                        if (g.VendorId == "1002" && g.DeviceId == "7360")
                        {
                            s.BcDriverVer = g.DriverVer;
                            s.BcProblemCode = g.ProblemCode;
                            var mr = Regex.Match(g.InstanceId ?? "", @"REV_([0-9A-Fa-f]{2})", RegexOptions.IgnoreCase);
                            if (mr.Success) s.BcRevId = mr.Groups[1].Value.ToUpperInvariant();
                            if (g.IsDisplayOut) s.DirectMiniDp = true;
                        }
                        s.Gpus.Add(g);
                    }
                }
            }
            catch { }

            // Check AB38 Mini-DP audio
            try
            {
                using (var pci = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\PCI", false))
                    if (pci != null)
                        foreach (var k in pci.GetSubKeyNames())
                            if (k.IndexOf("VEN_1002", StringComparison.OrdinalIgnoreCase) >= 0 && k.IndexOf("DEV_AB38", StringComparison.OrdinalIgnoreCase) >= 0)
                            { s.HasAudioAB38 = true; break; }
            }
            catch { }

            // BC-160 registry knobs & SPPT
            var bc = s.Gpus.Find(x => x.VendorId == "1002" && x.DeviceId == "7360");
            if (bc != null && !string.IsNullOrEmpty(bc.ClassIndex))
            {
                try
                {
                    using (var k = Registry.LocalMachine.OpenSubKey(ClassRegSub + "\\" + bc.ClassIndex, false))
                    {
                        if (k != null)
                        {
                            s.DceVm        = ReadInt(k, "KMD_EnableDceVmSupport");
                            s.BackingStore = ReadInt(k, "KMD_BackingStoreMgrEnabled");
                            s.BacoSupport  = ReadInt(k, "PP_EnableBACOSupportFeature");
                            s.BacoUser     = ReadInt(k, "PP_UserBACOEnable");
                            s.GfxOff       = ReadInt(k, "PP_GfxOffControl");
                            s.GfxCgPg      = ReadInt(k, "DisableGfxCGPowerGating");
                            s.Ulps         = ReadInt(k, "EnableUlps");
                            s.D3ColdOff    = ReadInt(k, "DisableD3ColdSupport");
                            s.KmdTdr       = ReadInt(k, "KMD_TdrDelayInSeconds");
                            s.HybridMode   = ReadInt(k, "KMD_HybridGraphicsSupport");
                            s.MultiAdapter = ReadInt(k, "KMD_EnableMultiadapter");
                            var sppt = k.GetValue("PP_PhmSoftPowerPlayTable") as byte[];
                            if (sppt != null)
                            {
                                s.SpptBytes = sppt.Length;
                                if (sppt.Length >= 0x484)
                                {
                                    s.SpptLimitW   = BitConverter.ToUInt16(sppt, 0x1EE);
                                    s.SpptMaxMv    = BitConverter.ToUInt16(sppt, 0x24E) / 4;
                                    s.SpptFanAcRpm = BitConverter.ToUInt16(sppt, 0x478);
                                    s.SpptTargetC  = BitConverter.ToUInt16(sppt, 0x47E);
                                }
                            }
                        }
                    }
                }
                catch { }
            }

            // Fallback service-level knobs
            string svcName = s.BcDriverVer.StartsWith("32.0.21045.") ? "amduw23g-206089-9b4af6e9"
                : (s.BcDriverVer.StartsWith("31.0.24033.") ? "amduw23g" : "amdwddmg");
            string dsDir = "";
            try
            {
                using (var sv = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + svcName, false))
                {
                    if (sv != null)
                    {
                        if (s.HybridMode < 0) s.HybridMode = ReadInt(sv, "KMD_HybridGraphicsSupport");
                        if (s.BackingStore < 0) s.BackingStore = ReadInt(sv, "KMD_BackingStoreMgrEnabled");
                        if (s.DceVm < 0) s.DceVm = ReadInt(sv, "KMD_EnableDceVmSupport");
                        if (s.BacoSupport < 0) s.BacoSupport = ReadInt(sv, "PP_EnableBACOSupportFeature");
                        string img = sv.GetValue("ImagePath") as string;
                        if (!string.IsNullOrEmpty(img))
                        {
                            if (img.StartsWith(@"\SystemRoot\", StringComparison.OrdinalIgnoreCase))
                                img = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), img.Substring(12));
                            else if (img.StartsWith(@"System32\", StringComparison.OrdinalIgnoreCase))
                                img = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), img);
                            dsDir = Path.GetDirectoryName(img) ?? "";
                            if (File.Exists(img))
                            {
                                s.KmdSigStatus = CheckAuthenticodeFast(img, out s.KmdSignedValid);
                            }
                        }
                    }
                }
            }
            catch { }

            if (!string.IsNullOrEmpty(dsDir) && Directory.Exists(dsDir))
            {
                string gcf = Path.Combine(dsDir, "amdgcf.dat");
                if (File.Exists(gcf))
                {
                    s.HasGcfDat = true;
                    try
                    {
                        byte[] gb = File.ReadAllBytes(gcf);
                        uint cnt = gb.Length >= 4 ? BitConverter.ToUInt32(gb, 0) : 0;
                        var revs = new List<string>();
                        for (int i = 0; i < cnt && 12 + i * 3 + 2 < gb.Length; i++)
                        {
                            ushort raw = BitConverter.ToUInt16(gb, 12 + i * 3);
                            int did = (raw - 3 * i - 12) & 0xFFFF;
                            if (did == 0x7360) revs.Add(gb[12 + i * 3 + 2].ToString("X2"));
                        }
                        s.GcfRevs7360 = string.Join("/", revs.ToArray());
                        s.GcfHas7360 = string.IsNullOrEmpty(s.BcRevId)
                            ? revs.Count > 0
                            : revs.Contains(s.BcRevId.ToUpperInvariant());
                    }
                    catch { }
                }
                string xcPath = s.BcDriverVer.StartsWith("32.0.21045.")
                    ? Path.Combine(dsDir, "amdxc64.dll")
                    : @"C:\AMD_UMD_Custom\26.11.2\amdxc64.dll";
                if (File.Exists(xcPath))
                {
                    bool patched = CheckBytesAt(xcPath, 0x26B7E2, new byte[] { 0x8D, 0x41, 0xDC, 0x83, 0xF8, 0x03, 0xEB, 0x0F });
                    s.XcSignedValid = !patched;
                    s.XcSigStatus   = patched ? "Patched (FSR 4)" : "Valid (Stock AMD)";
                    if (patched)
                    {
                        string ffxPath = s.BcDriverVer.StartsWith("32.0.21045.")
                            ? Path.Combine(dsDir, "amdxcffx64.dll")
                            : @"C:\AMD_UMD_Custom\26.11.2\amdxcffx64.dll";
                        bool isFull = CheckBytesAt(ffxPath, 0x112949, new byte[] { 0x81,0x7C,0x24,0x34,0x8F,0x00,0x00,0x00,0x75,0x10,0x8B,0x4C,0x24,0x30,0x83,0xC1,0xD8,0x83,0xF9,0x27,0x90,0x90 });
                        bool isLite = CheckBytesAt(ffxPath, 0x111F14, new byte[] { 0x32,0xC9,0x81,0xFA,0x8F,0x00,0x00,0x00,0x75,0xE0,0xFF,0xC8,0x83,0xF8,0x7E,0x77,0xD9 });
                        s.Fsr4Mode = isFull ? "full" : (isLite ? "lite" : "lite");
                    }
                    else
                    {
                        s.Fsr4Mode = "stock";
                    }
                }
            }

            // Windows TDR, HAGS & MPO
            try
            {
                using (var gd = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", false))
                {
                    if (gd != null)
                    {
                        s.TdrDelay = ReadInt(gd, "TdrDelay");
                        s.HwSchMode = ReadInt(gd, "HwSchMode");
                    }
                }
                using (var dwm = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\Dwm", false))
                    if (dwm != null) s.MpoOverlay = ReadInt(dwm, "OverlayTestMode");
            }
            catch { }

            string sysDir = Environment.GetFolderPath(Environment.SpecialFolder.System);
            s.BootWakeActive = File.Exists(Path.Combine(sysDir, "BC160_AM5_BootWake.ps1"))
                            || File.Exists(Path.Combine(sysDir, @"Tasks\BC160_AM5_BootWake"));

            // Check Radeon.ID remnants in DriverStore INF names / descriptions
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
                                string prov = (k.GetValue("ProviderName") as string) ?? "";
                                string desc = (k.GetValue("DriverDesc") as string) ?? "";
                                if (prov.IndexOf("Amernime", StringComparison.OrdinalIgnoreCase) >= 0
                                    || prov.IndexOf("Radeon-ID", StringComparison.OrdinalIgnoreCase) >= 0
                                    || desc.IndexOf("R.ID", StringComparison.OrdinalIgnoreCase) >= 0)
                                { s.HasRadeonIdLeftovers = true; break; }
                            }
                        }
                }
            }
            catch { }

            return s;
        }

        // =====================================================================
        // Pure Rule Evaluator (easy to unit-test against ANY GPU2 scenario!)
        // =====================================================================
        public static ReadinessReport Evaluate(PlatformSnapshot s)
        {
            var r = new ReadinessReport { Snapshot = s };
            var items = r.Items;

            Action<CheckItem> add = it =>
            {
                items.Add(it);
                if (it.Status == CheckStatus.Fail) r.FailCount++;
                else if (it.Status == CheckStatus.Warn) r.WarnCount++;
                else if (it.Status == CheckStatus.Ok) r.OkCount++;
                if (it.CanAutoFix) r.FixableCount++;
            };

            var bc = s.Gpus.Find(g => g.VendorId == "1002" && g.DeviceId == "7360");
            var others = s.Gpus.FindAll(g => !(g.VendorId == "1002" && g.DeviceId == "7360") && !g.IsVirtual);
            var outGpu = others.Find(g => g.IsDisplayOut) ?? (others.Count > 0 ? others[0] : null);
            bool isHeadless = !s.DirectMiniDp && outGpu != null;
            bool isAm5Native = outGpu != null && outGpu.VendorId == "1002" && Am5NativeIds.Contains(outGpu.DeviceId);

            // 1. Display topology
            if (s.DirectMiniDp)
            {
                add(new CheckItem
                {
                    Category = "GPU2", Status = CheckStatus.Ok,
                    TitleRu = "Схема подключения монитора", TitleEn = "Display Output Topology",
                    CurrentRu = "Прямой Mini-DP (BC-160)", CurrentEn = "Direct Mini-DP (BC-160)",
                    DetailRu = "Оптимальный режим: нет потерь и зависаний cross-adapter вывода через вторую карту.",
                    DetailEn = "Optimal mode: zero cross-adapter copy overhead or secondary-GPU sync hangs."
                });
            }
            else if (outGpu != null)
            {
                add(new CheckItem
                {
                    Category = "GPU2", Status = CheckStatus.Info,
                    TitleRu = "Схема подключения монитора", TitleEn = "Display Output Topology",
                    CurrentRu = "Слепая BC-160 + " + (string.IsNullOrEmpty(outGpu.Name) ? outGpu.VendorId + ":" + outGpu.DeviceId : outGpu.Name),
                    CurrentEn = "Headless BC-160 + " + (string.IsNullOrEmpty(outGpu.Name) ? outGpu.VendorId + ":" + outGpu.DeviceId : outGpu.Name),
                    DetailRu = "Кадры передаются с BC-160 на карту вывода по шине PCIe — ниже проверка её совместимости.",
                    DetailEn = "Frames copy from BC-160 to the display GPU over PCIe — compatibility verified below."
                });
            }
            else
            {
                add(new CheckItem
                {
                    Category = "GPU2", Status = CheckStatus.Warn,
                    TitleRu = "Схема подключения монитора", TitleEn = "Display Output Topology",
                    CurrentRu = "Активный монитор не определён", CurrentEn = "Active monitor not detected",
                    DetailRu = "Проверьте подключение кабеля (Mini-DP в BC-160 или монитор во вторую видеокарту).",
                    DetailEn = "Verify display cable connection (Mini-DP on BC-160 or secondary GPU output)."
                });
            }

            // 2. Secondary GPU architecture, driver version, WDDM, VRAM & ProblemCode
            if (outGpu != null)
            {
                EvaluateSecondaryGpu(outGpu, add);
            }

            // 3. BC-160 presence & status
            if (bc == null)
            {
                add(new CheckItem
                {
                    Category = "BC160", Status = CheckStatus.Fail,
                    TitleRu = "Видеокарта AMD BC-160 (DEV_7360)", TitleEn = "AMD BC-160 Adapter (DEV_7360)",
                    CurrentRu = "Не обнаружена на шине PCIe", CurrentEn = "Not detected on PCIe bus",
                    DetailRu = "Проверьте питание 2x8-pin, контакт в слоте PCIe, Above 4G Decoding = ON в BIOS. Если карта пропала после ребута — обесточьте ПК на 2 минуты.",
                    DetailEn = "Check 2x8-pin power, PCIe seating, and Above 4G Decoding = ON. If missing after reboot, fully unplug PSU for 2 minutes."
                });
            }
            else
            {
                CheckStatus bcSt = bc.ProblemCode == 0 ? CheckStatus.Ok : CheckStatus.Fail;
                string pTxt = bc.ProblemCode == 0 ? "OK (CM_PROB_NONE)" : ("Ошибка Code " + bc.ProblemCode);
                string pDetRu = bc.ProblemCode == 0
                    ? "Карта корректно инициализирована в системе."
                    : (bc.ProblemCode == 43
                        ? "Код 43: переустановите драйвер v4.0 (с патчем amdgcf.dat) или включите AM5 BootWake на вкладке Инструменты."
                        : (bc.ProblemCode == 12
                            ? "Код 12 (не хватает ресурсов PCIe): включите Above 4G Decoding = ON и CSM = OFF в BIOS материнской платы."
                            : (bc.ProblemCode == 22
                                ? "Код 22: видеокарта отключена вручную в Диспетчере устройств — включите её."
                                : (bc.ProblemCode == 31
                                    ? "Код 31: драйвер не загрузился (конфликт с драйвером 2-й карты или старым кэшем) — переустановите с галкой Clean Install."
                                    : "Проверьте питание, PCIe и переустановите драйвер с галкой Clean Install."))));
                string pDetEn = bc.ProblemCode == 0
                    ? "Adapter initialized cleanly."
                    : (bc.ProblemCode == 43
                        ? "Code 43: reinstall v4.0 (with amdgcf.dat patch) or enable AM5 BootWake in Tools."
                        : (bc.ProblemCode == 12
                            ? "Code 12 (insufficient PCIe resources): enable Above 4G Decoding = ON and CSM = OFF in BIOS."
                            : (bc.ProblemCode == 22
                                ? "Code 22: adapter is disabled in Device Manager — re-enable it."
                                : (bc.ProblemCode == 31
                                    ? "Code 31: driver failed to load (conflict or stale cache) — reinstall with Clean Install."
                                    : "Check power, PCIe seating, and reinstall with Clean Install enabled."))));
                add(new CheckItem
                {
                    Category = "BC160", Status = bcSt,
                    TitleRu = "Статус AMD BC-160", TitleEn = "AMD BC-160 Device Status",
                    CurrentRu = pTxt, CurrentEn = bc.ProblemCode == 0 ? "OK (CM_PROB_NONE)" : ("Error Code " + bc.ProblemCode),
                    DetailRu = pDetRu, DetailEn = pDetEn
                });

                // PCIe link speed & width
                if (bc.PcieWidth > 0)
                {
                    string lkCur = "PCIe " + bc.PcieGen + ".0 x" + bc.PcieWidth + (bc.PcieMaxWidth > 0 ? (" (макс. " + bc.PcieMaxGen + ".0 x" + bc.PcieMaxWidth + ")") : "");
                    string lkCurEn = "PCIe " + bc.PcieGen + ".0 x" + bc.PcieWidth + (bc.PcieMaxWidth > 0 ? (" (max " + bc.PcieMaxGen + ".0 x" + bc.PcieMaxWidth + ")") : "");
                    CheckStatus lkSt = CheckStatus.Ok;
                    string lkDetRu = "Пропускной способности PCIe достаточно для игр и передачи кадров.";
                    string lkDetEn = "PCIe bandwidth is sufficient for gaming and cross-adapter frame copies.";
                    if (bc.PcieWidth <= 4 || bc.PcieGen <= 1)
                    {
                        lkSt = CheckStatus.Fail;
                        lkDetRu = "Узкая или медленная линия PCIe (райзер / чипсетный слот): на слепой сборке будут сильные потери FPS и фризы. Переставьте BC-160 в основной слот PCIe x16 от процессора.";
                        lkDetEn = "Narrow/slow PCIe link (riser or chipset slot): severe FPS loss and stutter on headless setups. Move BC-160 to the primary CPU PCIe x16 slot.";
                    }
                    else if (bc.PcieWidth < 16 || bc.PcieGen <= 2)
                    {
                        lkSt = CheckStatus.Warn;
                        lkDetRu = "Линия работает ниже максимума x16 (Gen3/Gen4). На слепой сборке желателен полноценный слот PCIe x16 от CPU.";
                        lkDetEn = "Link is running below full x16 Gen3/Gen4 speed. A primary CPU PCIe x16 slot is recommended for headless mode.";
                    }
                    add(new CheckItem
                    {
                        Category = "BC160", Status = lkSt,
                        TitleRu = "Линия PCIe (скорость и ширина)", TitleEn = "PCIe Link Speed & Width",
                        CurrentRu = lkCur, CurrentEn = lkCurEn,
                        DetailRu = lkDetRu, DetailEn = lkDetEn
                    });
                }
            }

            // 4. BC-160 driver version & amdgcf.dat
            if (!string.IsNullOrEmpty(s.BcDriverVer))
            {
                bool isNat26 = s.BcDriverVer.StartsWith("32.0.21045.");
                bool isLeg   = s.BcDriverVer.StartsWith("31.0.24033.") || s.BcDriverVer.StartsWith("31.0.12029.");
                add(new CheckItem
                {
                    Category = "DRIVER",
                    Status = isNat26 ? CheckStatus.Ok : (isLeg ? CheckStatus.Warn : CheckStatus.Fail),
                    TitleRu = "Версия драйвера BC-160", TitleEn = "BC-160 Driver Version",
                    CurrentRu = isNat26 ? ("Native WHQL 26.11.2 (" + s.BcDriverVer + ")") : s.BcDriverVer,
                    CurrentEn = isNat26 ? ("Native WHQL 26.11.2 (" + s.BcDriverVer + ")") : s.BcDriverVer,
                    DetailRu = isNat26 ? "Актуальное нативное ядро WHQL 26.11.2 (WDDM 3.2)."
                        : (isLeg ? "Старая ветка v3.x — рекомендуется обновиться до v4.0 (Native WHQL 26.11.2)."
                                 : "Нештатный или базовый драйвер — установите пакет v4.0 через BC160_Installer.exe."),
                    DetailEn = isNat26 ? "Up-to-date Native WHQL 26.11.2 kernel (WDDM 3.2)."
                        : (isLeg ? "Legacy v3.x branch — upgrade to v4.0 (Native WHQL 26.11.2)."
                                 : "Unexpected or basic driver — install v4.0 using BC160_Installer.exe.")
                });

                if (isNat26)
                {
                    string revTag = string.IsNullOrEmpty(s.BcRevId) ? "7360" : ("7360:" + s.BcRevId);
                    string revsFound = string.IsNullOrEmpty(s.GcfRevs7360) ? "нет" : s.GcfRevs7360;
                    add(new CheckItem
                    {
                        Category = "DRIVER",
                        Status = (s.HasGcfDat && s.GcfHas7360) ? CheckStatus.Ok : CheckStatus.Fail,
                        TitleRu = "Белый список чипов (amdgcf.dat)", TitleEn = "Chip Whitelist (amdgcf.dat)",
                        CurrentRu = (s.HasGcfDat && s.GcfHas7360) ? ("BC-160 (" + revTag + ") добавлена") : ("Нет " + revTag + " (в таблице: " + revsFound + ")"),
                        CurrentEn = (s.HasGcfDat && s.GcfHas7360) ? ("BC-160 (" + revTag + ") present") : ("Missing " + revTag + " (found: " + (string.IsNullOrEmpty(s.GcfRevs7360) ? "none" : s.GcfRevs7360) + ")"),
                        DetailRu = (s.HasGcfDat && s.GcfHas7360) ? "amdkmdag.sys остаётся нетронутым WHQL без Кода 43." : "Нажмите «Исправить настройки» (добавит ревизии 7360:C0–C7 и вашу REV_" + s.BcRevId + "), иначе будет Код 43!",
                        DetailEn = (s.HasGcfDat && s.GcfHas7360) ? "amdkmdag.sys stays untouched WHQL without Code 43." : "Click Fix Settings (adds 7360:C0–C7 plus your REV_" + s.BcRevId + ") to prevent Code 43!",
                        CanAutoFix = !(s.HasGcfDat && s.GcfHas7360)
                    });
                }
            }

            // 5. Mini-DP Audio (only relevant for Direct Mini-DP)
            if (s.DirectMiniDp)
            {
                add(new CheckItem
                {
                    Category = "BC160",
                    Status = s.HasAudioAB38 ? CheckStatus.Ok : CheckStatus.Warn,
                    TitleRu = "Звук по Mini-DP (1002:AB38)", TitleEn = "Mini-DP Audio (1002:AB38)",
                    CurrentRu = s.HasAudioAB38 ? "Разблокирован" : "Скрыт заводом",
                    CurrentEn = s.HasAudioAB38 ? "Unlocked" : "Hidden by VBIOS",
                    DetailRu = s.HasAudioAB38 ? "Аудиовыход DisplayPort/HDMI доступен при Secure Boot ON." : "Если нужен звук на монитор/ТВ — запустите «Анлокер звука» на вкладке Инструменты.",
                    DetailEn = s.HasAudioAB38 ? "DisplayPort/HDMI audio active with Secure Boot ON." : "Run Audio Unlocker in the Tools tab if you need monitor/TV audio."
                });
            }

            // 6. OS Build
            if (s.OsBuild > 0)
            {
                CheckStatus osSt = s.OsBuild >= 19041 ? CheckStatus.Ok : (s.OsBuild >= 17134 ? CheckStatus.Warn : CheckStatus.Fail);
                add(new CheckItem
                {
                    Category = "SYSTEM", Status = osSt,
                    TitleRu = "Версия Windows", TitleEn = "Windows OS Version",
                    CurrentRu = s.OsCaption + " (Build " + s.OsBuild + "." + s.OsUbr + ")",
                    CurrentEn = s.OsCaption + " (Build " + s.OsBuild + "." + s.OsUbr + ")",
                    DetailRu = osSt == CheckStatus.Ok ? "Полная поддержка WDDM 2.7–3.2 и выбора основной видеокарты."
                        : (osSt == CheckStatus.Warn ? "Устаревшая сборка Windows 10 — рекомендуется 21H2/22H2 (19044/19045) или Windows 11."
                                                    : "Сборка старше Windows 10 1803 — нет меню выбора видеокарты в Настройках графики!"),
                    DetailEn = osSt == CheckStatus.Ok ? "Full WDDM 2.7–3.2 & per-app GPU selection support."
                        : (osSt == CheckStatus.Warn ? "Outdated Windows 10 build — 21H2/22H2 (19044/19045) or Windows 11 recommended."
                                                    : "Older than Windows 10 1803 — missing Windows Graphics Settings GPU selector!")
                });
            }

            // 7. RAM
            if (s.RamGB > 0)
            {
                CheckStatus ramSt = s.RamGB >= 11.5 ? CheckStatus.Ok : (s.RamGB >= 7.5 ? CheckStatus.Warn : CheckStatus.Fail);
                add(new CheckItem
                {
                    Category = "SYSTEM", Status = ramSt,
                    TitleRu = "Оперативная память (RAM)", TitleEn = "System Memory (RAM)",
                    CurrentRu = string.Format(CultureInfo.InvariantCulture, "{0:0.0} ГБ", s.RamGB),
                    CurrentEn = string.Format(CultureInfo.InvariantCulture, "{0:0.0} GB", s.RamGB),
                    DetailRu = ramSt == CheckStatus.Ok ? "Объём памяти достаточный для игр и буферов обмена между GPU."
                        : (ramSt == CheckStatus.Warn ? "Мало памяти для современных DX12 игр на карте с 8 ГБ VRAM (лучше 16 ГБ+)."
                                                     : "Критически мало ОЗУ (< 8 ГБ) — возможны вылеты и фризы на слепой сборке."),
                    DetailEn = ramSt == CheckStatus.Ok ? "Sufficient RAM for games and cross-adapter buffers."
                        : (ramSt == CheckStatus.Warn ? "Low RAM for modern DX12 games with 8 GB VRAM (16 GB+ recommended)."
                                                     : "Critically low RAM (< 8 GB) — expect crashes/stutters on headless setups.")
                });
            }

            // 8. Pagefile
            {
                CheckStatus pfSt = s.PagefileMB >= 8192 ? CheckStatus.Ok : (s.PagefileMB >= 1024 ? CheckStatus.Warn : CheckStatus.Fail);
                string pfCur = s.PagefileMB <= 0 ? "Отключён (0 МБ)" : (s.PagefileMB + " МБ" + (s.PagefileAuto ? " (авто)" : ""));
                string pfCurEn = s.PagefileMB <= 0 ? "Disabled (0 MB)" : (s.PagefileMB + " MB" + (s.PagefileAuto ? " (auto)" : ""));
                add(new CheckItem
                {
                    Category = "SYSTEM", Status = pfSt,
                    TitleRu = "Файл подкачки Windows", TitleEn = "Windows Pagefile",
                    CurrentRu = pfCur, CurrentEn = pfCurEn,
                    DetailRu = pfSt == CheckStatus.Ok ? "Запас виртуальной памяти в норме."
                        : (pfSt == CheckStatus.Warn ? "Рекомендуется минимум 8–16 ГБ для тяжёлых DX12 игр (RE Engine / UE5 / Cyberpunk) на 8 ГБ VRAM."
                                                    : "Файл подкачки отключён — игры будут вылетать с нехваткой памяти / DXGI_ERROR_DEVICE_REMOVED!"),
                    DetailEn = pfSt == CheckStatus.Ok ? "Virtual memory headroom is healthy."
                        : (pfSt == CheckStatus.Warn ? "8–16 GB recommended for heavy DX12 games (RE Engine / UE5 / Cyberpunk) on 8 GB VRAM."
                                                    : "Pagefile disabled — games will crash with out-of-memory / DXGI_ERROR_DEVICE_REMOVED!")
                });
            }

            // 8b. Free disk space on C:
            if (s.FreeDiskCGB > 0)
            {
                CheckStatus dkSt = s.FreeDiskCGB >= 15.0 ? CheckStatus.Ok : (s.FreeDiskCGB >= 5.0 ? CheckStatus.Warn : CheckStatus.Fail);
                add(new CheckItem
                {
                    Category = "SYSTEM", Status = dkSt,
                    TitleRu = "Свободное место на диске C:", TitleEn = "Free Disk Space (C:)",
                    CurrentRu = string.Format(CultureInfo.InvariantCulture, "{0:0.0} ГБ свободно", s.FreeDiskCGB),
                    CurrentEn = string.Format(CultureInfo.InvariantCulture, "{0:0.0} GB free", s.FreeDiskCGB),
                    DetailRu = dkSt == CheckStatus.Ok ? "Достаточно для драйвера, бэкапов, кэша шейдеров и файла подкачки."
                        : (dkSt == CheckStatus.Warn ? "Мало места на C: (< 15 ГБ) — может не хватить на бэкап, файл подкачки или кэш шейдеров DX12."
                                                   : "Критически мало места на C: (< 5 ГБ) — установка драйвера и работа игр могут падать!"),
                    DetailEn = dkSt == CheckStatus.Ok ? "Enough space for DriverStore, backups, shader cache and pagefile."
                        : (dkSt == CheckStatus.Warn ? "Low free space on C: (< 15 GB) for backups, pagefile, or DX12 shader cache."
                                                   : "Critically low space on C: (< 5 GB) — driver installs and games may fail!")
                });
            }

            // 9. UEFI vs Legacy BIOS
            if (s.FirmwareType > 0)
            {
                bool isUefi = s.FirmwareType == 2;
                add(new CheckItem
                {
                    Category = "SYSTEM", Status = isUefi ? CheckStatus.Ok : CheckStatus.Warn,
                    TitleRu = "Режим загрузки материнской платы", TitleEn = "Motherboard Boot Mode",
                    CurrentRu = isUefi ? "UEFI" : "Legacy BIOS (CSM)",
                    CurrentEn = isUefi ? "UEFI" : "Legacy BIOS (CSM)",
                    DetailRu = isUefi ? "Поддерживается Above 4G Decoding и UEFI-анлокер звука Mini-DP."
                        : "Включён Legacy/CSM — для стабильного старта BC-160 и звука Mini-DP рекомендуется перевести BIOS в UEFI (CSM = Disabled).",
                    DetailEn = isUefi ? "Supports Above 4G Decoding and UEFI Mini-DP Audio Unlocker."
                        : "Legacy/CSM detected — UEFI mode (CSM = Disabled) is recommended for BC-160 stability and Mini-DP audio."
                });
            }

            // 10. Windows Fast Startup
            if (s.Hiberboot >= 0)
            {
                add(new CheckItem
                {
                    Category = "SYSTEM", Status = s.Hiberboot == 0 ? CheckStatus.Ok : CheckStatus.Warn,
                    TitleRu = "Быстрый запуск Windows", TitleEn = "Windows Fast Startup",
                    CurrentRu = s.Hiberboot == 0 ? "Выключен (рекомендуется)" : "Включён (HiberbootEnabled=1)",
                    CurrentEn = s.Hiberboot == 0 ? "Disabled (recommended)" : "Enabled (HiberbootEnabled=1)",
                    DetailRu = s.Hiberboot == 0 ? "Карта чисто инициализируется при каждом включении ПК."
                        : "Быстрый запуск мешает сбросу контроллера SMC на BC-160 (риск турбины 100% и Кода 43 при старте).",
                    DetailEn = s.Hiberboot == 0 ? "Clean GPU init on every cold boot."
                        : "Fast Startup skips full SMC reset on BC-160 (can cause 100% fan or Code 43).",
                    CanAutoFix = (s.Hiberboot != 0)
                });
            }

            // 11. PCIe ASPM
            if (s.AspmAc >= 0)
            {
                add(new CheckItem
                {
                    Category = "SYSTEM", Status = s.AspmAc == 0 ? CheckStatus.Ok : CheckStatus.Warn,
                    TitleRu = "Энергосбережение шины PCIe (ASPM)", TitleEn = "PCIe Link Power Saving (ASPM)",
                    CurrentRu = s.AspmAc == 0 ? "Выключено (0)" : ("Включено (индекс " + s.AspmAc + ")"),
                    CurrentEn = s.AspmAc == 0 ? "Off (0)" : ("Enabled (index " + s.AspmAc + ")"),
                    DetailRu = s.AspmAc == 0 ? "Шина PCIe не уходит в глубокий сон." : "Может вызывать отвал карты и фризы на двух видеокартах. Выключается кнопкой «Исправить настройки».",
                    DetailEn = s.AspmAc == 0 ? "PCIe link stays awake." : "Can cause GPU drops and stutters on dual-GPU rigs. Click Fix Settings.",
                    CanAutoFix = (s.AspmAc != 0)
                });
            }

            // 12. Stability / SMC / Headless flags
            if (bc != null)
            {
                var missing = new List<string>();
                if (s.TdrDelay < 10) missing.Add("TdrDelay<10");
                if (s.KmdTdr < 10) missing.Add("KmdTdr<10");
                if (s.Ulps != 0) missing.Add("ULPS!=0");
                if (s.BacoSupport != 0 || s.BacoUser != 0) missing.Add("BACO!=0");
                if (s.BackingStore != 0 && s.BcDriverVer.StartsWith("32.0.21045.")) missing.Add("BackingStore!=0");
                if (s.DirectMiniDp && s.DceVm != 1) missing.Add("DceVm!=1");
                if (isHeadless && isAm5Native && s.MultiAdapter != 1) missing.Add("Multiadapter!=1");
                if (isHeadless && !isAm5Native && s.HybridMode != 1) missing.Add("Hybrid!=1");
                if (isHeadless && s.GfxOff != 0) missing.Add("GfxOff!=0");
                if (isHeadless && s.GfxCgPg != 1) missing.Add("GfxCG!=1");

                add(new CheckItem
                {
                    Category = "DRIVER",
                    Status = missing.Count == 0 ? CheckStatus.Ok : (missing.Contains("DceVm!=1") ? CheckStatus.Fail : CheckStatus.Warn),
                    TitleRu = "Настройки стабильности и питания BC-160", TitleEn = "BC-160 Stability & Power Tweaks",
                    CurrentRu = missing.Count == 0 ? "Все активны" : ("Не хватает (" + missing.Count + ")"),
                    CurrentEn = missing.Count == 0 ? "All active" : ("Missing (" + missing.Count + ")"),
                    DetailRu = missing.Count == 0
                        ? "TDR=10s, ULPS=0, BACO=0, BackingStore=0 и режим вывода настроены."
                        : ("Не задано: " + string.Join(", ", missing.ToArray()) + ". Нажмите «Исправить настройки» ниже — параметры применятся в реестре без переустановки драйвера."),
                    DetailEn = missing.Count == 0
                        ? "TDR=10s, ULPS=0, BACO=0, BackingStore=0 and display mode are all set."
                        : ("Missing: " + string.Join(", ", missing.ToArray()) + ". Click Fix Settings below to apply registry tweaks without reinstalling."),
                    CanAutoFix = missing.Count > 0
                });

                // 13. SPPT
                if (s.SpptBytes >= 1000)
                {
                    string spptInfo = s.SpptLimitW > 0
                        ? (s.SpptLimitW + " Вт / " + s.SpptMaxMv + " мВ / кулер " + s.SpptFanAcRpm + " RPM (" + s.SpptTargetC + "°C)")
                        : (s.SpptBytes + " байт");
                    string spptInfoEn = s.SpptLimitW > 0
                        ? (s.SpptLimitW + "W / " + s.SpptMaxMv + "mV / fan " + s.SpptFanAcRpm + " RPM (" + s.SpptTargetC + "°C)")
                        : (s.SpptBytes + " bytes");
                    add(new CheckItem
                    {
                        Category = "BC160", Status = CheckStatus.Ok,
                        TitleRu = "Профиль питания и кулера (SPPT)", TitleEn = "Power & Fan Profile (SPPT)",
                        CurrentRu = spptInfo, CurrentEn = spptInfoEn,
                        DetailRu = "Ползунки разгона в Adrenalin и кривая турбины активны (можно подстроить в MorePowerTool).",
                        DetailEn = "Adrenalin tuning sliders and fan curve active (tunable via MorePowerTool)."
                    });
                }
                else
                {
                    add(new CheckItem
                    {
                        Category = "BC160", Status = CheckStatus.Warn,
                        TitleRu = "Профиль питания и кулера (SPPT)", TitleEn = "Power & Fan Profile (SPPT)",
                        CurrentRu = "Не задан (сток VBIOS)", CurrentEn = "Not set (stock VBIOS)",
                        DetailRu = "Без SPPT действуют заводские майнинговые лимиты (~100 Вт) и шумная стоковая турбина.",
                        DetailEn = "Without SPPT, raw mining VBIOS limits (~100W) and loud stock fan curve apply."
                    });
                }
            }

            // 14. Windows MPO & HAGS (dual-GPU note)
            if (isHeadless)
            {
                add(new CheckItem
                {
                    Category = "DRIVER", Status = s.MpoOverlay == 5 ? CheckStatus.Ok : CheckStatus.Info,
                    TitleRu = "Windows MPO (для двух видеокарт)", TitleEn = "Windows MPO (dual-GPU)",
                    CurrentRu = s.MpoOverlay == 5 ? "Отключён (OverlayTestMode=5)" : "Сток Windows (включён)",
                    CurrentEn = s.MpoOverlay == 5 ? "Disabled (OverlayTestMode=5)" : "Stock Windows (enabled)",
                    DetailRu = s.MpoOverlay == 5 ? "Снижает риск морганий и вылетов при выводе через вторую карту."
                        : "При фризах окон, полосах на AM5 или вылетах DXGI отключите MPO на вкладке Инструменты.",
                    DetailEn = s.MpoOverlay == 5 ? "Reduces flicker and cross-adapter freezes."
                        : "If you see freezes, AM5 2D stripes, or DXGI hangs, disable MPO in Tools."
                });
                if (s.HwSchMode == 2)
                {
                    add(new CheckItem
                    {
                        Category = "SYSTEM", Status = CheckStatus.Info,
                        TitleRu = "Планирование GPU (HAGS)", TitleEn = "GPU Scheduling (HAGS)",
                        CurrentRu = "Включено (HwSchMode=2)", CurrentEn = "Enabled (HwSchMode=2)",
                        DetailRu = "На некоторых связках из двух видеокарт HAGS вызывает микрофризы или TDR — при проблемах попробуйте выключить в настройках Windows.",
                        DetailEn = "HAGS can cause stutters or TDR on some dual-GPU rigs — try disabling it in Windows Graphics Settings if unstable."
                    });
                }
            }

            // 15. Driver hygiene (R.ID leftovers)
            if (s.HasRadeonIdLeftovers)
            {
                add(new CheckItem
                {
                    Category = "DRIVER", Status = CheckStatus.Warn,
                    TitleRu = "Остатки старого драйвера Radeon.ID", TitleEn = "Legacy Radeon.ID Leftovers",
                    CurrentRu = "Обнаружены записи R.ID / Amernime", CurrentEn = "R.ID / Amernime entries found",
                    DetailRu = "Могут конфликтовать с нативным WHQL 26.11.2 — выполните переустановку с галкой Clean Install.",
                    DetailEn = "May conflict with Native WHQL 26.11.2 — reinstall with Clean Install enabled."
                });
            }

            // 16. Virtual display adapters info
            if (s.VirtualAdapters.Count > 0)
            {
                add(new CheckItem
                {
                    Category = "SYSTEM", Status = CheckStatus.Info,
                    TitleRu = "Виртуальные дисплеи", TitleEn = "Virtual Display Adapters",
                    CurrentRu = string.Join(", ", s.VirtualAdapters.ToArray()),
                    CurrentEn = string.Join(", ", s.VirtualAdapters.ToArray()),
                    DetailRu = "Для VR/стриминга допустимо, но при диагностике вылетов лучше временно отключать.",
                    DetailEn = "Normal for VR/streaming apps, though disabling temporarily helps isolate crashes."
                });
            }

            // 17. Anti-cheat & driver signatures
            if (s.TestSigningOn)
            {
                add(new CheckItem
                {
                    Category = "SECURITY", Status = CheckStatus.Warn,
                    TitleRu = "Тестовый режим Windows (Test Signing)", TitleEn = "Windows Test Signing Mode",
                    CurrentRu = "ВКЛЮЧЁН (блокирует античиты)", CurrentEn = "ON (blocks anti-cheats)",
                    DetailRu = "Для нашего драйвера v4.0 тестовый режим НЕ нужен — выключите его (`bcdedit /set testsigning off`).",
                    DetailEn = "v4.0 does NOT need Test Signing — disable it (`bcdedit /set testsigning off`)."
                });
            }
            if (!string.IsNullOrEmpty(s.BcDriverVer))
            {
                bool fsrActive = (s.Fsr4Mode == "lite" || s.Fsr4Mode == "full");
                add(new CheckItem
                {
                    Category = "SECURITY",
                    Status = !s.KmdSignedValid ? CheckStatus.Fail : (fsrActive ? CheckStatus.Info : CheckStatus.Ok),
                    TitleRu = "Подписи ядра и режим античита", TitleEn = "Kernel Signatures & Anti-Cheat Mode",
                    CurrentRu = !s.KmdSignedValid ? ("KMD: " + s.KmdSigStatus) : (fsrActive ? ("KMD WHQL OK | FSR 4 (" + s.Fsr4Mode.ToUpperInvariant() + ") ВКЛ") : "KMD WHQL OK | Stock AMD (EAC OK)"),
                    CurrentEn = !s.KmdSignedValid ? ("KMD: " + s.KmdSigStatus) : (fsrActive ? ("KMD WHQL OK | FSR 4 (" + s.Fsr4Mode.ToUpperInvariant() + ") ON") : "KMD WHQL OK | Stock AMD (EAC OK)"),
                    DetailRu = !s.KmdSignedValid ? "Ядро не имеет подписи Microsoft WHQL — переустановите v4.0."
                        : (fsrActive ? "Перед запуском онлайн-игр (PUBG / Fortnite / CS2 / Valorant / EAC) переключите трей на красный значок AC."
                                     : "Все библиотеки подписаны Microsoft / AMD — готово для игр с античитами."),
                    DetailEn = !s.KmdSignedValid ? "Kernel lacks Microsoft WHQL signature — reinstall v4.0."
                        : (fsrActive ? "Switch tray icon to RED (AC / Stock) before online anti-cheat games."
                                     : "All binaries are Microsoft/AMD signed — ready for anti-cheat games.")
                });
            }

            return r;
        }

        private static void EvaluateSecondaryGpu(GpuRecord g, Action<CheckItem> add)
        {
            string label = string.IsNullOrEmpty(g.Name) ? (g.VendorId + ":" + g.DeviceId) : g.Name;

            // Missing driver (Microsoft Basic Display Adapter)
            if (g.IsBasicDisp)
            {
                add(new CheckItem
                {
                    Category = "GPU2", Status = CheckStatus.Fail,
                    TitleRu = "Драйвер второй видеокарты", TitleEn = "Secondary GPU Driver",
                    CurrentRu = label + " (нет драйвера)", CurrentEn = label + " (no driver)",
                    DetailRu = "На видеокарте вывода работает базовый драйвер Windows без аппаратного ускорения и WDDM 2+. Поставьте официальный драйвер на карту вывода (для AMD — включите галку авто-установки 2-й AMD).",
                    DetailEn = "Display GPU is running Microsoft Basic Display Adapter (no WDDM 2+ offload). Install its proper driver."
                });
                return;
            }

            // Device error on GPU2
            if (g.ProblemCode != 0)
            {
                add(new CheckItem
                {
                    Category = "GPU2", Status = CheckStatus.Fail,
                    TitleRu = "Статус второй видеокарты", TitleEn = "Secondary GPU Status",
                    CurrentRu = label + " (Ошибка Code " + g.ProblemCode + ")",
                    CurrentEn = label + " (Error Code " + g.ProblemCode + ")",
                    DetailRu = "Вторая видеокарта работает с ошибкой — переустановите на неё драйвер.",
                    DetailEn = "Secondary GPU reports an error — reinstall its display driver."
                });
            }

            // Architecture / model check + WDDM + driver version
            if (g.VendorId == "10DE")
            {
                int nvVer = ParseNvidiaShortVer(g.DriverVer); // e.g. 34201, 39135, 47482, 56094
                string nvStr = nvVer > 0 ? (nvVer / 100.0).ToString("0.00", CultureInfo.InvariantCulture) : g.DriverVer;
                // Check DeviceId first so a GTX 1060 on an old driver isn't falsely called a Fermi card!
                bool devIsTesla = Regex.IsMatch(g.DeviceId, "^(0A6|0A2|0A3|0CA|0CB|05E|05F|060|061|062|063|064|065|06E|04|01|02|03)", RegexOptions.IgnoreCase);
                bool devIsFermi = !devIsTesla && Regex.IsMatch(g.DeviceId, "^(0DC|0DD|0DE|0DF|0E2|0E3|0F0|06C|06D|104|105|107|108|109|114|121|124)", RegexOptions.IgnoreCase);
                bool devIsKnownModern = !devIsTesla && !devIsFermi && Regex.IsMatch(g.DeviceId, "^(0FC|0FE|0FF|118|119|11A|11C|11E|128|13|14|15|16|17|1B|1C|1D|1E|1F|21|22|24|25|26|27|28|2B|2C|2D)", RegexOptions.IgnoreCase);

                if (devIsTesla || (g.WddmNum > 0 && g.WddmNum < 2.0 && !devIsKnownModern))
                {
                    add(new CheckItem
                    {
                        Category = "GPU2", Status = CheckStatus.Fail,
                        TitleRu = "Совместимость второй видеокарты (NVIDIA)", TitleEn = "Secondary GPU Compatibility (NVIDIA)",
                        CurrentRu = label + " | v" + nvStr + " | WDDM " + g.WddmVer,
                        CurrentEn = label + " | v" + nvStr + " | WDDM " + g.WddmVer,
                        DetailRu = "КРИТИЧНО: очень старая карта NVIDIA (Tesla / WDDM < 2.0, без DX12). Windows 10/11 НЕ умеет назначать BC-160 основной через такую карту. Замените на минимум Kepler (GT 710/730 470+), Maxwell (GTX 750), Pascal (GT 1030) или используйте кабель Mini-DP прямо в BC-160.",
                        DetailEn = "CRITICAL: Legacy NVIDIA Tesla (WDDM < 2.0, no DX12). Windows cannot route BC-160 as High-Performance GPU through it. Upgrade to Kepler (470+), Maxwell, Pascal, or use Mini-DP."
                    });
                }
                else if (devIsFermi)
                {
                    add(new CheckItem
                    {
                        Category = "GPU2", Status = CheckStatus.Fail,
                        TitleRu = "Совместимость второй видеокарты (NVIDIA)", TitleEn = "Secondary GPU Compatibility (NVIDIA)",
                        CurrentRu = label + " | v" + nvStr + " | WDDM " + g.WddmVer,
                        CurrentEn = label + " | v" + nvStr + " | WDDM " + g.WddmVer,
                        DetailRu = "Архитектура NVIDIA Fermi (финальный драйвер 391.35): частые зависания синхронизации DX12 (0x887A0006) и вылеты на стыках катсцен со слепой BC-160. Нужна минимум Kepler (470+) / Maxwell / Pascal или прямой Mini-DP.",
                        DetailEn = "NVIDIA Fermi (final driver 391.35): known DX12 sync hangs (0x887A0006) with headless BC-160. Use Kepler (470+), Maxwell, Pascal, or direct Mini-DP."
                    });
                }
                else if ((g.WddmNum > 0 && g.WddmNum < 2.0) || (nvVer > 0 && nvVer < 41000))
                {
                    add(new CheckItem
                    {
                        Category = "GPU2", Status = CheckStatus.Fail,
                        TitleRu = "Критически старый драйвер NVIDIA", TitleEn = "Critically Outdated NVIDIA Driver",
                        CurrentRu = label + " | v" + nvStr + " | WDDM " + g.WddmVer,
                        CurrentEn = label + " | v" + nvStr + " | WDDM " + g.WddmVer,
                        DetailRu = "Драйвер второй карты NVIDIA слишком старый (< 410.00 / WDDM " + g.WddmVer + "). Обновите драйвер до 474.xx+ (Kepler) или актуального (Maxwell/Pascal/RTX) с сайта NVIDIA.",
                        DetailEn = "Secondary NVIDIA driver is critically outdated (< 410.00 / WDDM " + g.WddmVer + "). Update to 474.xx+ (Kepler) or latest (Maxwell/Pascal/RTX)."
                    });
                }
                else if (nvVer > 0 && nvVer < 47000)
                {
                    add(new CheckItem
                    {
                        Category = "GPU2", Status = CheckStatus.Warn,
                        TitleRu = "Версия драйвера второй NVIDIA", TitleEn = "Secondary NVIDIA Driver Version",
                        CurrentRu = label + " | v" + nvStr + " | WDDM " + g.WddmVer,
                        CurrentEn = label + " | v" + nvStr + " | WDDM " + g.WddmVer,
                        DetailRu = "Драйвер NVIDIA ниже 470.00 — обновите до 474.xx+ (для Kepler) или актуального (для Maxwell/Pascal+), чтобы не было сбоев DX12/Vulkan.",
                        DetailEn = "NVIDIA driver is older than 470.00 — update to 474.xx+ (Kepler) or latest (Maxwell/Pascal+)."
                    });
                }
                else
                {
                    add(new CheckItem
                    {
                        Category = "GPU2", Status = CheckStatus.Ok,
                        TitleRu = "Совместимость второй видеокарты (NVIDIA)", TitleEn = "Secondary GPU Compatibility (NVIDIA)",
                        CurrentRu = label + " | v" + nvStr + " | WDDM " + g.WddmVer,
                        CurrentEn = label + " | v" + nvStr + " | WDDM " + g.WddmVer,
                        DetailRu = "Отлично подходит для вывода изображения со слепой BC-160 (WDDM 2.x/3.x).",
                        DetailEn = "Fully compatible display GPU for headless BC-160 (WDDM 2.x/3.x)."
                    });
                }
            }
            else if (g.VendorId == "8086")
            {
                bool isVeryOldIntel = (g.WddmNum > 0 && g.WddmNum < 2.0) || Regex.IsMatch(g.DeviceId, "^(004|010|011|012|015|016|2E|2A)", RegexOptions.IgnoreCase);
                if (isVeryOldIntel)
                {
                    add(new CheckItem
                    {
                        Category = "GPU2", Status = CheckStatus.Fail,
                        TitleRu = "Совместимость встройки Intel", TitleEn = "Intel iGPU Compatibility",
                        CurrentRu = label + " | v" + g.DriverVer + " | WDDM " + g.WddmVer,
                        CurrentEn = label + " | v" + g.DriverVer + " | WDDM " + g.WddmVer,
                        DetailRu = "Очень старая графика Intel (Ivy Bridge и старше, WDDM < 2.0). Нет нормального cross-adapter вывода DX12 — нужен Haswell+ (4xxx), затычка Kepler+/Maxwell+ или Mini-DP.",
                        DetailEn = "Legacy Intel graphics (Ivy Bridge or older, WDDM < 2.0). Lacks modern DX12 cross-adapter offload."
                    });
                }
                else
                {
                    bool oldIntelDrv = g.DriverAgeDays > 1825 && g.WddmNum < 2.7;
                    add(new CheckItem
                    {
                        Category = "GPU2", Status = oldIntelDrv ? CheckStatus.Warn : CheckStatus.Ok,
                        TitleRu = "Совместимость встройки Intel", TitleEn = "Intel iGPU Compatibility",
                        CurrentRu = label + " | v" + g.DriverVer + " | WDDM " + g.WddmVer + (string.IsNullOrEmpty(g.DriverDate) ? "" : (" (" + g.DriverDate + ")")),
                        CurrentEn = label + " | v" + g.DriverVer + " | WDDM " + g.WddmVer + (string.IsNullOrEmpty(g.DriverDate) ? "" : (" (" + g.DriverDate + ")")),
                        DetailRu = oldIntelDrv ? "Совместима, но драйвер старше 5 лет (WDDM < 2.7) — при вылетах обновите драйвер Intel." : "Полностью совместима для вывода изображения со слепой BC-160.",
                        DetailEn = oldIntelDrv ? "Compatible, but driver is >5 years old (WDDM < 2.7) — consider updating Intel driver." : "Fully compatible display GPU for headless BC-160."
                    });
                }
            }
            else if (g.VendorId == "1002")
            {
                bool isNatAm5 = Am5NativeIds.Contains(g.DeviceId);
                bool isKnownSide = Am5Rdna3Ids.Contains(g.DeviceId) || Am4VegaIds.Contains(g.DeviceId) || RxVegaIds.Contains(g.DeviceId) || PolarisIds.Contains(g.DeviceId);
                bool isLegacyTerascale = g.WddmNum > 0 && g.WddmNum < 2.0;
                bool isOldBranch = !isLegacyTerascale && isKnownSide && g.WddmNum > 0 && g.WddmNum < 2.7;

                if (isLegacyTerascale)
                {
                    add(new CheckItem
                    {
                        Category = "GPU2", Status = CheckStatus.Fail,
                        TitleRu = "Совместимость второй AMD", TitleEn = "Secondary AMD GPU Compatibility",
                        CurrentRu = label + " | v" + g.DriverVer + " | WDDM " + g.WddmVer,
                        CurrentEn = label + " | v" + g.DriverVer + " | WDDM " + g.WddmVer,
                        DetailRu = "Очень старая карта AMD (HD 5000/6000 или критически старый драйвер WDDM < 2.0). Нужна минимум GCN (HD 7000/R7/R9) / Polaris / Vega / AM5 или Mini-DP.",
                        DetailEn = "Legacy AMD GPU or driver (WDDM < 2.0). Upgrade to GCN / Polaris / Vega / AM5 or use Mini-DP."
                    });
                }
                else if (isOldBranch)
                {
                    add(new CheckItem
                    {
                        Category = "GPU2", Status = CheckStatus.Warn,
                        TitleRu = "Версия драйвера второй AMD", TitleEn = "Secondary AMD Driver Version",
                        CurrentRu = label + " | v" + g.DriverVer + " | WDDM " + g.WddmVer,
                        CurrentEn = label + " | v" + g.DriverVer + " | WDDM " + g.WddmVer,
                        DetailRu = "Устаревший драйвер на второй AMD (WDDM < 2.7). Поставьте свежую ветку через галку авто-установки 2-й AMD в установщике v4.0.",
                        DetailEn = "Outdated driver on secondary AMD GPU (WDDM < 2.7). Update via automatic 2nd AMD GPU option in v4.0 installer."
                    });
                }
                else
                {
                    string detRu = isNatAm5
                        ? "AM5 Ryzen 7000/9000 — нативная поддержка в WHQL 26.11.2! В BIOS: Above 4G=ON, CSM=OFF, ReBAR=OFF."
                        : (isKnownSide
                            ? "Поддерживается параллельно с BC-160 (авто-загрузка WHQL из Microsoft Update Catalog в установщике v4.0)."
                            : "Работает параллельно с изолированным сервисом 26.11.2 (при проблемах переустановите драйвер GPU2 из MS Catalog).");
                    string detEn = isNatAm5
                        ? "AM5 Ryzen 7000/9000 — natively supported in WHQL 26.11.2! BIOS: Above 4G=ON, CSM=OFF, ReBAR=OFF."
                        : (isKnownSide
                            ? "Supported side-by-side with BC-160 via automatic Microsoft Update Catalog WHQL download."
                            : "Supported side-by-side via isolated 26.11.2 service name.");
                    add(new CheckItem
                    {
                        Category = "GPU2", Status = CheckStatus.Ok,
                        TitleRu = "Совместимость второй AMD", TitleEn = "Secondary AMD GPU Compatibility",
                        CurrentRu = label + " | v" + g.DriverVer + " | WDDM " + g.WddmVer,
                        CurrentEn = label + " | v" + g.DriverVer + " | WDDM " + g.WddmVer,
                        DetailRu = detRu, DetailEn = detEn
                    });
                }
            }
            else if (g.VendorId == "1A03" || g.VendorId == "102B" || g.VendorId == "18CA" || (g.WddmNum > 0 && g.WddmNum < 2.0))
            {
                add(new CheckItem
                {
                    Category = "GPU2", Status = CheckStatus.Fail,
                    TitleRu = "Совместимость видеокарты вывода", TitleEn = "Display GPU Compatibility",
                    CurrentRu = label + " | v" + g.DriverVer + " | WDDM " + g.WddmVer,
                    CurrentEn = label + " | v" + g.DriverVer + " | WDDM " + g.WddmVer,
                    DetailRu = "Серверный 2D-чип (ASPEED / Matrox) или устаревший адаптер (WDDM < 2.0) без аппаратного DX12 cross-adapter вывода. Используйте Mini-DP на самой BC-160 или современную карту вывода.",
                    DetailEn = "Server 2D BMC chip (ASPEED / Matrox) or legacy WDDM < 2.0 adapter without DX12 offload. Use Mini-DP on BC-160 or a modern display GPU."
                });
            }

            // VRAM check on secondary display GPU
            if (g.VramMB > 0)
            {
                bool lowVram = g.VramMB < 600;
                add(new CheckItem
                {
                    Category = "GPU2", Status = lowVram ? CheckStatus.Warn : CheckStatus.Ok,
                    TitleRu = "Видеопамять второй карты (VRAM)", TitleEn = "Secondary GPU VRAM",
                    CurrentRu = g.VramMB + " МБ", CurrentEn = g.VramMB + " MB",
                    DetailRu = lowVram ? "Мало видеопамяти на карте вывода (< 512 МБ) — при 2K/4K, нескольких мониторах или оверлеях возможны фризы DWM."
                                       : "Достаточно для рабочего стола, нескольких мониторов и передачи кадров.",
                    DetailEn = lowVram ? "Low VRAM on display GPU (< 512 MB) — may cause DWM stalls at 1440p/4K or with overlays."
                                       : "Sufficient VRAM for desktop, multi-monitor, and frame presentation."
                });
            }
        }

        // =====================================================================
        // Helpers
        // =====================================================================
        public static int ParseNvidiaShortVer(string drvVer)
        {
            if (string.IsNullOrEmpty(drvVer)) return 0;
            string digits = drvVer.Replace(".", "");
            if (digits.Length < 5) return 0;
            int val;
            return int.TryParse(digits.Substring(digits.Length - 5, 5), out val) ? val : 0;
        }

        public static string GuessWddm(string drvVer, out double num)
        {
            num = 0.0;
            if (string.IsNullOrEmpty(drvVer)) return "?";
            var parts = drvVer.Split('.');
            int maj;
            if (!int.TryParse(parts[0], out maj)) return "?";
            if (maj >= 32) { num = 3.2; return "3.2"; }
            if (maj == 31) { num = 3.1; return "3.1"; }
            if (maj == 30) { num = 3.0; return "3.0"; }
            if (maj == 27) { num = 2.7; return "2.7"; }
            if (maj == 26) { num = 2.6; return "2.6"; }
            if (maj == 25) { num = 2.5; return "2.5"; }
            if (maj == 24) { num = 2.4; return "2.4"; }
            if (maj == 23) { num = 2.3; return "2.3"; }
            if (maj == 22) { num = 2.2; return "2.2"; }
            if (maj == 21) { num = 2.1; return "2.1"; }
            if (maj == 20) { num = 2.0; return "2.0"; }
            if (maj == 10) { num = 1.3; return "1.3"; }
            if (maj == 9)  { num = 1.2; return "1.2"; }
            if (maj == 8)  { num = 1.1; return "1.1"; }
            return "?";
        }

        private static long ReadVramMB(RegistryKey k)
        {
            try
            {
                object qw = k.GetValue("HardwareInformation.qwMemorySize");
                if (qw is long && (long)qw > 0) return (long)qw / (1024 * 1024);
                if (qw is byte[] && ((byte[])qw).Length >= 8)
                {
                    long v = BitConverter.ToInt64((byte[])qw, 0);
                    if (v > 0) return v / (1024 * 1024);
                }
                object m = k.GetValue("HardwareInformation.MemorySize");
                if (m is int && (int)m > 0) return (uint)(int)m / (1024 * 1024);
                if (m is byte[] && ((byte[])m).Length >= 4)
                {
                    uint v = BitConverter.ToUInt32((byte[])m, 0);
                    if (v > 0) return v / (1024 * 1024);
                }
            }
            catch { }
            return 0;
        }

        private static int ReadInt(RegistryKey k, string name)
        {
            try
            {
                object v = k.GetValue(name);
                if (v is int) return (int)v;
                if (v is string) { int r; if (int.TryParse((string)v, out r)) return r; }
            }
            catch { }
            return -1;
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

        private static string CheckAuthenticodeFast(string path, out bool isValid)
        {
            isValid = false;
            try
            {
                // Verify real cryptographic signature hash via WinVerifyTrust (catches patched/tampered sys files!)
                Guid action = new Guid("{00AAC56B-CD44-11d0-8CC2-00C04FC295EE}");
                var fileInfo = new WINTRUST_FILE_INFO
                {
                    cbStruct = (uint)Marshal.SizeOf(typeof(WINTRUST_FILE_INFO)),
                    pcwszFilePath = path
                };
                IntPtr pFile = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(WINTRUST_FILE_INFO)));
                try
                {
                    Marshal.StructureToPtr(fileInfo, pFile, false);
                    var data = new WINTRUST_DATA
                    {
                        cbStruct = (uint)Marshal.SizeOf(typeof(WINTRUST_DATA)),
                        dwUIChoice = 2,          // WTD_UI_NONE
                        fdwRevocationChecks = 0, // WTD_REVOKE_NONE (fast & works offline)
                        dwUnionChoice = 1,       // WTD_CHOICE_FILE
                        pFile = pFile,
                        dwStateAction = 0,
                        dwProvFlags = 0x10       // WTD_CACHE_ONLY_URL_RETRIEVAL
                    };
                    uint res = WinVerifyTrust(IntPtr.Zero, ref action, ref data);
                    if (res == 0)
                    {
                        isValid = true;
                        return "Valid (WHQL/AMD)";
                    }
                    // If tampered digest, always fail immediately
                    if (res == 0x80096010u || res == 0x800B0100u)
                    {
                        // Catalog-signed WHQL drivers return TRUST_E_NOSIGNATURE (0x800B0100) without embedded cert
                        if (res == 0x800B0100u)
                        {
                            using (var cert = X509Certificate.CreateFromSignedFile(path))
                            {
                                isValid = cert.Subject.IndexOf("Microsoft", StringComparison.OrdinalIgnoreCase) >= 0
                                       || cert.Subject.IndexOf("Advanced Micro Devices", StringComparison.OrdinalIgnoreCase) >= 0;
                                return isValid ? "Valid (Catalog/AMD)" : cert.Subject;
                            }
                        }
                        return "Tampered (0x" + res.ToString("X8") + ")";
                    }
                    return "Invalid (0x" + res.ToString("X8") + ")";
                }
                finally
                {
                    Marshal.FreeHGlobal(pFile);
                }
            }
            catch { return "Unsigned/Error"; }
        }
    }
}
