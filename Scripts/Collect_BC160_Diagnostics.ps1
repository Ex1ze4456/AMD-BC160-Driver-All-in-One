param(
  [ValidateSet('ru', 'en')]
  [string]$Lang = 'ru',
  [string]$OutPath = '',
  [switch]$Silent
)

$ErrorActionPreference = 'Continue'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
[Console]::InputEncoding  = [System.Text.Encoding]::UTF8

$DataDir      = $PSScriptRoot
$PackRoot     = Split-Path $DataDir -Parent
$CustomRoot   = 'C:\AMD_UMD_Custom'
$TargetUmdDir = Join-Path $CustomRoot '26.12.1'
$ClassReg     = 'HKLM:\SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}'
$UserMask     = [Environment]::UserName

function Sanitize-Text([string]$s) {
  if ([string]::IsNullOrEmpty($s)) { return $s }
  if (-not [string]::IsNullOrWhiteSpace($UserMask)) {
    $esc = [regex]::Escape($UserMask)
    $s = $s -replace "(?i)(C:\\Users\\)$esc", '${1}<USER>'
  }
  return $s
}

$Msg = @{
  ru = @{
    Banner     = '  Сбор полной диагностики системы AMD BC-160 (для нейросети и поддержки)'
    Collecting = '  Собираю данные системы...'
    StepSys    = '  [1/6] Проверка ОС, BIOS, Secure Boot, Test Signing и железа...'
    StepGpu    = '  [2/6] Проверка видеокарт, PCIe линков, BAR памяти и мониторов...'
    StepReg    = '  [3/6] Проверка реестра дисплея, Hybrid/ReLive, UMD DLL и электропитания...'
    StepBin    = '  [4/6] Проверка ядра KMD, ADL/ADLX, DriverStore, античитов и сертификатов...'
    StepApi    = '  [5/6] Живая проверка DirectX 12, Vulkan и OpenGL...'
    StepLog    = '  [6/6] Сбор журналов Windows (Event Log, SetupAPI, дампы сбоев)...'
    Done       = '  [OK] Отчёт сохранён:'
    Hint       = '  Отправьте этот .txt файл в чат поддержки или любой нейросети для разбора проблемы.'
    OpenAsk    = '  Открыть отчёт в Блокноте сейчас? [Y/n]'
  }
  en = @{
    Banner     = '  AMD BC-160 Full System Diagnostics Collector (for AI & Support)'
    Collecting = '  Collecting system diagnostics...'
    StepSys    = '  [1/6] Checking OS, BIOS, Secure Boot, Test Signing & hardware...'
    StepGpu    = '  [2/6] Checking GPUs, PCIe links, VRAM BAR & monitors...'
    StepReg    = '  [3/6] Checking Display registry, Hybrid/ReLive, UMD DLLs & power settings...'
    StepBin    = '  [4/6] Checking KMD binary, ADL/ADLX, DriverStore, anti-cheats & AV...'
    StepApi    = '  [5/6] Running live DirectX 12, Vulkan & OpenGL checks...'
    StepLog    = '  [6/6] Collecting Windows logs (Event Log, SetupAPI, crash dumps)...'
    Done       = '  [OK] Report saved to:'
    Hint       = '  Upload or paste this .txt file to support chat or any AI assistant for analysis.'
    OpenAsk    = '  Open the report in Notepad now? [Y/n]'
  }
}
$L = $Msg[$Lang]

if ([string]::IsNullOrWhiteSpace($OutPath)) {
  $ts = Get-Date -Format 'yyyyMMdd_HHmmss'
  $fileName = "BC160_Diagnostics_$ts.txt"
  $OutPath = Join-Path $PackRoot $fileName
}

$sb = [System.Text.StringBuilder]::new()
function Add-Line([string]$line = '') { [void]$sb.AppendLine((Sanitize-Text $line)) }
function Add-Sec([string]$title) {
  Add-Line ''
  Add-Line ('================================================================================')
  Add-Line ("  $title")
  Add-Line ('================================================================================')
}

$flags = [System.Collections.Generic.List[string]]::new()
function Add-Flag([string]$sev, [string]$msg) {
  $flags.Add("[$sev] $msg")
}

Write-Host ''
Write-Host '===============================================================================' -ForegroundColor Cyan
Write-Host $L.Banner -ForegroundColor Cyan
Write-Host '===============================================================================' -ForegroundColor Cyan

# --- 1. OS, CPU, Board, Security ---
Write-Host $L.StepSys -ForegroundColor Yellow
$os    = Get-CimInstance Win32_OperatingSystem -ErrorAction SilentlyContinue
$cs    = Get-CimInstance Win32_ComputerSystem -ErrorAction SilentlyContinue
$cpu   = Get-CimInstance Win32_Processor -ErrorAction SilentlyContinue | Select-Object -First 1
$board = Get-CimInstance Win32_BaseBoard -ErrorAction SilentlyContinue
$bios  = Get-CimInstance Win32_BIOS -ErrorAction SilentlyContinue
$ram   = @(Get-CimInstance Win32_PhysicalMemory -ErrorAction SilentlyContinue)
$cvReg = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion' -ErrorAction SilentlyContinue
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

$secureBoot = 'Unknown/Legacy'
try { $secureBoot = [string](Confirm-SecureBootUEFI -ErrorAction Stop) } catch { $secureBoot = $_.Exception.Message }

$bcdLines = @()
try {
  $bcdRaw = & "$env:SystemRoot\System32\bcdedit.exe" /enum '{current}' 2>&1
  foreach ($bl in $bcdRaw) {
    if ($bl -match '^(testsigning|nointegritychecks|debug|hypervisorlaunchtype|nx|loadoptions)\s+') {
      $bcdLines += $bl.Trim()
      if ($bl -match 'testsigning\s+Yes') { Add-Flag 'WARN' 'Windows Test Signing is ON (anti-cheats like EAC/Vanguard/FACEIT may block games).' }
      if ($bl -match 'nointegritychecks\s+Yes') { Add-Flag 'WARN' 'Windows nointegritychecks is ON (blocks kernel anti-cheats).' }
    }
  }
} catch {}

$dgReg = Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity' -ErrorAction SilentlyContinue
$hvci  = if ($dgReg) { $dgReg.Enabled } else { 'N/A' }
$k32   = "$env:SystemRoot\System32\kernel32.dll"
$k32Ver = if (Test-Path $k32) { (Get-Item $k32).VersionInfo.FileVersion } else { 'Missing' }
$k32Sig = if (Test-Path $k32) { (Get-AuthenticodeSignature $k32).Status } else { 'Missing' }
if ($k32Sig -ne 'Valid') { Add-Flag 'CRITICAL' "System32\kernel32.dll Authenticode signature is $k32Sig (triggers EAC 0x0000002C)." }

# --- 2. GPUs, PCIe Links, BAR & Monitors ---
Write-Host $L.StepGpu -ForegroundColor Yellow
$vids  = @(Get-CimInstance Win32_VideoController -ErrorAction SilentlyContinue)
$pnpGpu = @(Get-CimInstance Win32_PnPEntity -Filter "PNPClass='Display' OR DeviceID LIKE 'PCI\\VEN_1002%' OR DeviceID LIKE 'PCI\\VEN_10DE%' OR DeviceID LIKE 'PCI\\VEN_8086%'" -ErrorAction SilentlyContinue | Where-Object { $_.PNPClass -in @('Display', $null, '') -or $_.Name -match 'Display|Video|Radeon|GeForce|NVIDIA|Intel|Graphics|VGA|BC-160' })
$memRes = @()
$pnpResRaw = ''
try {
  if (-not ('Bc160CfgMgr' -as [type])) {
    Add-Type -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
public static class Bc160CfgMgr {
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern uint CM_Locate_DevNodeW(out uint dn, string id, uint fl);
    [DllImport("cfgmgr32.dll")]
    static extern uint CM_Get_First_Log_Conf(out IntPtr lc, uint dn, uint fl);
    [DllImport("cfgmgr32.dll")]
    static extern uint CM_Get_Next_Res_Des(out IntPtr next, IntPtr cur, uint forRes, out uint resId, uint fl);
    [DllImport("cfgmgr32.dll")]
    static extern uint CM_Get_Res_Des_Data_Size(out uint sz, IntPtr rd, uint fl);
    [DllImport("cfgmgr32.dll")]
    static extern uint CM_Get_Res_Des_Data(IntPtr rd, byte[] buf, uint sz, uint fl);
    [DllImport("cfgmgr32.dll")]
    static extern uint CM_Free_Res_Des_Handle(IntPtr rd);
    [DllImport("cfgmgr32.dll")]
    static extern uint CM_Free_Log_Conf_Handle(IntPtr lc);
    public static string[] GetMemRanges(string id) {
        var list = new List<string>();
        uint dn;
        if (CM_Locate_DevNodeW(out dn, id, 0) != 0) return list.ToArray();
        IntPtr lc;
        if (CM_Get_First_Log_Conf(out lc, dn, 2) != 0 && CM_Get_First_Log_Conf(out lc, dn, 3) != 0) return list.ToArray();
        try {
            uint[] types = new uint[] { 1u, 7u };
            foreach (uint rt in types) {
                IntPtr cur = lc; bool first = true;
                while (true) {
                    IntPtr nxt; uint rid;
                    uint cr = CM_Get_Next_Res_Des(out nxt, cur, rt, out rid, 0);
                    if (!first && cur != IntPtr.Zero) CM_Free_Res_Des_Handle(cur);
                    if (cr != 0) break;
                    cur = nxt; first = false;
                    uint sz;
                    if (CM_Get_Res_Des_Data_Size(out sz, cur, 0) == 0 && sz >= 24) {
                        byte[] b = new byte[sz];
                        if (CM_Get_Res_Des_Data(cur, b, sz, 0) == 0) {
                            ulong s = BitConverter.ToUInt64(b, 8), e = BitConverter.ToUInt64(b, 16);
                            if (e >= s && (e - s) != ulong.MaxValue) {
                                double mb = Math.Round(((e - s + 1UL) / 1048576.0), 1);
                                if (mb >= 16.0) {
                                    string kind = (rt == 7u) ? "LargeMem" : "Mem";
                                    string a4 = (s > 0xFFFFFFFFUL) ? "64-bit >4G" : "32-bit <4G";
                                    list.Add(string.Format("{0}: 0x{1:X}..0x{2:X} ({3} MB, {4}, {5})", id, s, e, mb, kind, a4));
                                }
                            }
                        }
                    }
                }
            }
        } finally { if (lc != IntPtr.Zero) CM_Free_Log_Conf_Handle(lc); }
        return list.ToArray();
    }
}
"@ -ErrorAction SilentlyContinue
  }
  foreach ($g in $pnpGpu) {
    if ($g.DeviceID -match 'DEV_7360|VEN_1002') {
      $memRes += [Bc160CfgMgr]::GetMemRanges($g.DeviceID)
    }
  }
} catch {}
if ($memRes.Count -eq 0) {
  try {
    $pnpExec = if (Test-Path "$env:SystemRoot\Sysnative\pnputil.exe") { "$env:SystemRoot\Sysnative\pnputil.exe" } else { "$env:SystemRoot\System32\pnputil.exe" }
    $pnpResRaw = (& $pnpExec /enum-devices /class Display /resources 2>&1) -join "`n"
    $blocks = $pnpResRaw -split "(\r?\n){2,}"
    foreach ($blk in $blocks) {
      if ($blk -match 'DEV_7360|VEN_1002') {
        $idMatch = ([regex]::Match($blk, '(?:Instance ID|ИД экземпляра)\s*:\s*(.+)')).Groups[1].Value.Trim()
        $memMatches = [regex]::Matches($blk, '0x([0-9A-Fa-f]+)\s*-\s*0x([0-9A-Fa-f]+)')
        foreach ($mm in $memMatches) {
          $sAddr = [uint64]::Parse($mm.Groups[1].Value, [System.Globalization.NumberStyles]::HexNumber)
          $eAddr = [uint64]::Parse($mm.Groups[2].Value, [System.Globalization.NumberStyles]::HexNumber)
          $szMb  = [math]::Round((($eAddr - $sAddr + 1) / 1MB), 1)
          if ($szMb -ge 16) {
            $above4g = if ($sAddr -gt 0xFFFFFFFF) { '64-bit >4G' } else { '32-bit <4G' }
            $memRes += ("{0}: 0x{1:X}..0x{2:X} ({3} MB, {4})" -f $idMatch, $sAddr, $eAddr, $szMb, $above4g)
          }
        }
      }
    }
  } catch {}
}

