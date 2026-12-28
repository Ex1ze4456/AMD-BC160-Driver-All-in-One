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
using BC160I18n;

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
        public long   BcBar0MB;
        public bool   BcBar0Above4G;
        public int    BcMsiSupported  = -1;
        public int    BcShaderCache   = -1;
        public int    DisableOverlays = -1;
        public int    BcDisplayable   = -1;
        public int    BcMpoSupport    = -1;
        public int    BcFlipIndep     = -1;
        public int    BcHwFlipQueue   = -1;
        public int    SwapEffectUpg   = -1;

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

        public string Verdict()
        {
            if (FailCount > 0) return RLoc.F("r_verd_fail", FailCount, WarnCount);
            if (WarnCount > 0) return RLoc.F("r_verd_warn", WarnCount);
            return RLoc.T("r_verd_ok");
        }
        public string VerdictRu() { return Verdict(); }
        public string VerdictEn() { return Verdict(); }
        public string BuildTextReport(bool isRu)
        {
            var sb = new StringBuilder();
            sb.AppendLine("================================================================================");
            sb.AppendLine("  " + RLoc.T("r_hdr"));
            sb.AppendLine("  " + Verdict());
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

        private static readonly HashSet<string> Am5NativeIds = new HashSet<string>(new[] { "164E", "13C0", "1681", "1506" });
        private static readonly HashSet<string> Am5Rdna3Ids  = new HashSet<string>(new[] { "15BF", "15C8", "1900", "1901", "150E", "1114" });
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

        // Native cfgmgr32.dll API — reads BOTH ResType_Mem (1) AND ResType_MemLarge (7, >= 4 GB ReBAR BAR0).
        // Unlike pnputil /resources (which omits CmResourceTypeMemoryLarge on Windows), this matches Device Manager 1:1.
        private const uint CR_SUCCESS       = 0x00000000u;
        private const uint ALLOC_LOG_CONF   = 0x00000002u;
        private const uint BOOT_LOG_CONF    = 0x00000003u;
        private const uint ResType_Mem      = 0x00000001u;
        private const uint ResType_MemLarge = 0x00000007u;

        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
        private static extern uint CM_Locate_DevNodeW(out uint pdnDevInst, string pDeviceID, uint ulFlags);

        [DllImport("cfgmgr32.dll")]
        private static extern uint CM_Get_First_Log_Conf(out IntPtr plcLogConf, uint dnDevInst, uint ulFlags);

        [DllImport("cfgmgr32.dll")]
        private static extern uint CM_Get_Next_Res_Des(out IntPtr prdResDes, IntPtr rdResDes, uint ForResource, out uint pResourceID, uint ulFlags);

        [DllImport("cfgmgr32.dll")]
        private static extern uint CM_Get_Res_Des_Data_Size(out uint pulSize, IntPtr rdResDes, uint ulFlags);

        [DllImport("cfgmgr32.dll")]
        private static extern uint CM_Get_Res_Des_Data(IntPtr rdResDes, byte[] Buffer, uint BufferLen, uint ulFlags);

        [DllImport("cfgmgr32.dll")]
        private static extern uint CM_Free_Res_Des_Handle(IntPtr rdResDes);

        [DllImport("cfgmgr32.dll")]
        private static extern uint CM_Free_Log_Conf_Handle(IntPtr lcLogConf);

        private static long QueryMaxBar0MB(string instanceId, out bool above4G)
        {
            above4G = false;
            long maxMb = 0;
            if (string.IsNullOrEmpty(instanceId)) return 0;
            try
            {
                uint devInst;
                if (CM_Locate_DevNodeW(out devInst, instanceId, 0) != CR_SUCCESS)
                    return 0;

                IntPtr logConf;
                if (CM_Get_First_Log_Conf(out logConf, devInst, ALLOC_LOG_CONF) != CR_SUCCESS)
                {
                    if (CM_Get_First_Log_Conf(out logConf, devInst, BOOT_LOG_CONF) != CR_SUCCESS)
                        return 0;
                }

                try
                {
                    uint[] resTypes = new uint[] { ResType_Mem, ResType_MemLarge };
                    for (int t = 0; t < resTypes.Length; t++)
                    {
                        uint targetType = resTypes[t];
                        IntPtr cur = logConf;
                        bool isFirst = true;
                        while (true)
                        {
                            IntPtr nextRd;
                            uint resId;
                            uint cr = CM_Get_Next_Res_Des(out nextRd, cur, targetType, out resId, 0);
                            if (!isFirst && cur != IntPtr.Zero) CM_Free_Res_Des_Handle(cur);
                            if (cr != CR_SUCCESS) break;
                            cur = nextRd;
                            isFirst = false;

                            uint sz;
                            if (CM_Get_Res_Des_Data_Size(out sz, cur, 0) == CR_SUCCESS && sz >= 24)
                            {
                                byte[] buf = new byte[sz];
                                if (CM_Get_Res_Des_Data(cur, buf, sz, 0) == CR_SUCCESS)
                                {
                                    // MEM_DES & MEM_LARGE_DES share identical header layout (1-byte packed):
                                    // [0..3]=Count, [4..7]=Type, [8..15]=Alloc_Base, [16..23]=Alloc_End
                                    ulong start = BitConverter.ToUInt64(buf, 8);
                                    ulong end   = BitConverter.ToUInt64(buf, 16);
                                    if (end >= start)
                                    {
                                        ulong span = end - start;
                                        long mb = (span == ulong.MaxValue) ? 0L : (long)((span + 1UL) / 1048576UL);
                                        if (mb > maxMb)
                                        {
                                            maxMb = mb;
                                            above4G = (start > 0xFFFFFFFFUL);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                finally
                {
                    if (logConf != IntPtr.Zero) CM_Free_Log_Conf_Handle(logConf);
                }
            }
            catch { }
            return maxMb;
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
                    "$bcd=bcdedit.exe /enum '{current}' 2>$null; if($bcd -match 'testsigning\\s+Yes'){ Write-Output 'TESTSIGN|1' }; " +
                    "$pnp=if(Test-Path ($env:SystemRoot+'\\Sysnative\\pnputil.exe')){$env:SystemRoot+'\\Sysnative\\pnputil.exe'}else{$env:SystemRoot+'\\System32\\pnputil.exe'}; " +
                    "$pr=(& $pnp /enum-devices /class Display /resources 2>$null) -join [Environment]::NewLine; " +
                    "foreach($blk in ($pr -split '(\\r?\\n){2,}')){ if($blk -match 'DEV_7360'){ $mx=[int64]0; $a4=0; " +
                    "foreach($mm in [regex]::Matches($blk,'0x([0-9A-Fa-f]+)\\s*-\\s*0x([0-9A-Fa-f]+)')){ " +
                    "$sa=[uint64]::Parse($mm.Groups[1].Value,[System.Globalization.NumberStyles]::HexNumber); " +
                    "$ea=[uint64]::Parse($mm.Groups[2].Value,[System.Globalization.NumberStyles]::HexNumber); " +
                    "if($ea -ge $sa){ $mb=[int64](($ea - $sa + [uint64]1) / [uint64]1048576); " +
                    "if($mb -gt $mx){ $mx=$mb; $a4=if($sa -gt [uint64]4294967295){1}else{0} } } }; " +
                    "if($mx -gt 0){ Write-Output ('BAR0|' + $mx + '|' + $a4) } } }";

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
                        else if (parts[0] == "BAR0" && parts.Length >= 3)
                        {
                            long bmb;
                            if (long.TryParse(parts[1].Trim(), out bmb) && bmb > s.BcBar0MB)
                            {
                                s.BcBar0MB = bmb;
                                s.BcBar0Above4G = (parts[2].Trim() == "1");
                            }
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

                            bool cfgAbove4G;
                            long cfgBarMb = QueryMaxBar0MB(g.InstanceId, out cfgAbove4G);
                            if (cfgBarMb > s.BcBar0MB)
                            {
                                s.BcBar0MB = cfgBarMb;
                                s.BcBar0Above4G = cfgAbove4G;
                            }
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
                            s.HybridMode    = ReadInt(k, "KMD_HybridGraphicsSupport");
                            s.MultiAdapter  = ReadInt(k, "KMD_EnableMultiadapter");
                            s.BcDisplayable = ReadInt(k, "KMD_EnableDisplayableSupport");
                            s.BcMpoSupport  = ReadInt(k, "KMD_MPOSupport");
                            s.BcFlipIndep   = ReadInt(k, "KMD_FlipIndependent");
                            s.BcHwFlipQueue = ReadInt(k, "KmdEnableHwFlipQueue");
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
                            using (var umd = k.OpenSubKey("UMD", false))
                            {
                                if (umd != null)
                                {
                                    object scObj = umd.GetValue("ShaderCache");
                                    if (scObj is byte[] && ((byte[])scObj).Length >= 1)
                                    {
                                        byte b0 = ((byte[])scObj)[0];
                                        s.BcShaderCache = (b0 == 0x32) ? 2 : ((b0 == 0x31) ? 1 : ((b0 == 0x30) ? 0 : -1));
                                    }
                                    else if (scObj is string)
                                    {
                                        string sv = ((string)scObj).Trim();
                                        if (sv == "2") s.BcShaderCache = 2;
                                        else if (sv == "1") s.BcShaderCache = 1;
                                        else if (sv == "0") s.BcShaderCache = 0;
                                    }
                                }
                            }
                        }
                    }
                    if (!string.IsNullOrEmpty(bc.InstanceId))
                    {
                        using (var msi = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\" + bc.InstanceId + @"\Device Parameters\Interrupt Management\MessageSignaledInterruptProperties", false))
                            if (msi != null) s.BcMsiSupported = ReadInt(msi, "MSISupported");
                    }
                }
                catch { }
            }

            // Fallback service-level knobs
            string[] svcCands = s.BcDriverVer.Equals("32.0.21045.29003", StringComparison.OrdinalIgnoreCase)
                ? new[] { "amduw23g-206089-9b4af6e9", "amduw23g-206915-0f6fb46c" }
                : (s.BcDriverVer.StartsWith("32.0.21045.")
                    ? new[] { "amduw23g-206915-0f6fb46c", "amduw23g-206089-9b4af6e9" }
                    : (s.BcDriverVer.StartsWith("31.0.24033.") ? new[] { "amduw23g" } : new[] { "amdwddmg" }));
            string dsDir = "";
            foreach (var svcName in svcCands)
            {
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
                                string candDir = Path.GetDirectoryName(img) ?? "";
                                if (Directory.Exists(candDir))
                                {
                                    dsDir = candDir;
                                    if (File.Exists(img))
                                    {
                                        s.KmdSigStatus = CheckAuthenticodeFast(img, out s.KmdSignedValid);
                                    }
                                    break;
                                }
                            }
                        }
                    }
                }
                catch { }
            }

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
                    : @"C:\AMD_UMD_Custom\26.12.1\amdxc64.dll";
                if (File.Exists(xcPath))
                {
                    byte[] xcPat = new byte[] { 0x8D, 0x41, 0xDC, 0x83, 0xF8, 0x03, 0xEB, 0x0F };
                    bool patched = CheckBytesAt(xcPath, 0x26B9E2, xcPat) || CheckBytesAt(xcPath, 0x26B7E2, xcPat);
                    s.XcSignedValid = !patched;
                    s.XcSigStatus   = patched ? "Patched (FSR 4)" : "Valid (Stock AMD)";
                    if (!patched && File.Exists(@"C:\AMD_UMD_Custom\BC160_FSR4_Auto.exe"))
                    {
                        int fm = -1;
                        try { using (var fk = Registry.CurrentUser.OpenSubKey(@"Software\BC160_FSR4", false)) if (fk != null && fk.GetValue("Mode") is int) fm = (int)fk.GetValue("Mode"); } catch { }
                        if (fm < 0) try { using (var fk = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\BC160_FSR4", false)) if (fk != null && fk.GetValue("Mode") is int) fm = (int)fk.GetValue("Mode"); } catch { }
                        s.Fsr4Mode = fm == 3 ? "auto_navi12" : (fm == 2 ? "auto_full" : (fm == 1 ? "auto_lite" : "stock"));
                    }
                    else if (patched)
                    {
                        string ffxPath = s.BcDriverVer.StartsWith("32.0.21045.")
                            ? Path.Combine(dsDir, "amdxcffx64.dll")
                            : @"C:\AMD_UMD_Custom\26.12.1\amdxcffx64.dll";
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

            // Windows TDR, HAGS, MPO & Win11 SwapEffectUpgrade
            try
            {
                using (var gd = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", false))
                {
                    if (gd != null)
                    {
                        s.TdrDelay = ReadInt(gd, "TdrDelay");
                        s.HwSchMode = ReadInt(gd, "HwSchMode");
                        s.DisableOverlays = ReadInt(gd, "DisableOverlays");
                    }
                }
                using (var dwm = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\Dwm", false))
                    if (dwm != null) s.MpoOverlay = ReadInt(dwm, "OverlayTestMode");
                using (var dx = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences", false))
                {
                    if (dx != null)
                    {
                        string gs = (dx.GetValue("DirectXUserGlobalSettings") as string) ?? "";
                        if (gs.IndexOf("SwapEffectUpgradeEnable=0", StringComparison.OrdinalIgnoreCase) >= 0) s.SwapEffectUpg = 0;
                        else if (gs.IndexOf("SwapEffectUpgradeEnable=1", StringComparison.OrdinalIgnoreCase) >= 0) s.SwapEffectUpg = 1;
                    }
                }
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

            Action<string, CheckStatus, string, string, string, bool> addLoc = (cat, st, t, cur, det, fix) =>
            {
                add(new CheckItem { Category = cat, Status = st, TitleRu = t, TitleEn = t, CurrentRu = cur, CurrentEn = cur, DetailRu = det, DetailEn = det, CanAutoFix = fix });
            };

            // 1. Display topology
            if (s.DirectMiniDp)
                addLoc("GPU2", CheckStatus.Ok, RLoc.T("rt_topo"), RLoc.T("rc_direct_dp"), RLoc.T("rd_direct_dp"), false);
            else if (outGpu != null)
                addLoc("GPU2", CheckStatus.Info, RLoc.T("rt_topo"), RLoc.F("rc_headless", string.IsNullOrEmpty(outGpu.Name) ? outGpu.VendorId + ":" + outGpu.DeviceId : outGpu.Name), RLoc.T("rd_headless"), false);
            else
                addLoc("GPU2", CheckStatus.Warn, RLoc.T("rt_topo"), RLoc.T("rc_no_mon"), RLoc.T("rd_no_mon"), false);

            // 2. Secondary GPU architecture, driver version, WDDM, VRAM & ProblemCode
            if (outGpu != null) EvaluateSecondaryGpu(outGpu, add);

            // 3. BC-160 presence & status
            if (bc == null)
            {
                addLoc("BC160", CheckStatus.Fail, RLoc.T("rt_bc_pres"), RLoc.T("rc_no_pcie"), RLoc.T("rd_no_bc"), false);
            }
            else
            {
                CheckStatus bcSt = bc.ProblemCode == 0 ? CheckStatus.Ok : CheckStatus.Fail;
                string pTxt = bc.ProblemCode == 0 ? "OK" : RLoc.F("rc_err_code", bc.ProblemCode);
                string pDet = bc.ProblemCode == 0 ? RLoc.T("rd_bc_ok")
                    : (bc.ProblemCode == 43 ? RLoc.T("rd_bc_43")
                    : (bc.ProblemCode == 12 ? RLoc.T("rd_bc_12")
                    : (bc.ProblemCode == 22 ? RLoc.T("rd_bc_22")
                    : (bc.ProblemCode == 31 ? RLoc.T("rd_bc_31") : RLoc.T("rd_bc_other")))));
                addLoc("BC160", bcSt, RLoc.T("rt_bc_stat"), pTxt, pDet, false);

                if (bc.PcieWidth > 0)
                {
                    string lkCur = bc.PcieMaxWidth > 0
                        ? RLoc.F("rc_pcie_max", bc.PcieGen, bc.PcieWidth, bc.PcieMaxGen, bc.PcieMaxWidth)
                        : ("PCIe " + bc.PcieGen + ".0 x" + bc.PcieWidth);
                    CheckStatus lkSt = CheckStatus.Ok;
                    string lkDet = RLoc.T("rd_pcie_ok");
                    if (bc.PcieWidth <= 4 || bc.PcieGen <= 1) { lkSt = CheckStatus.Fail; lkDet = RLoc.T("rd_pcie_fail"); }
                    else if (bc.PcieWidth < 16 || bc.PcieGen <= 2) { lkSt = CheckStatus.Warn; lkDet = RLoc.T("rd_pcie_warn"); }
                    addLoc("BC160", lkSt, RLoc.T("rt_pcie"), lkCur, lkDet, false);
                }
            }

            // 4. BC-160 driver version & amdgcf.dat
            if (!string.IsNullOrEmpty(s.BcDriverVer))
            {
                bool isNat26121 = s.BcDriverVer.Equals("32.0.21045.35002", StringComparison.OrdinalIgnoreCase);
                bool isNat26    = s.BcDriverVer.StartsWith("32.0.21045.");
                bool isLeg      = s.BcDriverVer.StartsWith("31.0.24033.") || s.BcDriverVer.StartsWith("31.0.12029.") || (isNat26 && !isNat26121);
                string verLabel = isNat26121
                    ? ("Native WHQL 26.12.1 (" + s.BcDriverVer + ")")
                    : (isNat26 ? ("Native WHQL 26.11.2 (" + s.BcDriverVer + ")") : s.BcDriverVer);
                addLoc("DRIVER", isNat26121 ? CheckStatus.Ok : (isLeg ? CheckStatus.Warn : CheckStatus.Fail),
                    RLoc.T("rt_drv_ver"),
                    verLabel,
                    isNat26121 ? RLoc.T("rd_drv_ok") : (isLeg ? RLoc.T("rd_drv_leg") : RLoc.T("rd_drv_bad")), false);

                if (isNat26)
                {
                    string revTag = string.IsNullOrEmpty(s.BcRevId) ? "7360" : ("7360:" + s.BcRevId);
                    bool gcfOk = s.HasGcfDat && s.GcfHas7360;
                    addLoc("DRIVER", gcfOk ? CheckStatus.Ok : CheckStatus.Fail,
                        RLoc.T("rt_gcf"),
                        gcfOk ? RLoc.F("rc_gcf_ok", revTag) : RLoc.F("rc_gcf_miss", revTag),
                        gcfOk ? RLoc.T("rd_gcf_ok") : RLoc.T("rd_gcf_miss"), !gcfOk);
                }
            }

            // 5. Mini-DP Audio
            if (s.DirectMiniDp)
            {
                addLoc("BC160", s.HasAudioAB38 ? CheckStatus.Ok : CheckStatus.Warn,
                    RLoc.T("rt_audio"),
                    s.HasAudioAB38 ? RLoc.T("rc_unlocked") : RLoc.T("rc_hidden"),
                    s.HasAudioAB38 ? RLoc.T("rd_aud_ok") : RLoc.T("rd_aud_off"), false);
            }

            // 6. OS Build
            if (s.OsBuild > 0)
            {
                CheckStatus osSt = s.OsBuild >= 19041 ? CheckStatus.Ok : (s.OsBuild >= 17134 ? CheckStatus.Warn : CheckStatus.Fail);
                addLoc("SYSTEM", osSt, RLoc.T("rt_os"),
                    s.OsCaption + " (Build " + s.OsBuild + "." + s.OsUbr + ")",
                    osSt == CheckStatus.Ok ? RLoc.T("rd_os_ok") : (osSt == CheckStatus.Warn ? RLoc.T("rd_os_warn") : RLoc.T("rd_os_fail")), false);
            }

            // 7. RAM
            if (s.RamGB > 0)
            {
                CheckStatus ramSt = s.RamGB >= 11.5 ? CheckStatus.Ok : (s.RamGB >= 7.5 ? CheckStatus.Warn : CheckStatus.Fail);
                addLoc("SYSTEM", ramSt, RLoc.T("rt_ram"), RLoc.F("rc_gb", s.RamGB),
                    ramSt == CheckStatus.Ok ? RLoc.T("rd_ram_ok") : (ramSt == CheckStatus.Warn ? RLoc.T("rd_ram_warn") : RLoc.T("rd_ram_fail")), false);
            }

            // 8. Pagefile
            {
                CheckStatus pfSt = s.PagefileMB >= 8192 ? CheckStatus.Ok : (s.PagefileMB >= 1024 ? CheckStatus.Warn : CheckStatus.Fail);
                string pfCur = s.PagefileMB <= 0 ? RLoc.T("rc_pf_off") : (s.PagefileAuto ? RLoc.F("rc_pf_auto", s.PagefileMB) : RLoc.F("rc_mb", s.PagefileMB));
                addLoc("SYSTEM", pfSt, RLoc.T("rt_pf"), pfCur,
                    pfSt == CheckStatus.Ok ? RLoc.T("rd_pf_ok") : (pfSt == CheckStatus.Warn ? RLoc.T("rd_pf_warn") : RLoc.T("rd_pf_fail")), false);
            }

            // 8b. Free disk space on C:
            if (s.FreeDiskCGB > 0)
            {
                CheckStatus dkSt = s.FreeDiskCGB >= 15.0 ? CheckStatus.Ok : (s.FreeDiskCGB >= 5.0 ? CheckStatus.Warn : CheckStatus.Fail);
                addLoc("SYSTEM", dkSt, RLoc.T("rt_disk"), RLoc.F("rc_free_gb", s.FreeDiskCGB),
                    dkSt == CheckStatus.Ok ? RLoc.T("rd_disk_ok") : (dkSt == CheckStatus.Warn ? RLoc.T("rd_disk_warn") : RLoc.T("rd_disk_fail")), false);
            }

            // 9. UEFI vs Legacy BIOS
            if (s.FirmwareType > 0)
            {
                bool isUefi = s.FirmwareType == 2;
                addLoc("SYSTEM", isUefi ? CheckStatus.Ok : CheckStatus.Warn, RLoc.T("rt_bios"),
                    isUefi ? "UEFI" : "Legacy BIOS (CSM)",
                    isUefi ? RLoc.T("rd_uefi_ok") : RLoc.T("rd_uefi_warn"), false);
            }

            // 10. Windows Fast Startup
            if (s.Hiberboot >= 0)
            {
                addLoc("SYSTEM", s.Hiberboot == 0 ? CheckStatus.Ok : CheckStatus.Warn, RLoc.T("rt_fast"),
                    s.Hiberboot == 0 ? RLoc.T("rc_off_rec") : (RLoc.T("rc_on") + " (1)"),
                    s.Hiberboot == 0 ? RLoc.T("rd_fast_ok") : RLoc.T("rd_fast_warn"), s.Hiberboot != 0);
            }

            // 11. PCIe ASPM
            if (s.AspmAc >= 0)
            {
                addLoc("SYSTEM", s.AspmAc == 0 ? CheckStatus.Ok : CheckStatus.Warn, RLoc.T("rt_aspm"),
                    s.AspmAc == 0 ? (RLoc.T("rc_off_rec") + " (0)") : (RLoc.T("rc_on") + " (" + s.AspmAc + ")"),
                    s.AspmAc == 0 ? RLoc.T("rd_aspm_ok") : RLoc.T("rd_aspm_warn"), s.AspmAc != 0);
            }

            // 12. Stability / SMC / Headless flags
            if (bc != null)
            {
                var missing = new List<string>();
                if (s.TdrDelay < 10) missing.Add("TdrDelay<10");
                if (s.KmdTdr < 10) missing.Add("KmdTdr<10");
                if (s.Ulps != 0) missing.Add("ULPS!=0");
                if (s.BacoSupport != 0 || s.BacoUser != 0) missing.Add("BACO!=0");
                if (s.DirectMiniDp && s.BackingStore != 0 && s.BcDriverVer.StartsWith("32.0.21045.")) missing.Add("BackingStore!=0");
                if (s.DirectMiniDp && s.DceVm != 1) missing.Add("DceVm!=1");
                if (isHeadless && isAm5Native && s.MultiAdapter != 1) missing.Add("Multiadapter!=1");
                if (isHeadless && !isAm5Native && s.HybridMode != 1) missing.Add("Hybrid!=1");
                if (isHeadless && s.GfxOff != 0) missing.Add("GfxOff!=0");
                if (isHeadless && s.GfxCgPg != 1) missing.Add("GfxCG!=1");
                if (isHeadless && s.OsBuild >= 22000)
                {
                    if (s.BcDisplayable != 0) missing.Add("CASO/Displayable!=0");
                    if (s.BcMpoSupport != 0) missing.Add("KMD_MPO!=0");
                    if (s.BcFlipIndep != 0) missing.Add("IFlip!=0");
                    if (s.BcHwFlipQueue != 0) missing.Add("HwFlipQ!=0");
                    if (s.HwSchMode == 2) missing.Add("HAGS=ON");
                    if (s.SwapEffectUpg != 0) missing.Add("Win11SwapUpg!=0");
                }

                addLoc("DRIVER", missing.Count == 0 ? CheckStatus.Ok : (missing.Contains("DceVm!=1") ? CheckStatus.Fail : CheckStatus.Warn),
                    RLoc.T("rt_tweaks"),
                    missing.Count == 0 ? RLoc.T("rc_all_ok") : RLoc.F("rc_missing", missing.Count),
                    missing.Count == 0 ? RLoc.T("rd_tw_ok") : RLoc.F("rd_tw_miss", string.Join(", ", missing.ToArray())), missing.Count > 0);

                // 13. SPPT
                if (s.SpptBytes >= 1000)
                {
                    string spptInfo = s.SpptLimitW > 0
                        ? RLoc.F("rc_sppt_set", s.SpptLimitW, s.SpptMaxMv, s.SpptFanAcRpm, s.SpptTargetC)
                        : (s.SpptBytes + " B");
                    addLoc("BC160", CheckStatus.Ok, RLoc.T("rt_sppt"), spptInfo, RLoc.T("rd_sppt_ok"), false);
                }
                else
                {
                    addLoc("BC160", CheckStatus.Warn, RLoc.T("rt_sppt"), RLoc.T("rc_sppt_none"), RLoc.T("rd_sppt_warn"), false);
                }

                // 13b. Resizable BAR / SAM (actual hardware BAR0 aperture)
                if (s.BcBar0MB > 0)
                {
                    bool rebarOn = s.BcBar0MB >= 1024;
                    string barStr = rebarOn
                        ? string.Format(CultureInfo.InvariantCulture, "{0:0.#} GB", s.BcBar0MB / 1024.0)
                        : (s.BcBar0MB + " MB");
                    addLoc("BC160", rebarOn ? CheckStatus.Ok : CheckStatus.Info, RLoc.T("rt_rebar"),
                        rebarOn ? RLoc.F("rc_rebar_on", barStr) : RLoc.F("rc_rebar_off", barStr),
                        rebarOn ? RLoc.T("rd_rebar_ok") : RLoc.T("rd_rebar_info"), false);
                }

                // 13c. MSI-Mode & AMD Shader Cache
                bool msiOk = (s.BcMsiSupported == 1);
                bool scOk  = (s.BcShaderCache == 2);
                string perfCur = string.Format("MSI-Mode: {0} | ShaderCache: {1}",
                    msiOk ? "ON" : (s.BcMsiSupported == 0 ? "OFF (IRQ)" : "Default"),
                    scOk ? "Always On" : (s.BcShaderCache == 0 ? "OFF" : "AMD Opt"));
                addLoc("DRIVER", (msiOk && scOk) ? CheckStatus.Ok : CheckStatus.Warn, RLoc.T("rt_perf"),
                    perfCur,
                    (msiOk && scOk) ? RLoc.T("rd_perf_ok") : RLoc.T("rd_perf_warn"),
                    !(msiOk && scOk));
            }

            // 14. Windows MPO & HAGS
            if (isHeadless)
            {
                bool mpoOff = (s.MpoOverlay == 5 || s.DisableOverlays == 1);
                addLoc("DRIVER", mpoOff ? CheckStatus.Ok : CheckStatus.Info, RLoc.T("rt_mpo"),
                    mpoOff ? RLoc.T("rc_mpo_off") : RLoc.T("rc_mpo_on"),
                    mpoOff ? RLoc.T("rd_mpo_off") : RLoc.T("rd_mpo_on"), false);
                if (s.HwSchMode == 2)
                    addLoc("SYSTEM", s.OsBuild >= 22000 ? CheckStatus.Warn : CheckStatus.Info, RLoc.T("rt_hags"), RLoc.T("rc_on") + " (HwSchMode=2)", RLoc.T("rd_hags_info"), s.OsBuild >= 22000);
            }

            // 15. Driver hygiene
            if (s.HasRadeonIdLeftovers)
                addLoc("DRIVER", CheckStatus.Warn, RLoc.T("rt_rid"), RLoc.T("rc_rid_found"), RLoc.T("rd_rid_warn"), false);

            // 16. Virtual display adapters
            if (s.VirtualAdapters.Count > 0)
                addLoc("SYSTEM", CheckStatus.Info, RLoc.T("rt_virt"), string.Join(", ", s.VirtualAdapters.ToArray()), RLoc.T("rd_virt_info"), false);

            // 17. Anti-cheat & driver signatures
            if (s.TestSigningOn)
                addLoc("SECURITY", CheckStatus.Warn, RLoc.T("rt_tsign"), RLoc.T("rc_tsign_on"), RLoc.T("rd_tsign_warn"), false);

            if (!string.IsNullOrEmpty(s.BcDriverVer))
            {
                bool autoFsr = (s.Fsr4Mode == "auto_navi12" || s.Fsr4Mode == "auto_lite" || s.Fsr4Mode == "auto_full");
                string modeLbl = s.Fsr4Mode == "auto_navi12" ? "NAVI 12"
                    : (s.Fsr4Mode == "auto_full" ? "FULL"
                    : (s.Fsr4Mode == "auto_lite" ? "LITE" : s.Fsr4Mode.ToUpperInvariant()));
                bool legPatched = (s.Fsr4Mode == "lite" || s.Fsr4Mode == "full");
                addLoc("SECURITY", !s.KmdSignedValid ? CheckStatus.Fail : (legPatched ? CheckStatus.Info : CheckStatus.Ok),
                    RLoc.T("rt_sig"),
                    !s.KmdSignedValid ? ("KMD: " + s.KmdSigStatus) : (autoFsr ? RLoc.F("rc_sig_ok", modeLbl) : RLoc.T("rc_sig_stock")),
                    !s.KmdSignedValid ? RLoc.T("rd_sig_fail") : (autoFsr ? RLoc.T("rd_sig_auto") : RLoc.T("rd_sig_ok")), false);
            }

            return r;
        }

        private static void EvaluateSecondaryGpu(GpuRecord g, Action<CheckItem> add)
        {
            Action<CheckStatus, string, string, string> addG2 = (st, t, cur, det) =>
            {
                add(new CheckItem { Category = "GPU2", Status = st, TitleRu = t, TitleEn = t, CurrentRu = cur, CurrentEn = cur, DetailRu = det, DetailEn = det });
            };
            string label = string.IsNullOrEmpty(g.Name) ? (g.VendorId + ":" + g.DeviceId) : g.Name;

            if (g.IsBasicDisp)
            {
                addG2(CheckStatus.Fail, RLoc.T("rt_g2_drv"), RLoc.F("rc_no_drv", label), RLoc.T("rd_g2_basic"));
                return;
            }
            if (g.ProblemCode != 0)
            {
                addG2(CheckStatus.Fail, RLoc.T("rt_g2_stat"), label + " (" + RLoc.F("rc_err_code", g.ProblemCode) + ")", RLoc.T("rd_g2_err"));
            }

            if (g.VendorId == "10DE")
            {
                int nvVer = ParseNvidiaShortVer(g.DriverVer);
                string nvStr = nvVer > 0 ? (nvVer / 100.0).ToString("0.00", CultureInfo.InvariantCulture) : g.DriverVer;
                string curStr = label + " | v" + nvStr + " | WDDM " + g.WddmVer;
                bool devIsTesla = Regex.IsMatch(g.DeviceId, "^(0A6|0A2|0A3|0CA|0CB|05E|05F|060|061|062|063|064|065|06E|04|01|02|03)", RegexOptions.IgnoreCase);
                bool devIsFermi = !devIsTesla && Regex.IsMatch(g.DeviceId, "^(0DC|0DD|0DE|0DF|0E2|0E3|0F0|06C|06D|104|105|107|108|109|114|121|124)", RegexOptions.IgnoreCase);
                bool devIsKnownModern = !devIsTesla && !devIsFermi && Regex.IsMatch(g.DeviceId, "^(0FC|0FE|0FF|118|119|11A|11C|11E|128|13|14|15|16|17|1B|1C|1D|1E|1F|21|22|24|25|26|27|28|2B|2C|2D)", RegexOptions.IgnoreCase);

                if (devIsTesla || (g.WddmNum > 0 && g.WddmNum < 2.0 && !devIsKnownModern))
                    addG2(CheckStatus.Fail, RLoc.T("rt_g2_nv"), curStr, RLoc.T("rd_g2_nv_tesla"));
                else if (devIsFermi)
                    addG2(CheckStatus.Fail, RLoc.T("rt_g2_nv"), curStr, RLoc.T("rd_g2_nv_fermi"));
                else if ((g.WddmNum > 0 && g.WddmNum < 2.0) || (nvVer > 0 && nvVer < 41000))
                    addG2(CheckStatus.Fail, RLoc.T("rt_g2_nv_old"), curStr, RLoc.T("rd_g2_nv_v_old"));
                else if (nvVer > 0 && nvVer < 47000)
                    addG2(CheckStatus.Warn, RLoc.T("rt_g2_nv_old"), curStr, RLoc.T("rd_g2_nv_old"));
                else
                    addG2(CheckStatus.Ok, RLoc.T("rt_g2_nv"), curStr, RLoc.T("rd_g2_nv_ok"));
            }
            else if (g.VendorId == "8086")
            {
                bool isVeryOldIntel = (g.WddmNum > 0 && g.WddmNum < 2.0) || Regex.IsMatch(g.DeviceId, "^(004|010|011|012|015|016|2E|2A)", RegexOptions.IgnoreCase);
                string curStr = label + " | v" + g.DriverVer + " | WDDM " + g.WddmVer + (string.IsNullOrEmpty(g.DriverDate) ? "" : (" (" + g.DriverDate + ")"));
                if (isVeryOldIntel)
                    addG2(CheckStatus.Fail, RLoc.T("rt_g2_intel"), curStr, RLoc.T("rd_g2_int_fail"));
                else
                {
                    bool oldIntelDrv = g.DriverAgeDays > 1825 && g.WddmNum < 2.7;
                    addG2(oldIntelDrv ? CheckStatus.Warn : CheckStatus.Ok, RLoc.T("rt_g2_intel"), curStr, oldIntelDrv ? RLoc.T("rd_g2_int_old") : RLoc.T("rd_g2_int_ok"));
                }
            }
            else if (g.VendorId == "1002")
            {
                bool isNatAm5 = Am5NativeIds.Contains(g.DeviceId);
                bool isLegacyTerascale = g.WddmNum > 0 && g.WddmNum < 2.0;
                bool isKnownSide = Am5Rdna3Ids.Contains(g.DeviceId) || Am4VegaIds.Contains(g.DeviceId) || RxVegaIds.Contains(g.DeviceId) || PolarisIds.Contains(g.DeviceId);
                bool isOldBranch = !isLegacyTerascale && isKnownSide && g.WddmNum > 0 && g.WddmNum < 2.7;
                string curStr = label + " | v" + g.DriverVer + " | WDDM " + g.WddmVer;
                if (isLegacyTerascale)
                    addG2(CheckStatus.Fail, RLoc.T("rt_g2_amd"), curStr, RLoc.T("rd_g2_amd_fail"));
                else if (isOldBranch)
                    addG2(CheckStatus.Warn, RLoc.T("rt_g2_amd_old"), curStr, RLoc.T("rd_g2_amd_old"));
                else
                    addG2(CheckStatus.Ok, RLoc.T("rt_g2_amd"), curStr, isNatAm5 ? RLoc.T("rd_g2_amd_am5") : RLoc.T("rd_g2_amd_side"));
            }
            else if (g.VendorId == "1A03" || g.VendorId == "102B" || g.VendorId == "18CA" || (g.WddmNum > 0 && g.WddmNum < 2.0))
            {
                addG2(CheckStatus.Fail, RLoc.T("rt_g2_disp"), label + " | v" + g.DriverVer + " | WDDM " + g.WddmVer, RLoc.T("rd_g2_srv"));
            }

            if (g.VramMB > 0)
            {
                bool lowVram = g.VramMB < 600;
                addG2(lowVram ? CheckStatus.Warn : CheckStatus.Ok, RLoc.T("rt_g2_vram"), RLoc.F("rc_mb", g.VramMB), lowVram ? RLoc.T("rd_g2_vram_low") : RLoc.T("rd_g2_vram_ok"));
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