$bcPresent = $false
$amdDisplayIds = @()
foreach ($g in $pnpGpu) {
  if ($g.DeviceID -match 'DEV_([0-9A-F]{4})') {
    $dev = $Matches[1].ToUpper()
    if ($g.DeviceID -match 'VEN_1002') {
      $amdDisplayIds += $dev
      if ($dev -eq '7360') { $bcPresent = $true }
      if ($dev -in @('164E','13C0','150E','15BF','15C8','1900','1901','1114')) { Add-Flag 'INFO' "AMD AM5 iGPU (DEV_$dev) detected — natively supported in WHQL 26.12.1 (164E/13C0) or side-by-side via MS Catalog (8000G/RDNA3)." }
      # Only flag true TeraScale (HD 5000/6000); keep GCN 1-3 (6658/665C/665D/6798/67B0/6810 etc.) clean
      if ($dev -match '^(688|689|68A|68B|68C|68D|68E|68F|670|671|672|673|674|675|676|677)') { Add-Flag 'CRITICAL' "Legacy AMD TeraScale GPU (DEV_$dev) detected — lacks WDDM 2.0 / DX12 offload and conflicts with modern AMD driver files." }
    }
  }
  if ($g.ConfigManagerErrorCode -ne 0) {
    Add-Flag 'CRITICAL' ("Display device error Code {0}: {1} ({2})" -f $g.ConfigManagerErrorCode, $g.Name, $g.DeviceID)
  }
}
if (-not $bcPresent) { Add-Flag 'INFO' 'DEV_7360 (BC-160) not detected in Win32_PnPEntity.' }

$monitors = @()
$monParentMap = @{}
try {
  foreach ($pm in @(Get-PnpDevice -Class Monitor -Status OK -ErrorAction SilentlyContinue)) {
    $pp = (Get-PnpDeviceProperty -InstanceId $pm.InstanceId -KeyName 'DEVPKEY_Device_Parent' -ErrorAction SilentlyContinue).Data
    if ($pp) { $monParentMap[$pm.InstanceId.ToUpper()] = [string]$pp }
  }
} catch {}
try {
  $wmiMons = @(Get-CimInstance -Namespace root\wmi -ClassName WmiMonitorID -ErrorAction SilentlyContinue)
  foreach ($m in $wmiMons) {
    $mfr = ([System.Text.Encoding]::ASCII.GetString(($m.ManufacturerName | Where-Object { $_ -gt 0 }))).Trim()
    $nam = ([System.Text.Encoding]::ASCII.GetString(($m.UserFriendlyName | Where-Object { $_ -gt 0 }))).Trim()
    $instKey = ($m.InstanceName -replace '_\d+$','').ToUpper()
    $par = if ($monParentMap.ContainsKey($instKey)) { $monParentMap[$instKey] } else { 'Unknown' }
    $monitors += "$mfr $nam [$($m.InstanceName)] -> ParentGPU=$par"
  }
} catch {}
if ($monitors.Count -eq 0 -and $monParentMap.Count -gt 0) {
  foreach ($kv in $monParentMap.GetEnumerator()) { $monitors += "$($kv.Key) -> ParentGPU=$($kv.Value)" }
}

# --- 3. Display Class Registry, Services, DLLs & Power ---
Write-Host $L.StepReg -ForegroundColor Yellow
$regAdapters = @()
Get-ChildItem -LiteralPath $ClassReg -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -match '^\d{4}$' } | ForEach-Object {
  $p = Get-ItemProperty -LiteralPath $_.PSPath -ErrorAction SilentlyContinue
  $regAdapters += [PSCustomObject]@{ Index = $_.PSChildName; Path = $_.PSPath; Props = $p }
}

$bc160RegIndex = ''
try {
  $pnpBc = Get-PnpDevice -Class Display -PresentOnly -ErrorAction SilentlyContinue | Where-Object { $_.InstanceId -match 'VEN_1002&DEV_7360' } | Select-Object -First 1
  if (-not $pnpBc) { $pnpBc = Get-PnpDevice -Class Display -ErrorAction Stop | Where-Object { $_.InstanceId -match 'VEN_1002&DEV_7360' } | Select-Object -First 1 }
  if ($pnpBc) {
    $drvProp = Get-PnpDeviceProperty -InstanceId $pnpBc.InstanceId -KeyName 'DEVPKEY_Device_Driver' -ErrorAction SilentlyContinue
    if ($drvProp -and $drvProp.Data -match '\\(\d{4})$') { $bc160RegIndex = $Matches[1] }
  }
} catch {}

foreach ($ra in $regAdapters) {
  $p = $ra.Props
  $mid = [string]$p.MatchingDeviceId
  $desc = [string]$p.DriverDesc
  $isBcAdapter = ($bc160RegIndex -and $ra.Index -eq $bc160RegIndex) -or ($mid -match '7360')
  if ($isBcAdapter) {
    if ($desc -match 'v540' -and $p.DriverVersion -notlike '32.0.13031.*') { Add-Flag 'WARN' "BC-160 [$($ra.Index)] is bound as workstation 'Pro v540' (locks OverDrive/Afterburner)." }
    if ($p.DriverVersion -notin @('32.0.21045.35002','32.0.21045.29003','31.0.24033.1003','31.0.12029.4013','30.0.21020.2','30.0.21030.1003','32.0.13031.3015')) { Add-Flag 'CRITICAL' "BC-160 [$($ra.Index)] DriverVersion is $($p.DriverVersion) instead of Native WHQL 26.12.1 (32.0.21045.35002)!" }
    if (($p.DriverVersion -like '32.0.21045.*' -or $p.DriverVersion -like '31.0.*') -and $p.KMD_EnableDceVmSupport -ne 1 -and $p.KMD_HybridGraphicsSupport -ne 1) { Add-Flag 'WARN' "BC-160 [$($ra.Index)] KMD_EnableDceVmSupport is NOT 1 (value='$($p.KMD_EnableDceVmSupport)') — required for Mini-DP output!" }
    if ($p.DisableWorkstation -ne 1) { Add-Flag 'WARN' "BC-160 [$($ra.Index)] DisableWorkstation is NOT 1 (value='$($p.DisableWorkstation)') — GPU may run in PRO/Workstation mode and lock OverDrive 8! Run Option [3] and reboot." }
    if ($p.KMD_DVRSupport -ne 1 -or $p.EnableReLiveOnHGLD -ne 1) { Add-Flag 'WARN' "BC-160 [$($ra.Index)] ReLive registry flags incomplete (KMD_DVRSupport=$($p.KMD_DVRSupport), EnableReLiveOnHGLD=$($p.EnableReLiveOnHGLD))." }
    $bcMsiVal = -1
    if ($pnpBc -and $pnpBc.InstanceId) {
      $msiRegP = "HKLM:\SYSTEM\CurrentControlSet\Enum\$($pnpBc.InstanceId)\Device Parameters\Interrupt Management\MessageSignaledInterruptProperties"
      $mv = (Get-ItemProperty -LiteralPath $msiRegP -Name 'MSISupported' -ErrorAction SilentlyContinue).MSISupported
      if ($null -ne $mv) { $bcMsiVal = [int]$mv }
    }
    $bcScVal = 'Default (AMD Optimized)'
    $scRaw = (Get-ItemProperty -LiteralPath (Join-Path $ra.Path 'UMD') -Name 'ShaderCache' -ErrorAction SilentlyContinue).ShaderCache
    if ($scRaw -is [byte[]] -and $scRaw.Length -ge 1) {
      $bcScVal = switch ($scRaw[0]) { 0x32 { 'Always On (32 00)' }; 0x31 { 'AMD Optimized (31 00)' }; 0x30 { 'Off (30 00)' }; default { "0x$($scRaw[0].ToString('X2'))" } }
    }
    $script:bcPerfDiag = "MSI-Mode=$bcMsiVal | ShaderCache=$bcScVal | Displayable=$($p.KMD_EnableDisplayableSupport) | KmdMPO=$($p.KMD_MPOSupport) | IFlip=$($p.KMD_FlipIndependent) | HwFlipQ=$($p.KmdEnableHwFlipQueue)"
    if ($bcMsiVal -ne 1) { Add-Flag 'WARN' "BC-160 MSI-Mode is NOT enabled (MSISupported=$bcMsiVal) — run v4.2.4 Fix Settings to reduce interrupt/DPC latency." }
  }
  if ($mid -match 'ven_10de' -and $p.DriverVersion) {
    $isPresentNv = @($pnpGpu | Where-Object { $_.DeviceID -match 'VEN_10DE' -and $_.DeviceID -match ("DEV_" + $(if($mid -match 'dev_([0-9a-f]{4})'){$Matches[1]}else{'XXXX'})) }).Count -gt 0
    if ($isPresentNv) {
      # NVIDIA DriverVersion format x.xx.1x.xxxx -> last 5 digits e.g. 23.21.13.9135 = 391.35, 21.21.13.4201 = 342.01
      $dvClean = ($p.DriverVersion -replace '\.', '')
      $nvDev = if ($mid -match 'dev_([0-9a-f]{4})') { $Matches[1].ToUpper() } else { '' }
      if ($dvClean.Length -ge 5) {
        $nvShort = [int]$dvClean.Substring($dvClean.Length - 5, 5)
        $isOldHw = $nvDev -match '^(0A6|0A2|0A3|0CA|0CB|05E|05F|060|061|062|063|064|065|06C|06D|06E|0DC|0DD|0DE|0DF|0E2|0E3|0F0|104|105|107|108|109|114|121|124|04|01|02|03)'
        if ($isOldHw -and $nvShort -lt 41000) {
          Add-Flag 'CRITICAL' ("Legacy NVIDIA Tesla/Fermi GPU detected on [$($ra.Index)] ($desc, DEV_$nvDev, ver $($p.DriverVersion) -> $($nvShort/100.0)): WDDM 1.2/2.3 lacks modern cross-adapter DX12/Vulkan offload (use Kepler 470+/Maxwell/Pascal or Mini-DP).")
        } elseif ($nvShort -lt 47000) {
          Add-Flag 'WARN' ("Outdated NVIDIA driver on [$($ra.Index)] ($desc, DEV_$nvDev, ver $($p.DriverVersion) -> $($nvShort/100.0)): update to 474.xx+ (Kepler) or latest (Maxwell/Pascal+) for reliable DX12 offload.")
        }
      }
    }
  }
}

$svcNames = @('amduw23g-206915-0f6fb46c','amduw23g-206089-9b4af6e9','amduw23g','amdwddmg','amdkmdag','amdkmdap','amdgpuv','atikmdag')
$svcInfo = @{}
foreach ($sn in $svcNames) {
  $sp = "HKLM:\SYSTEM\CurrentControlSet\Services\$sn"
  if (Test-Path -LiteralPath $sp) {
    $sProps = Get-ItemProperty -LiteralPath $sp -ErrorAction SilentlyContinue
    $svcInfo[$sn] = $sProps
    if ($sProps.PowerXpressLoad -eq -1 -or $sProps.PXScheme -eq 1) {
      Add-Flag 'WARN' "Legacy PowerXpressLoad/PXScheme flag found under Services\$sn."
    }
  }
}

$activeKmdSvc = if ($svcInfo['amduw23g-206915-0f6fb46c'] -and $svcInfo['amduw23g-206915-0f6fb46c'].ImagePath) { $svcInfo['amduw23g-206915-0f6fb46c'] } elseif ($svcInfo['amduw23g-206089-9b4af6e9'] -and $svcInfo['amduw23g-206089-9b4af6e9'].ImagePath) { $svcInfo['amduw23g-206089-9b4af6e9'] } elseif ($svcInfo['amduw23g'] -and $svcInfo['amduw23g'].ImagePath) { $svcInfo['amduw23g'] } elseif ($svcInfo['amdwddmg'] -and $svcInfo['amdwddmg'].ImagePath) { $svcInfo['amdwddmg'] } else { $svcInfo['amdkmdag'] }
foreach ($raTmp in $regAdapters) {
  $isBcTmp = ($bc160RegIndex -and $raTmp.Index -eq $bc160RegIndex) -or ($raTmp.Props.MatchingDeviceId -match '7360')
  if ($isBcTmp) {
    if ($raTmp.Props.DriverVersion -eq '32.0.21045.35002' -and $svcInfo['amduw23g-206915-0f6fb46c'] -and $svcInfo['amduw23g-206915-0f6fb46c'].ImagePath) { $activeKmdSvc = $svcInfo['amduw23g-206915-0f6fb46c'] }
    elseif ($raTmp.Props.DriverVersion -eq '32.0.21045.29003' -and $svcInfo['amduw23g-206089-9b4af6e9'] -and $svcInfo['amduw23g-206089-9b4af6e9'].ImagePath) { $activeKmdSvc = $svcInfo['amduw23g-206089-9b4af6e9'] }
    elseif ($raTmp.Props.DriverVersion -like '32.0.21045.*' -and $svcInfo['amduw23g-206915-0f6fb46c'] -and $svcInfo['amduw23g-206915-0f6fb46c'].ImagePath) { $activeKmdSvc = $svcInfo['amduw23g-206915-0f6fb46c'] }
    elseif (($raTmp.Props.DriverVersion -like '30.0.210*' -or $raTmp.Props.DriverVersion -like '31.0.12029.*') -and $svcInfo['amdwddmg'] -and $svcInfo['amdwddmg'].ImagePath) { $activeKmdSvc = $svcInfo['amdwddmg'] }
    elseif (($raTmp.Props.DriverVersion -like '31.0.24033.*' -or $raTmp.Props.DriverVersion -like '32.0.13031.*' -or $raTmp.Props.DriverVersion -like '31.0.22044.*') -and $svcInfo['amduw23g'] -and $svcInfo['amduw23g'].ImagePath) { $activeKmdSvc = $svcInfo['amduw23g'] }
  }
}
$kmdFile = if ($activeKmdSvc -and $activeKmdSvc.ImagePath) { $activeKmdSvc.ImagePath -replace '^\\SystemRoot\\', "$env:SystemRoot\" } else { '' }
$kmdInfo = $null
$detectedKernelTag = 'Unknown'
if ($kmdFile -and (Test-Path -LiteralPath $kmdFile)) {
  $ki = Get-Item -LiteralPath $kmdFile
  $ksig = (Get-AuthenticodeSignature -LiteralPath $kmdFile).Status
  if ($ksig -ne 'Valid') { Add-Flag 'CRITICAL' "Active KMD binary signature is $ksig ($kmdFile) — do NOT use atikmdag-patcher! Anti-cheats & Secure Boot will block it." }
  $kmdInfo = [PSCustomObject]@{ Path = $kmdFile; Ver = $ki.VersionInfo.FileVersion; Size = $ki.Length; Date = $ki.LastWriteTime; Sig = $ksig }
  if ($ki.VersionInfo.FileVersion -eq '32.0.21045.35002') { $detectedKernelTag = '26.12.1-Native' }
  elseif ($ki.VersionInfo.FileVersion -like '32.0.21045.*') { $detectedKernelTag = '26.11.2-Native' }
  elseif ($ki.VersionInfo.FileVersion -like '31.0.24033.*') { $detectedKernelTag = '24.5.1' }
  elseif ($ki.VersionInfo.FileVersion -like '31.0.12029.*') { $detectedKernelTag = '22.10.3' }
  elseif ($ki.VersionInfo.FileVersion -like '30.0.21020.*') { $detectedKernelTag = '22.Q2' }
  elseif ($ki.VersionInfo.FileVersion -like '30.0.21030.*') { $detectedKernelTag = '2210' }
  elseif ($ki.VersionInfo.FileVersion -like '32.0.13031.*') { $detectedKernelTag = '25.3.1' }
  elseif ($ki.VersionInfo.FileVersion -like '30.0.15021.*') {
    $detectedKernelTag = '22.5.1 (INCOMPATIBLE ADL)'
    Add-Flag 'CRITICAL' "Legacy WHQL 22.5.1 ($($ki.VersionInfo.FileVersion)) is incompatible with Adrenalin 26.12.1! Upgrade to v4.1 (Native WHQL 26.12.1)."
  }
  elseif ($ki.VersionInfo.FileVersion -like '31.0.22044.*') {
    $detectedKernelTag = '2320 (DEPRECATED)'
    Add-Flag 'CRITICAL' "Deprecated KMD 2320 ($($ki.VersionInfo.FileVersion)) detected — upgrade to v4.1 (Native WHQL 26.12.1)."
  }
  elseif ($ki.VersionInfo.FileVersion -like '32.0.12011.*') {
    $detectedKernelTag = '2319 (DEPRECATED)'
    Add-Flag 'CRITICAL' "Deprecated KMD 2319 ($($ki.VersionInfo.FileVersion)) detected — upgrade to v4.1 (Native WHQL 26.12.1)."
  }
  else {
    Add-Flag 'WARN' "Active Kernel binary amdkmdag.sys version is $($ki.VersionInfo.FileVersion) ($kmdFile), expected 32.0.21045.35002 (Native WHQL 26.12.1)."
  }
} else {
  Add-Flag 'WARN' "Active AMD KMD service ImagePath missing or not found: $kmdFile"
}

$gfxDrv = Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\GraphicsDrivers' -ErrorAction SilentlyContinue
$gpuPrefs = Get-ItemProperty 'HKCU:\Software\Microsoft\DirectX\UserGpuPreferences' -ErrorAction SilentlyContinue

$pcieAspmSummary = ''
try {
  $pcieAspmLines = @(& powercfg.exe /q SCHEME_CURRENT SUB_PCIEXPRESS ASPM 2>&1)
  $hexLines = @($pcieAspmLines | Where-Object { $_ -match '0x([0-9A-Fa-f]{8})' })
  if ($hexLines.Count -ge 2) {
    $acLine = $hexLines[-2].Trim()
    $dcLine = $hexLines[-1].Trim()
    $pcieAspmSummary = "$acLine | $dcLine"
    if ($acLine -match '0x0+([12])\s*$') {
      Add-Flag 'WARN' "PCIe Link State Power Management (ASPM) on AC is NOT Off (index 0x$($Matches[1])) — may cause adapter drop/switch on dual-GPU."
    }
  } elseif ($hexLines.Count -eq 1) {
    $pcieAspmSummary = $hexLines[-1].Trim()
  }
} catch {}

# --- 4. System Binaries, ADL/ADLX, Custom UMD, DriverStore, Anti-Cheat ---
Write-Host $L.StepBin -ForegroundColor Yellow
$adlCheckPaths = @(
  "$env:SystemRoot\System32\atiadlxx.dll",
  "$env:SystemRoot\System32\amdadlx64.dll",
  "$env:SystemRoot\SysWOW64\atiadlxx.dll",
  "$env:SystemRoot\SysWOW64\atiadlxy.dll",
  "$env:SystemRoot\SysWOW64\amdadlx32.dll"
)
$adlList = @()
foreach ($ap in $adlCheckPaths) {
  if (Test-Path -LiteralPath $ap) {
    $ai = Get-Item -LiteralPath $ap
    $asig = (Get-AuthenticodeSignature -LiteralPath $ap).Status
    $adlList += ("$ap | ver=$($ai.VersionInfo.FileVersion) | size=$($ai.Length) | sig=$asig")
    if ($ap -match 'System32\\atiadlxx\.dll$' -and $ai.VersionInfo.FileVersion -notin @('7.22.10.1478','7.22.20.1484','7.23.40.1556','7.24.30.1582','7.25.10.1590')) {
      Add-Flag 'WARN' "System32\atiadlxx.dll version is $($ai.VersionInfo.FileVersion) (expected 7.23.40.1556 for 24.5.1 or 7.22.20.1484 for 22.10.3)."
    }
  } else {
    $adlList += "$ap | MISSING"
  }
}

$kmdDir = if ($kmdFile -and (Test-Path -LiteralPath $kmdFile)) { Split-Path $kmdFile -Parent } else { '' }
$xcActive = if ($detectedKernelTag -like '26.*-Native' -and $kmdDir) { Join-Path $kmdDir 'amdxc64.dll' } else { Join-Path $TargetUmdDir 'amdxc64.dll' }
if (Test-Path -LiteralPath $xcActive) {
  $xcSig = (Get-AuthenticodeSignature -LiteralPath $xcActive).Status
  if ($xcSig -ne 'Valid') {
    $p37Tag = ''
    try {
      $fiXc = Get-Item -LiteralPath $xcActive -ErrorAction SilentlyContinue
      $p37Off = if ($fiXc -and $fiXc.Length -eq 82429312) { 0x05B136B } elseif ($fiXc -and $fiXc.Length -eq 82423096) { 0x05B111B } else { -1 }
      if ($p37Off -gt 0) {
        $fsXc = [IO.File]::Open($xcActive, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite)
        try {
          [void]$fsXc.Seek($p37Off, [IO.SeekOrigin]::Begin)
          $p37b = New-Object byte[] 6
          if ($fsXc.Read($p37b, 0, 6) -eq 6) {
            $p37On = ($p37b[0] -eq 0xE9 -and $p37b[1] -eq 0xB7 -and $p37b[5] -eq 0x90)
            $p37Tag = " | dx12_p37_fix=$p37On"
          }
        } finally { $fsXc.Dispose() }
      }
    } catch {}
    Add-Flag 'INFO' "Legacy DriverStore FSR 4 mode active ($xcActive sig=$xcSig$p37Tag). Upgrade to v4.1 Auto-Proxy for clean WHQL."
  }
}
$gcfInfo = 'N/A'
if ($kmdDir) {
  $gcfPath = Join-Path $kmdDir 'amdgcf.dat'
  if (Test-Path -LiteralPath $gcfPath) {
    $gb = [IO.File]::ReadAllBytes($gcfPath)
    $gCnt = if ($gb.Length -ge 4) { [BitConverter]::ToUInt32($gb, 0) } else { 0 }
    $revs7360 = @()
    for ($gi = 0; $gi -lt $gCnt -and (12 + $gi * 3 + 2) -lt $gb.Length; $gi++) {
      $off = 12 + $gi * 3
      $raw = [BitConverter]::ToUInt16($gb, $off)
      $did = ($raw - 3 * $gi - 12) -band 0xFFFF
      if ($did -eq 0x7360) { $revs7360 += ('{0:X2}' -f $gb[$off + 2]) }
    }
    $liveRev = ''
    if ($pnpBc -and $pnpBc.InstanceId -match 'REV_([0-9A-Fa-f]{2})') { $liveRev = $Matches[1].ToUpper() }
    $has7360 = if ($liveRev) { $revs7360 -contains $liveRev } else { $revs7360.Count -gt 0 }
    $revsStr = if ($revs7360.Count -gt 0) { $revs7360 -join '/' } else { 'none' }
    $gcfInfo = "$gcfPath | size=$($gb.Length) B | count=$gCnt | live_rev=$liveRev | revs_7360=$revsStr | has_live_rev=$has7360"
    if ($detectedKernelTag -like '26.*-Native' -and -not $has7360) {
      Add-Flag 'CRITICAL' "amdgcf.dat is missing BC-160 (DEV_7360 REV_$liveRev, table has: $revsStr)! Run v4.1 Fix Settings."
    }
  }
}

$pnpDrivers = ''
try {
  $pnpExec = if (Test-Path "$env:SystemRoot\Sysnative\pnputil.exe") { "$env:SystemRoot\Sysnative\pnputil.exe" } else { "$env:SystemRoot\System32\pnputil.exe" }
  $rawDrv = (& $pnpExec /enum-drivers 2>&1) -join "`n"
  $blocks = $rawDrv -split "(\r?\n){2,}"
  $kept = @()
  foreach ($blk in $blocks) {
    if ($blk -match 'Display|Advanced Micro Devices|AMD|NVIDIA|Intel|Radeon') {
      $kept += $blk.Trim()
    }
  }
  $pnpDrivers = $kept -join "`n---`n"
} catch {}

$avList = @(Get-CimInstance -Namespace 'root\SecurityCenter2' -ClassName AntiVirusProduct -ErrorAction SilentlyContinue | ForEach-Object { "$($_.displayName) [state=$($_.productState)]" })
$acServices = @('EasyAntiCheat','EasyAntiCheat_EOS','BEService','vgc','vgk','FACEIT','BC160_FSR4_Tray') | ForEach-Object {
  $s = Get-Service -Name $_ -ErrorAction SilentlyContinue
  if ($s) { "$_ : $($s.Status) ($($s.StartType))" }
}

# --- 5. Live DX12 / Vulkan / OpenGL Probe (isolated in child process so native AV never kills Diagnostics!) ---
Write-Host $L.StepApi -ForegroundColor Yellow
$apiLines = @()
function Invoke-IsolatedProbe([string]$ScriptBody, [int]$TimeoutSec = 15) {
  $tmpPs = Join-Path $env:TEMP ("bc160_probe_{0}.ps1" -f ([Guid]::NewGuid().ToString('N')))
  try {
    [System.IO.File]::WriteAllText($tmpPs, $ScriptBody, (New-Object System.Text.UTF8Encoding($true)))
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe"
    $psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -File `"$tmpPs`""
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $p = [System.Diagnostics.Process]::Start($psi)
    $outTask = $p.StandardOutput.ReadToEndAsync()
    $errTask = $p.StandardError.ReadToEndAsync()
    if (-not $p.WaitForExit($TimeoutSec * 1000)) {
      try { $p.Kill() } catch {}
      return @("Probe timed out after ${TimeoutSec}s")
    }
    $stdout = $outTask.Result
    $stderr = $errTask.Result
    $lines = @()
    if ($stdout) { $lines += ($stdout -split "\r?\n" | Where-Object { $_.Trim() -ne '' }) }
    if ($p.ExitCode -ne 0) {
      $errFirst = if ($stderr) { (($stderr -split "\r?\n" | Where-Object { $_.Trim() -ne '' }) | Select-Object -First 2) -join ' | ' } else { '' }
      $lines += ("Probe exited with code 0x{0:X8} ({1}) {2}" -f ([uint32]$p.ExitCode), $p.ExitCode, $errFirst)
    }
    return $lines
  } catch {
    return @("Isolated probe error: " + $_.Exception.Message)
  } finally {
    try { if ($tmpPs -and [System.IO.File]::Exists($tmpPs)) { [System.IO.File]::Delete($tmpPs) } } catch {}
  }
}

$dx12Child = @'
Add-Type -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
public static class DiagDx12Probe {
  [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(ref Guid riid, out IntPtr ppFactory);
  [DllImport("d3d12.dll")] static extern int D3D12CreateDevice(IntPtr pAdapter, int minLevel, ref Guid riid, out IntPtr ppDevice);
  [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int EnumAdapters1Del(IntPtr self, uint idx, out IntPtr ppAdapter);
  [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int GetDesc1Del(IntPtr self, out DXGI_ADAPTER_DESC1 desc);
  [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int CheckFeatDel(IntPtr self, int feat, IntPtr data, uint size);
  [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate uint ReleaseDel(IntPtr self);
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
  struct DXGI_ADAPTER_DESC1 {
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
    public uint VendorId, DeviceId, SubSysId, Revision;
    public UIntPtr DedicatedVideoMemory, DedicatedSystemMemory, SharedSystemMemory;
    public long AdapterLuid; public uint Flags;
  }
  static T Vt<T>(IntPtr p, int idx) where T : class {
    IntPtr vt = Marshal.ReadIntPtr(p);
    return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(vt, idx * IntPtr.Size), typeof(T)) as T;
  }
  public static void Run() {
    Guid gFac = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
    Guid gDev = new Guid("189819f1-1db6-4b57-be54-1821339b85f7");
    IntPtr fac; int hrF = CreateDXGIFactory1(ref gFac, out fac);
    if (hrF != 0) { Console.WriteLine("CreateDXGIFactory1 failed: 0x" + hrF.ToString("X8")); return; }
    var enumA = Vt<EnumAdapters1Del>(fac, 12);
    for (uint i = 0; i < 8; i++) {
      IntPtr ad; if (enumA(fac, i, out ad) != 0) break;
      DXGI_ADAPTER_DESC1 d; Vt<GetDesc1Del>(ad, 10)(ad, out d);
      string line = string.Format("DXGI[{0}]: {1} (VEN={2:X4} DEV={3:X4} REV={4:X2} VRAM={5}MB Flags=0x{6:X})",
        i, d.Description, d.VendorId, d.DeviceId, d.Revision, (ulong)d.DedicatedVideoMemory / (1024UL*1024UL), d.Flags);
      Console.WriteLine(line);
      IntPtr dev; int hrD = D3D12CreateDevice(ad, 0xB000, ref gDev, out dev);
      if (hrD == 0) {
        var cf = Vt<CheckFeatDel>(dev, 13);
        IntPtr pSm = Marshal.AllocHGlobal(4);
        int smRes = 0;
        foreach (int candSm in new int[] { 0x68, 0x67, 0x66, 0x65, 0x60, 0x51 }) {
          Marshal.WriteInt32(pSm, candSm);
          if (cf(dev, 7, pSm, 4) == 0) { smRes = Marshal.ReadInt32(pSm); break; }
        }
        Console.WriteLine("  -> D3D12 OK (SM 0x" + smRes.ToString("X") + ")");
        Marshal.FreeHGlobal(pSm);
        Vt<ReleaseDel>(dev, 2)(dev);
      } else {
        Console.WriteLine("  -> D3D12 FAIL hr=0x" + hrD.ToString("X8"));
      }
      Vt<ReleaseDel>(ad, 2)(ad);
    }
    Vt<ReleaseDel>(fac, 2)(fac);
  }
}
"@
[DiagDx12Probe]::Run()
'@
$apiLines += Invoke-IsolatedProbe $dx12Child 15

try {
  $vki = @(
    (Join-Path $TargetUmdDir 'vulkaninfo64.exe'),
    (Join-Path $DataDir 'KMD_26.12.1\WT6A_INF\B026884\vulkaninfo64.exe'),
    "$env:SystemRoot\System32\vulkaninfo.exe"
  ) | Where-Object { Test-Path $_ } | Select-Object -First 1
  if ($vki) {
    $vkPsi = New-Object System.Diagnostics.ProcessStartInfo
    $vkPsi.FileName = $vki
    $vkPsi.Arguments = '--summary'
    $vkPsi.UseShellExecute = $false
    $vkPsi.CreateNoWindow = $true
    $vkPsi.RedirectStandardOutput = $true
    $vkPsi.RedirectStandardError = $true
    $vkP = [System.Diagnostics.Process]::Start($vkPsi)
    $vkOutTask = $vkP.StandardOutput.ReadToEndAsync()
    $vkErrTask = $vkP.StandardError.ReadToEndAsync()
    if (-not $vkP.WaitForExit(10000)) {
      try { $vkP.Kill() } catch {}
      $apiLines += 'Vulkan: vulkaninfo64 timed out after 10s'
    } else {
      $vkRaw = ($vkOutTask.Result + "`n" + $vkErrTask.Result) -split "\r?\n"
      foreach ($vl in ($vkRaw | Where-Object { $_ -match 'GPU|apiVersion|driverVersion|deviceID|deviceName|driverInfo|conformanceVersion|ERROR' })) {
        $apiLines += ("Vulkan: " + $vl.Trim())
      }
    }
  } else {
    $apiLines += 'Vulkan: vulkaninfo64.exe not found'
  }
} catch { $apiLines += ("Vulkan probe error: " + $_.Exception.Message) }

$glChild = @'
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class DiagGlProbe {
  [StructLayout(LayoutKind.Sequential)] struct PFD { public ushort nSize,nVersion; public uint dwFlags; public byte iPixelType,cColorBits,cRedBits,cRedShift,cGreenBits,cGreenShift,cBlueBits,cBlueShift,cAlphaBits,cAlphaShift,cAccumBits,cAccumRedBits,cAccumGreenBits,cAccumBlueBits,cAccumAlphaBits,cDepthBits,cStencilBits,cAuxBuffers,iLayerType,bReserved; public uint dwLayerMask,dwVisibleMask,dwDamageMask; }
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern IntPtr CreateWindowEx(uint ex, string cls, string ttl, uint st, int x, int y, int w, int h, IntPtr p, IntPtr m, IntPtr i, IntPtr l);
  [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hw);
  [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hw, IntPtr dc);
  [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr hw);
  [DllImport("gdi32.dll")] static extern int ChoosePixelFormat(IntPtr dc, ref PFD pfd);
  [DllImport("gdi32.dll")] static extern bool SetPixelFormat(IntPtr dc, int f, ref PFD pfd);
  [DllImport("opengl32.dll")] static extern IntPtr wglCreateContext(IntPtr dc);
  [DllImport("opengl32.dll")] static extern bool wglMakeCurrent(IntPtr dc, IntPtr ctx);
  [DllImport("opengl32.dll")] static extern bool wglDeleteContext(IntPtr ctx);
  [DllImport("opengl32.dll")] static extern IntPtr glGetString(uint name);
  public static void Run() {
    IntPtr hw = CreateWindowEx(0, "STATIC", "", 0, 0, 0, 16, 16, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
    IntPtr dc = GetDC(hw);
    PFD pfd = new PFD(); pfd.nSize = (ushort)Marshal.SizeOf(typeof(PFD)); pfd.nVersion = 1; pfd.dwFlags = 0x25; pfd.cColorBits = 32; pfd.cDepthBits = 24;
    SetPixelFormat(dc, ChoosePixelFormat(dc, ref pfd), ref pfd);
    IntPtr ctx = wglCreateContext(dc);
    string res = "OpenGL: failed to create context";
    if (ctx != IntPtr.Zero && wglMakeCurrent(dc, ctx)) {
      string vend = Marshal.PtrToStringAnsi(glGetString(0x1F00));
      string rend = Marshal.PtrToStringAnsi(glGetString(0x1F01));
      string ver  = Marshal.PtrToStringAnsi(glGetString(0x1F02));
      res = string.Format("OpenGL: Vendor={0} | Renderer={1} | Version={2}", vend, rend, ver);
      wglMakeCurrent(IntPtr.Zero, IntPtr.Zero); wglDeleteContext(ctx);
    }
    ReleaseDC(hw, dc); DestroyWindow(hw); Console.WriteLine(res);
  }
}
"@
[DiagGlProbe]::Run()
'@
$apiLines += Invoke-IsolatedProbe $glChild 12

# --- 6. Event Logs, SetupAPI & Dumps ---
Write-Host $L.StepLog -ForegroundColor Yellow
$since = (Get-Date).AddDays(-7)
$sysEvents = @()
try {
  $ev = Get-WinEvent -FilterHashtable @{ LogName = 'System'; Level = 1,2,3; StartTime = $since } -MaxEvents 120 -ErrorAction SilentlyContinue |
    Where-Object { $_.ProviderName -match 'Display|amduw23g|amdwddmg|amdkmdag|nvlddmkm|igfx|DxgKrnl|WHEA|Kernel-Power|BugCheck|PlugPlay|atikmdag' -or $_.Id -in 41,1001,4101,4109,4115,419 -or $_.Message -match 'amdkmdag|amdwddmg|amduw23g|7360|164E|TDR|Display|nvlddmkm' } |
    Select-Object -First 25
  foreach ($e in $ev) {
    $m = ($e.Message -replace '\s+', ' ').Trim()
    if ($m.Length -gt 240) { $m = $m.Substring(0, 240) + '...' }
    $sysEvents += ("{0:yyyy-MM-dd HH:mm:ss} | Lvl={1} | ID={2} | {3} | {4}" -f $e.TimeCreated, $e.LevelDisplayName, $e.Id, $e.ProviderName, $m)
  }
} catch {}

$appEvents = @()
try {
  $evA = Get-WinEvent -FilterHashtable @{ LogName = 'Application'; Level = 1,2; StartTime = $since } -MaxEvents 100 -ErrorAction SilentlyContinue |
    Where-Object { $_.Id -in 1000,1001,1002 -or $_.Message -match 'amd|radeon|ati|vulkan|dx12|EasyAntiCheat|RadeonSoftware|FanControl|AMDRSServ|Rust|cs2|re9' } |
    Select-Object -First 20
  foreach ($e in $evA) {
    $m = ($e.Message -replace '\s+', ' ').Trim()
    if ($m.Length -gt 420) { $m = $m.Substring(0, 420) + '...' }
    $appEvents += ("{0:yyyy-MM-dd HH:mm:ss} | ID={1} | {2} | {3}" -f $e.TimeCreated, $e.Id, $e.ProviderName, $m)
  }
} catch {}

$setupTail = @()
$setupLog = "$env:SystemRoot\INF\setupapi.dev.log"
if (Test-Path -LiteralPath $setupLog) {
  try {
    $sl = Get-Content -LiteralPath $setupLog -Tail 3500 -ErrorAction SilentlyContinue
    for ($i = $sl.Count - 1; $i -ge 0; $i--) {
      if ($sl[$i] -match 'DEV_7360|u0206915|u0206089|amduw23g|DEV_164E|DEV_13C0|DEV_1681') {
        $start = $i
        while ($start -gt 0 -and $start -gt ($i - 40) -and $sl[$start] -notmatch '^>>>  \[') { $start-- }
        $end = $i
        while ($end -lt ($sl.Count - 1) -and $end -lt ($i + 45) -and $sl[$end] -notmatch '^<<<  \[Exit status:') { $end++ }
        $setupTail = $sl[$start..$end]
        break
      }
    }
  } catch {}
}

$winNtWin = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Windows' -ErrorAction SilentlyContinue
$appInitDlls = if ($winNtWin) { "AppInit_DLLs='$($winNtWin.AppInit_DLLs)' Load=$($winNtWin.LoadAppInit_DLLs)" } else { 'N/A' }
if ($winNtWin -and $winNtWin.LoadAppInit_DLLs -eq 1 -and -not [string]::IsNullOrWhiteSpace($winNtWin.AppInit_DLLs)) {
  Add-Flag 'WARN' "AppInit_DLLs active ($($winNtWin.AppInit_DLLs)) — can trigger anti-cheat errors (EAC/Vanguard)."
}

$dumps = @()
foreach ($dp in @("$env:SystemRoot\Minidump", "$env:LOCALAPPDATA\CrashDumps")) {
  if (Test-Path -LiteralPath $dp) {
    Get-ChildItem -LiteralPath $dp -Filter '*.dmp' -ErrorAction SilentlyContinue |
      Sort-Object LastWriteTime -Descending | Select-Object -First 10 |
      ForEach-Object { $dumps += ("{0} | {1:yyyy-MM-dd HH:mm:ss} | {2:N1} KB" -f $_.FullName, $_.LastWriteTime, ($_.Length / 1KB)) }
  }
}

# --- 7. Overdrive8 Tuning, CNext Bridge & VR / ReLive Probes ---
$tuningLines = @()
$cnDir = 'C:\Program Files\AMD\CNext\CNext'
foreach ($f in @('atiadlxx.dll','atiadlxx_real.dll','atiadlxx_od8.dll','RadeonSoftware.exe','AMDRSServ.exe','awvrrt64.dll')) {
  $fp = Join-Path $cnDir $f
  if (Test-Path -LiteralPath $fp) {
    $fi = Get-Item -LiteralPath $fp
    $sg = (Get-AuthenticodeSignature -LiteralPath $fp).Status
    $tuningLines += ("  CNext\{0,-18} : ver={1} | size={2} | sig={3}" -f $f, $fi.VersionInfo.FileVersion, $fi.Length, $sg)
  } else {
    $tuningLines += ("  CNext\{0,-18} : MISSING" -f $f)
  }
}
if ($detectedKernelTag -in @('22.Q2','2210','22.10.3') -and (Test-Path (Join-Path $cnDir 'RadeonSoftware.exe')) -and -not (Test-Path (Join-Path $cnDir 'atiadlxx_od8.dll'))) {
  Add-Flag 'WARN' "CNext OD8 Bridge (atiadlxx_od8.dll) is missing — Adrenalin Performance -> Tuning Custom tab will be empty on KMD $detectedKernelTag. Run Option [3] to fix."
}

$cnAdlxPath = Join-Path $cnDir 'amdadlx64.dll'
if (Test-Path -LiteralPath $cnAdlxPath) {
  $cai = Get-Item -LiteralPath $cnAdlxPath
  $cas = (Get-AuthenticodeSignature -LiteralPath $cnAdlxPath).Status
  $tuningLines += ("  CNext\amdadlx64.dll      : ver={0} | size={1} | sig={2}" -f $cai.VersionInfo.FileVersion, $cai.Length, $cas)
}
$vrProbeStr = 'Probe skipped'
$od8Child = @'
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class DiagOd8Probe {
  [DllImport("kernel32.dll", CharSet=CharSet.Unicode)] static extern bool SetDllDirectoryW(string p);
  [DllImport("kernel32.dll", CharSet=CharSet.Unicode)] static extern IntPtr LoadLibraryW(string p);
  [DllImport("kernel32.dll", CharSet=CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr h, string n);
  [DllImport("kernel32.dll")] static extern bool FreeLibrary(IntPtr h);
  [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr MDel(int s);
  [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int CrDel(MDel cb, int ec, out IntPtr ctx);
  [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DsDel(IntPtr ctx);
  [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Od8Del(IntPtr ctx, int idx, IntPtr p);
  [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int AlvrDel(ulong ver, out IntPtr fac);
  [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int AmfDel(ulong ver, out IntPtr fac);
  static MDel gA = new MDel(Alloc);
  static IntPtr Alloc(int s) { return Marshal.AllocHGlobal(s); }
  public static string ProbeAdl(string dllPath) {
    if (!System.IO.File.Exists(dllPath)) return "MISSING: " + dllPath;
    SetDllDirectoryW(System.IO.Path.GetDirectoryName(dllPath));
    IntPtr h = LoadLibraryW(dllPath);
    if (h == IntPtr.Zero) return "LoadLibrary failed (" + Marshal.GetLastWin32Error() + "): " + dllPath;
    try {
      IntPtr pCr = GetProcAddress(h, "ADL2_Main_Control_Create");
      IntPtr pOd = GetProcAddress(h, "ADL2_Overdrive8_Init_Setting_Get");
      IntPtr pDs = GetProcAddress(h, "ADL2_Main_Control_Destroy");
      if (pCr == IntPtr.Zero || pOd == IntPtr.Zero) return "Missing ADL2 OD8 exports";
      IntPtr ctx = IntPtr.Zero;
      int rC = ((CrDel)Marshal.GetDelegateForFunctionPointer(pCr, typeof(CrDel)))(gA, 1, out ctx);
      if (rC != 0 || ctx == IntPtr.Zero) return "ADL2_Main_Control_Create rc=" + rC;
      IntPtr a = Marshal.AllocHGlobal(4096);
      for (int k=0;k<4096;k++) Marshal.WriteByte(a,k,0);
      Marshal.WriteInt32(a, 0, 32);
      int rO = ((Od8Del)Marshal.GetDelegateForFunctionPointer(pOd, typeof(Od8Del)))(ctx, 0, a);
      int cnt = Marshal.ReadInt32(a, 0);
      int cap = Marshal.ReadInt32(a, 4);
      Marshal.FreeHGlobal(a);
      if (pDs != IntPtr.Zero) ((DsDel)Marshal.GetDelegateForFunctionPointer(pDs, typeof(DsDel)))(ctx);
      return string.Format("rc={0} count={1} caps=0x{2:X8} ({3})", rO, cnt, cap, dllPath);
    } finally { FreeLibrary(h); SetDllDirectoryW(null); }
  }
  public static string ProbeVr() {
    string lvrRes = "amdlvr64 missing", amfRes = "amfrt64 missing";
    IntPtr hl = LoadLibraryW(@"C:\Windows\System32\amdlvr64.dll");
    if (hl != IntPtr.Zero) {
      IntPtr fn = GetProcAddress(hl, "ALVRInit");
      if (fn != IntPtr.Zero) {
        IntPtr fac = IntPtr.Zero;
        int rc = ((AlvrDel)Marshal.GetDelegateForFunctionPointer(fn, typeof(AlvrDel)))(0x0001000000000000UL, out fac);
        lvrRes = string.Format("ALVRInit rc={0} (fac=0x{1:X})", rc, fac.ToInt64());
      } else lvrRes = "ALVRInit export missing";
      FreeLibrary(hl);
    }
    IntPtr ha = LoadLibraryW(@"C:\Windows\System32\amfrt64.dll");
    if (ha != IntPtr.Zero) {
      IntPtr fn = GetProcAddress(ha, "AMFInit");
      if (fn != IntPtr.Zero) {
        IntPtr fac = IntPtr.Zero;
        int rc = ((AmfDel)Marshal.GetDelegateForFunctionPointer(fn, typeof(AmfDel)))(0x0001000400210000UL, out fac);
        amfRes = string.Format("AMFInit rc={0} (fac=0x{1:X})", rc, fac.ToInt64());
      } else amfRes = "AMFInit export missing";
      FreeLibrary(ha);
    }
    return "LiquidVR=" + lvrRes + " | AMF=" + amfRes;
  }
}
"@
Write-Output ("OD8_SYS=" + [DiagOd8Probe]::ProbeAdl("$env:SystemRoot\System32\atiadlxx.dll"))
if (Test-Path -LiteralPath 'C:\Program Files\AMD\CNext\CNext\atiadlxx.dll') {
  Write-Output ("OD8_CN=" + [DiagOd8Probe]::ProbeAdl('C:\Program Files\AMD\CNext\CNext\atiadlxx.dll'))
}
Write-Output ("VR_STR=" + [DiagOd8Probe]::ProbeVr())
'@
foreach ($ol in @(Invoke-IsolatedProbe $od8Child 12)) {
  if ($ol -like 'OD8_SYS=*')    { $tuningLines += ("  Live OD8 (System32): " + $ol.Substring(8)) }
  elseif ($ol -like 'OD8_CN=*') { $tuningLines += ("  Live OD8 (CNext)   : " + $ol.Substring(7)) }
  elseif ($ol -like 'VR_STR=*') { $vrProbeStr = $ol.Substring(7) }
  else { $tuningLines += ("  OD8/VR Probe       : " + $ol) }
}

$vrLines = @()
$vrLines += ("  Live VR/AMF        : " + $vrProbeStr)
$msiProds = @(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*','HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*' -ErrorAction SilentlyContinue |
  Where-Object { $_.DisplayName -match 'AMD|Radeon|DVR|ReLive|WVR|VR' } | ForEach-Object { "$($_.DisplayName) [$($_.DisplayVersion)]" })
$vrLines += ("  AMD MSI Packages   : " + $(if ($msiProds.Count -gt 0) { $msiProds -join '; ' } else { 'None' }))
if ($msiProds -match 'AMD WVR64') { Add-Flag 'WARN' 'Legacy AMD WVR64 (driver_amdwvr.dll) is installed — can hijack SteamVR and cause disconnects in Steam Link / Virtual Desktop.' }
$dwmReg = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\Dwm' -ErrorAction SilentlyContinue
$dxGlob = (Get-ItemProperty 'HKCU:\Software\Microsoft\DirectX\UserGpuPreferences' -Name 'DirectXUserGlobalSettings' -ErrorAction SilentlyContinue).DirectXUserGlobalSettings
$vrLines += ("  DWM MPO / TDR      : OverlayTestMode={0} | DisableOverlays={1} | TdrDelay={2} | HwSchMode={3}" -f $(if($dwmReg){$dwmReg.OverlayTestMode}else{''}), $(if($gfxDrv){$gfxDrv.DisableOverlays}else{''}), $(if($gfxDrv){$gfxDrv.TdrDelay}else{''}), $(if($gfxDrv){$gfxDrv.HwSchMode}else{''}))
if ($dxGlob) { $vrLines += ("  DX Global Prefs    : " + $dxGlob) }
if ($script:bcPerfDiag) { $vrLines += ("  BC-160 Perf Knobs  : " + $script:bcPerfDiag) }
$hkcuDvr = Get-ItemProperty 'HKCU:\SOFTWARE\AMD\DVR' -ErrorAction SilentlyContinue
if ($hkcuDvr) {
  $vrLines += ("  ReLive HKCU\\DVR    : DvrEnabled={0} | DesktopRec={1} | Encoder={2} | AVC={3} | HEVC={4}" -f $hkcuDvr.DvrEnabled, $hkcuDvr.DesktopRecordingEnabled, $hkcuDvr.FileEncoderType, $hkcuDvr.AvcEfcSupport, $hkcuDvr.HevcEfcSupport)
}
foreach ($vk in @('HKLM:\SOFTWARE\Khronos\Vulkan\Drivers','HKLM:\SOFTWARE\WOW6432Node\Khronos\Vulkan\Drivers')) {
  if (Test-Path $vk) {
    $vals = (Get-ItemProperty $vk).PSObject.Properties | Where-Object { $_.Name -notlike 'PS*' } | ForEach-Object { "$($_.Name)=$($_.Value)" }
    $vrLines += ("  {0} : {1}" -f ($vk -replace 'HKLM:\\','HKLM\'), ($vals -join '; '))
  } else {
    $vrLines += ("  {0} : (missing)" -f ($vk -replace 'HKLM:\\','HKLM\'))
  }
}
$oxr = Get-ItemProperty 'HKLM:\SOFTWARE\Khronos\OpenXR\1' -ErrorAction SilentlyContinue
$vrLines += ("  OpenXR ActiveRT    : " + $(if ($oxr -and $oxr.ActiveRuntime) { $oxr.ActiveRuntime } else { 'Not set' }))
$vrProcs = @(Get-Process -Name 'vrmonitor','vrserver','vrcompositor','VirtualDesktop.Streamer' -ErrorAction SilentlyContinue | ForEach-Object { "$($_.ProcessName)($($_.Id))" })
$vrLines += ("  Running VR Procs   : " + $(if ($vrProcs.Count -gt 0) { $vrProcs -join ', ' } else { 'None' }))
$ramTotGb = [math]::Round(($cs.TotalPhysicalMemory / 1GB), 1)
$ramSpd = ($ram | Select-Object -ExpandProperty ConfiguredClockSpeed -Unique) -join '/'
$pfMb = 0
try { foreach ($pfu in @(Get-CimInstance Win32_PageFileUsage -ErrorAction SilentlyContinue)) { if ($pfu.AllocatedBaseSize) { $pfMb += [int]$pfu.AllocatedBaseSize } } } catch {}
$fwType = if ($secureBoot -match 'True|False') { 'UEFI' } elseif ($secureBoot -match 'Access was denied|privilege') { 'Unknown (needs Admin)' } else { 'Legacy BIOS' }
$hbVal = (Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Power' -Name 'HiberbootEnabled' -ErrorAction SilentlyContinue).HiberbootEnabled
$cFreeGb = 0
try { $cFreeGb = [math]::Round((Get-PSDrive -Name C -ErrorAction SilentlyContinue).Free / 1GB, 1) } catch {}
if ($pfMb -le 0) { Add-Flag 'CRITICAL' 'Windows Pagefile is disabled (0 MB) — heavy DX12 games on 8 GB VRAM can crash with DXGI_ERROR_DEVICE_REMOVED.' }
elseif ($pfMb -lt 8192) { Add-Flag 'WARN' "Windows Pagefile is small (${pfMb} MB) — 8–16 GB recommended for heavy DX12 games (RE Engine / UE5 / Cyberpunk)." }
if ($hbVal -eq 1) { Add-Flag 'WARN' 'Windows Fast Startup (HiberbootEnabled=1) is ON — may skip SMC reset on BC-160 (100% fan or Code 43 on cold boot).' }

# ==============================================================================
# Build TXT Report
# ==============================================================================
Add-Line '================================================================================'
Add-Line '  AMD BC-160 / Navi 12 SYSTEM DIAGNOSTIC REPORT (AI & Support Friendly)'
Add-Line ("  Generated : {0:yyyy-MM-dd HH:mm:ss zzz} | Elevated Admin: {1}" -f (Get-Date), $isAdmin)
Add-Line ("  Driver    : BC-160 Native WHQL 26.12.1 v4.2.4 (Active KMD $detectedKernelTag + Adrenalin 26.12.1)")
Add-Line '  AI Context: BC-160 (DEV_7360) uses unmodified Microsoft WHQL 26.12.1 (32.0.21045.35002, service amduw23g-206915-0f6fb46c)'
Add-Line '              with post-install amdgcf.dat (7360:C7 + MetroHash64). Mini-DP fix: KMD_EnableDceVmSupport=1.'
Add-Line ("  amdgcf.dat: " + $gcfInfo)
Add-Line '================================================================================'

Add-Sec '0. AUTOMATIC RED FLAGS & QUICK DIAGNOSIS'
if ($flags.Count -eq 0) {
  Add-Line '  [OK] No obvious automated red flags detected.'
} else {
  foreach ($f in ($flags | Select-Object -Unique)) { Add-Line ("  " + $f) }
}

Add-Sec '1. OS, HARDWARE & BOOT SECURITY'
Add-Line ("  OS Name         : {0} ({1})" -f $os.Caption, $cvReg.DisplayVersion)
Add-Line ("  Build / UBR     : {0}.{1} | Arch: {2} | Locale: {3}" -f $os.BuildNumber, $cvReg.UBR, $os.OSArchitecture, (Get-UICulture).Name)
Add-Line ("  Install / Boot  : Installed={0:yyyy-MM-dd} | LastBoot={1:yyyy-MM-dd HH:mm}" -f $os.InstallDate, $os.LastBootUpTime)
Add-Line ("  CPU             : {0} ({1}C/{2}T)" -f $cpu.Name.Trim(), $cpu.NumberOfCores, $cpu.NumberOfLogicalProcessors)
Add-Line ("  Motherboard     : {0} {1}" -f $board.Manufacturer, $board.Product)
Add-Line ("  BIOS            : {0} ({1})" -f $bios.SMBIOSBIOSVersion, $bios.ReleaseDate)
Add-Line ("  RAM / Pagefile  : {0} GB (Clock: {1} MHz) | Pagefile={2} MB (Auto={3}) | Free C:={4} GB" -f $ramTotGb, $ramSpd, $pfMb, $cs.AutomaticManagedPagefile, $cFreeGb)
Add-Line ("  Firmware / Boot : {0} | Secure Boot={1} | FastStartup(Hiberboot)={2} | HVCI={3}" -f $fwType, $secureBoot, $hbVal, $hvci)
Add-Line ("  kernel32.dll    : ver={0} | Signature={1} | {2}" -f $k32Ver, $k32Sig, $appInitDlls)
if ($bcdLines.Count -gt 0) {
  Add-Line '  bcdedit flags   :'
  foreach ($bl in $bcdLines) { Add-Line ("    " + $bl) }
}

Add-Sec '2. GPUs, PCIe LINK, ABOVE 4G BAR & MONITORS'
foreach ($g in $pnpGpu) {
  $pnpProps = @()
  try {
    foreach ($pk in @('DEVPKEY_PciDevice_CurrentLinkWidth','DEVPKEY_PciDevice_CurrentLinkSpeed','DEVPKEY_PciDevice_MaxLinkWidth','DEVPKEY_PciDevice_MaxLinkSpeed','DEVPKEY_Device_DriverVersion','DEVPKEY_Device_DriverDate','DEVPKEY_Device_DriverInfPath','DEVPKEY_Device_DriverInfSection')) {
      $pv = (Get-PnpDeviceProperty -InstanceId $g.DeviceID -KeyName $pk -ErrorAction SilentlyContinue).Data
      if ($null -ne $pv) { $pnpProps += ("{0}={1}" -f ($pk -replace '^DEVPKEY_(Pci)?Device_',''), $pv) }
    }
  } catch {}
  Add-Line ("  PnP GPU : {0} | Class={1} | ErrCode={2} | Status={3}" -f $g.Name, $g.PNPClass, $g.ConfigManagerErrorCode, $g.Status)
  Add-Line ("    ID    : {0}" -f $g.DeviceID)
  if ($pnpProps.Count -gt 0) { Add-Line ("    Props : " + ($pnpProps -join ' | ')) }
}
foreach ($v in $vids) {
  Add-Line ("  VideoCtrl: {0} | DrvVer={1} | Mode={2}x{3}@{4}Hz | Status={5}" -f $v.Name, $v.DriverVersion, $v.CurrentHorizontalResolution, $v.CurrentVerticalResolution, $v.CurrentRefreshRate, $v.Status)
}
Add-Line ("  DEV_7360 Memory BARs : " + $(if ($memRes.Count -gt 0) { $memRes -join '; ' } else { 'N/A' }))
Add-Line ("  Monitors             : " + $(if ($monitors.Count -gt 0) { $monitors -join '; ' } else { 'None / Not reported' }))

Add-Sec '3. DISPLAY REGISTRY, SERVICES & POWER SETTINGS'
foreach ($ra in $regAdapters) {
  $p = $ra.Props
  if (-not ($p.MatchingDeviceId -match 'ven_1002|ven_10de|ven_8086' -or $p.DriverDesc)) { continue }
  Add-Line ("  [{0}] {1} | MatchID={2}" -f $ra.Index, $p.DriverDesc, $p.MatchingDeviceId)
  Add-Line ("    DriverVer={0} | Inf={1} | SwVer={2} | Release={3}" -f $p.DriverVersion, $p.InfPath, $p.RadeonSoftwareVersion, $p.ReleaseVersion)
  Add-Line ("    Edition={0} | RSEdition={1} | WattmanNA={2} | WirelessLimit1080={3}" -f $p.Edition, $p.RadeonSoftwareEdition, $p.wattman_ui_component_na, $p.KMD_DalWirelessLimit1080p)
  Add-Line ("    ULPS={0} | DisableWorkstation={1} | Overdrive={2} | DVRSupport={3} | ReLiveHGLD={4}" -f $p.EnableUlps, $p.DisableWorkstation, $p.KMD_SoftwareOverdriveSupport, $p.KMD_DVRSupport, $p.EnableReLiveOnHGLD)
  Add-Line ("    DceVm={0} | BackingStore={1} | BACO={2}/{3} | GfxOff={4} | GfxCGPG={5} | KMD_Tdr={6}" -f $p.KMD_EnableDceVmSupport, $p.KMD_BackingStoreMgrEnabled, $p.PP_EnableBACOSupportFeature, $p.PP_UserBACOEnable, $p.PP_GfxOffControl, $p.DisableGfxCGPowerGating, $p.KMD_TdrDelayInSeconds)
  Add-Line ("    Hybrid={0} | LocalDisp={1} | CrossGpu={2} | MultiAdp={3} | PXScheme={4} | PXLoad={5}" -f $p.KMD_HybridGraphicsSupport, $p.KMD_HybridGraphicsLocalDisplaySupport, $p.KMD_EnableCrossGpuDisplaySupport, $p.KMD_EnableMultiadapter, $p.PXScheme, $p.PowerXpressLoad)
  if ($p.PP_PhmSoftPowerPlayTable) {
    $sbArr = [byte[]]$p.PP_PhmSoftPowerPlayTable
    $spptExtra = ''
    if ($sbArr.Length -ge 0x484) {
      $pLim = [BitConverter]::ToUInt16($sbArr, 0x1EE)
      $mV   = [int]([BitConverter]::ToUInt16($sbArr, 0x24E) / 4)
      $fAcL = [BitConverter]::ToUInt16($sbArr, 0x478)
      $fAcT = [BitConverter]::ToUInt16($sbArr, 0x47A)
      $fMax = [BitConverter]::ToUInt16($sbArr, 0x47C)
      $fTmp = [BitConverter]::ToUInt16($sbArr, 0x47E)
      $spptExtra = " | Limit=${pLim}W MaxV=${mV}mV FanAcoustic=${fAcL}/${fAcT}RPM FanMax=${fMax}RPM TargetT=${fTmp}C"
    }
    Add-Line ("    MorePowerTool SPPT : Present ({0} bytes{1})" -f $sbArr.Length, $spptExtra)
  }
  $umdSub = Join-Path $ra.Path 'UMD'
  if (Test-Path -LiteralPath $umdSub) {
    $fsrOv = (Get-ItemProperty -LiteralPath $umdSub -Name 'FsrOverride' -ErrorAction SilentlyContinue).FsrOverride
    if ($null -ne $fsrOv) { Add-Line ("    UMD\FsrOverride      : " + (($fsrOv | ForEach-Object { '{0:X2}' -f $_ }) -join ' ')) }
  }
  foreach ($propName in @('UserModeDriverName','UserModeDriverNameWow','VulkanDriverName','VulkanImplicitLayers','OpenGLDriverName','OpenGLVendorName')) {
    $val = $p.$propName
    if ($null -eq $val) { continue }
    $items = @($val) | Select-Object -Unique
    Add-Line ("    {0}:" -f $propName)
    foreach ($it in $items) {
      $resolved = $it
      if ($it -like '*.json' -and (Test-Path -LiteralPath $it)) {
        try {
          $j = Get-Content -LiteralPath $it -Raw | ConvertFrom-Json
          $resolved = "$it -> $($j.ICD.library_path)"
          $dllPath = $j.ICD.library_path
        } catch { $dllPath = '' }
      } else { $dllPath = $it }
      if ($dllPath -and (Test-Path -LiteralPath $dllPath)) {
        $fi = Get-Item -LiteralPath $dllPath
        $sg = if ($fi.Length -lt 25MB -or $dllPath -match 'amdxc64\.dll$|amdxcffx64\.dll$') { (Get-AuthenticodeSignature -LiteralPath $dllPath).Status } else { 'Skipped>25MB' }
        Add-Line ("      $resolved [ver=$($fi.VersionInfo.FileVersion), sig=$sg]")
      } else {
        Add-Line ("      $resolved")
      }
    }
  }
}

Add-Line '  --- Services (Hybrid / PX / ImagePath) ---'
foreach ($sn in $svcNames) {
  $sp = $svcInfo[$sn]
  if (-not $sp) { continue }
  Add-Line ("  {0}: Image={1} | DceVm={2} BackStore={3} BACO={4} Hybrid={5} Local={6} Cross={7} Multi={8} Tdr={9}" -f
    $sn, $sp.ImagePath, $sp.KMD_EnableDceVmSupport, $sp.KMD_BackingStoreMgrEnabled, $sp.PP_EnableBACOSupportFeature,
    $sp.KMD_HybridGraphicsSupport, $sp.KMD_HybridGraphicsLocalDisplaySupport, $sp.KMD_EnableCrossGpuDisplaySupport, $sp.KMD_EnableMultiadapter, $sp.KMD_TdrDelayInSeconds)
}
if ($gfxDrv) {
  Add-Line ("  GraphicsDrivers: HwSchMode={0} | OverlayTestMode={1} | TdrDelay={2}" -f $gfxDrv.HwSchMode, $gfxDrv.OverlayTestMode, $gfxDrv.TdrDelay)
}
if ($gpuPrefs) {
  $prefProps = $gpuPrefs.PSObject.Properties | Where-Object { $_.Name -notmatch '^PS' }
  if ($prefProps) {
    Add-Line '  Windows Per-App GPU Preferences (UserGpuPreferences):'
    foreach ($pp in $prefProps | Select-Object -First 30) { Add-Line ("    $($pp.Name) = $($pp.Value)") }
  }
}
if ($pcieAspmSummary) {
  Add-Line ("  Power Plan PCIe Link State Power Management: " + $pcieAspmSummary)
}

Add-Sec '4. KERNEL, ADL/ADLX, CUSTOM UMD, ANTIVIRUS, ANTI-CHEAT & PNPUTIL'
if ($kmdInfo) {
  Add-Line ("  Active KMD: {0} | ver={1} | size={2} | date={3:yyyy-MM-dd} | sig={4}" -f $kmdInfo.Path, $kmdInfo.Ver, $kmdInfo.Size, $kmdInfo.Date, $kmdInfo.Sig)
}
Add-Line '  ADL/ADLX System DLLs:'
foreach ($al in $adlList) { Add-Line ("    " + $al) }

if (Test-Path -LiteralPath $CustomRoot) {
  Add-Line ("  Files under ${CustomRoot} (excluding Updates/ & .old_*):")
  Get-ChildItem -LiteralPath $CustomRoot -Recurse -File -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -notmatch '\\Updates\\|\.old_' } |
    Select-Object -First 60 | ForEach-Object {
      $sig = if ($_.Extension -in '.dll','.exe' -and $_.Length -lt 25MB) { (Get-AuthenticodeSignature -LiteralPath $_.FullName).Status } elseif ($_.Extension -in '.dll','.exe') { 'Large-Skip' } else { 'N/A' }
      Add-Line ("    {0} | ver={1} | size={2} | sig={3}" -f $_.FullName, $_.VersionInfo.FileVersion, $_.Length, $sig)
    }
}

$cn = Get-ItemProperty 'HKLM:\SOFTWARE\AMD\CN' -ErrorAction SilentlyContinue
if ($cn) {
  Add-Line ("  AMD\CN HKLM: dvr_ui_na={0} | dvr_rt_na={1} | EnableReLiveOnHGLD={2} | ShowRSOverlay={3} | MlsrOverride={4} | ForceDelagNext={5}" -f $cn.dvr_ui_component_na, $cn.dvr_runtime_component_na, $cn.EnableReLiveOnHGLD, $cn.ShowRSOverlay, $cn.MlsrSupportOverride, $cn.forceDelagNextSupport)
}
$eeuSvc = Get-Service -Name 'AMD External Events Utility' -ErrorAction SilentlyContinue
if ($eeuSvc) { Add-Line ("  AMD External Events Utility: Status={0} | StartType={1}" -f $eeuSvc.Status, $eeuSvc.StartType) }
$amdProcs = @(Get-Process -Name 'RadeonSoftware','AMDRSServ','AMDRSSrcExt','AMDOW','amddow','cncmd','BC160_FSR4_Auto','BC160_FSR4_Tray','FanControl','MSIAfterburner' -ErrorAction SilentlyContinue | ForEach-Object { "$($_.ProcessName)(PID=$($_.Id))" })
Add-Line ("  Running GPU/Tray Procs : " + $(if ($amdProcs.Count -gt 0) { $amdProcs -join ', ' } else { 'None' }))
Add-Line ("  Antivirus (SecCenter2) : " + $(if ($avList.Count -gt 0) { $avList -join '; ' } else { 'Defender / N/A' }))
Add-Line ("  Anti-Cheat Services    : " + $(if ($acServices.Count -gt 0) { ($acServices | Where-Object { $_ }) -join '; ' } else { 'None found' }))

Add-Line '  --- Installed Display Driver Store Packages (pnputil) ---'
if ($pnpDrivers) {
  foreach ($pl in ($pnpDrivers -split "\r?\n")) { Add-Line ("  " + $pl) }
}

Add-Sec '5. LIVE API PROBES (DX12 / VULKAN / OPENGL)'
foreach ($al in $apiLines) { Add-Line ("  " + $al) }

Add-Sec '6. EVENT LOGS (LAST 7 DAYS), SETUPAPI & CRASH DUMPS'
Add-Line '  --- System Log (Display/GPU/TDR/WHEA/Kernel-Power) ---'
if ($sysEvents.Count -eq 0) { Add-Line '  (None found)' } else { foreach ($se in $sysEvents) { Add-Line ("  " + $se) } }

Add-Line '  --- Application Log (App Crashes / AMD / Anti-Cheat) ---'
if ($appEvents.Count -eq 0) { Add-Line '  (None found)' } else { foreach ($ae in $appEvents) { Add-Line ("  " + $ae) } }

Add-Line '  --- Latest SetupAPI AMD GPU Install Block ---'
if ($setupTail.Count -eq 0) { Add-Line '  (No recent AMD PCI\VEN_1002 entries in last 2500 lines)' } else { foreach ($st in $setupTail) { Add-Line ("  " + $st) } }

Add-Line '  --- Minidumps / CrashDumps ---'
if ($dumps.Count -eq 0) { Add-Line '  (None found)' } else { foreach ($dm in $dumps) { Add-Line ("  " + $dm) } }


Add-Sec '7. OVERDRIVE 8 TUNING & CNEXT BRIDGE'
foreach ($tl in $tuningLines) { Add-Line $tl }

Add-Sec '8. VR, RELIVE & ENCODER STACK'
foreach ($vl in $vrLines) { Add-Line $vl }
$utf8Bom = New-Object System.Text.UTF8Encoding($true)
[System.IO.File]::WriteAllText($OutPath, $sb.ToString(), $utf8Bom)

Write-Host ''
Write-Host "$($L.Done) $OutPath" -ForegroundColor Green
Write-Host $L.Hint -ForegroundColor Cyan
if ($flags.Count -gt 0) {
  Write-Host ''
  foreach ($f in ($flags | Select-Object -Unique)) {
    $col = if ($f -match '^\[CRITICAL\]') { 'Red' } elseif ($f -match '^\[WARN\]') { 'Yellow' } else { 'Gray' }
    Write-Host ("  " + $f) -ForegroundColor $col
  }
}
Write-Host ''
if (-not $Silent -and -not $PSBoundParameters.ContainsKey('OutPath')) {
  $open = Read-Host $L.OpenAsk
  if ($open -notmatch '^[nN]') {
    Start-Process 'notepad.exe' -ArgumentList "`"$OutPath`""
  }
}
