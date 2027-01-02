#Requires -RunAsAdministrator
<#
  AMD BC-160 Official Native WHQL 26.12.1 All-in-One Installer v4.1 + FSR 4.1.2 — by @Ex1zeQuat

  100% OFFICIAL MICROSOFT WHQL KERNELS (ZERO .sys patches, ZERO INF edits, ZERO self-signed certs!):
    1) WHQL 26.12.1 (32.0.21045.35002, WDDM 3.2, u0206915.inf, service amduw23g-206915-0f6fb46c) -> PRIMARY!
       - Native 26.12.1 KMD + Native 26.12.1 UMD (DX12 SM 6.8 + Vulkan 1.4 + OpenGL 4.6) in ONE package!
       - Mini-DP BC-160 (DP 1.4, up to 4K@120Hz / 8K@60Hz DSC, ZERO white screen via KMD_EnableDceVmSupport=1 + amdgcf.dat 7360:C7!)
       - AM5 Ryzen 7000 (164E) / Ryzen 9000 (13C0) native support + isolated service name (no conflict!)
       - Headless BC-160 + Intel / NVIDIA / discrete rigs
    2) WHQL 22.10.3 (31.0.12029.4013, WDDM 3.1, U0385333.inf) -> Fallback for AM4 Vega iGPU
       (Ryzen 2200G/3200G/3400G/4600G/5600G/5700G) & Polaris RX 400/500 when installing iGPU driver too!
#>
param(
  [ValidateSet('', 'ru', 'en')]
  [string]$Lang = '',
  [switch]$Fsr4Menu,
  [string]$GuiAction = '',
  [string]$KernelChoice = '',
  [string]$InstallIgpuChoice = '',
  [string]$SpptChoice = '',
  [string]$EnableUmdChoice = 'yes',
  [string]$EnableOd8Choice = 'yes',
  [string]$InstallMptChoice = 'yes',
  [string]$Fsr4Choice = 'navi12',
  [switch]$ForceReinstallKmd,
  [switch]$CleanInstall
)

$ErrorActionPreference = 'Continue'
try { & "$env:SystemRoot\System32\chcp.com" 65001 > $null } catch {}
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
[Console]::InputEncoding  = [System.Text.Encoding]::UTF8

$CustomRoot    = 'C:\AMD_UMD_Custom'
$SelfDataDir   = $PSScriptRoot
$SelfPackRoot  = Split-Path $SelfDataDir -Parent
$DataDir       = $SelfDataDir
$PackRoot      = $SelfPackRoot
if ((-not (Test-Path -LiteralPath (Join-Path $SelfDataDir 'KMD_26.12.1'))) -and (-not (Test-Path -LiteralPath (Join-Path $SelfDataDir 'KMD_26.11.2'))) -and (-not (Test-Path -LiteralPath (Join-Path $SelfDataDir 'KMD_24.5.1_WDDM31')))) {
  $verFile = Join-Path $CustomRoot 'installed_version.json'
  if (Test-Path -LiteralPath $verFile) {
    try {
      $vo = Get-Content -LiteralPath $verFile -Raw -Encoding UTF8 | ConvertFrom-Json
      if ($vo.install_dir -and (Test-Path -LiteralPath (Join-Path $vo.install_dir 'Data'))) {
        $PackRoot = $vo.install_dir
        $DataDir  = Join-Path $PackRoot 'Data'
      }
    } catch {}
  }
}
$Kmd26112Dir  = Join-Path $DataDir 'KMD_26.12.1\WT6A_INF'
$Kmd22103Dir  = Join-Path $DataDir 'KMD_22.10.3_WDDM31\WT6A_INF'
$UmdSrcDir    = if (Test-Path -LiteralPath (Join-Path $Kmd26112Dir 'B026884\amdxc64.dll')) { Join-Path $Kmd26112Dir 'B026884' } else { Join-Path $DataDir 'UMD_26.12.1' }
$AdrenalinDir = Join-Path $DataDir 'Adrenalin_26.12.1'
$Adl26Dir     = Join-Path $AdrenalinDir 'ADL_26.12.1'
$AdlLegDir    = Join-Path $AdrenalinDir 'ADL_Legacy_Signed'
$Od8SrcDir    = Join-Path $AdrenalinDir 'OD8_Bridge'
# Hotfix-updatable components ALWAYS prefer the running script folder ($SelfDataDir/$SelfPackRoot) before falling back to $DataDir/$PackRoot
$Fsr4SrcDir   = if (Test-Path -LiteralPath (Join-Path $SelfDataDir 'FSR4_Lite\BC160_FSR4_Auto.exe')) { Join-Path $SelfDataDir 'FSR4_Lite' } else { Join-Path $DataDir 'FSR4_Lite' }
$UpdaterSrc   = if (Test-Path -LiteralPath (Join-Path $SelfDataDir 'Updater\BC160_Updater.exe')) { Join-Path $SelfDataDir 'Updater\BC160_Updater.exe' } elseif (Test-Path -LiteralPath (Join-Path $SelfPackRoot 'BC160_Updater.exe')) { Join-Path $SelfPackRoot 'BC160_Updater.exe' } else { Join-Path $DataDir 'Updater\BC160_Updater.exe' }
$AudioToolBat = if (Test-Path -LiteralPath (Join-Path $SelfPackRoot 'Tools\BC160-Audio-Unlocker\Install_BC160_Audio_UEFI.bat')) { Join-Path $SelfPackRoot 'Tools\BC160-Audio-Unlocker\Install_BC160_Audio_UEFI.bat' } else { Join-Path $PackRoot 'Tools\BC160-Audio-Unlocker\Install_BC160_Audio_UEFI.bat' }
if (-not (Test-Path -LiteralPath $AudioToolBat)) {
  $AudioToolBat = Join-Path $CustomRoot 'Tools\BC160-Audio-Unlocker\Install_BC160_Audio_UEFI.bat'
}
$MptSrcExe    = if (Test-Path -LiteralPath (Join-Path $SelfPackRoot 'Tools\MorePowerTool\MorePowerTool_BC160.exe')) { Join-Path $SelfPackRoot 'Tools\MorePowerTool\MorePowerTool_BC160.exe' } else { Join-Path $PackRoot 'Tools\MorePowerTool\MorePowerTool_BC160.exe' }
if (-not (Test-Path -LiteralPath $MptSrcExe)) {
  $MptSrcExe = Join-Path $CustomRoot 'Tools\MorePowerTool\MorePowerTool_BC160.exe'
}
$DiagScr      = if (Test-Path -LiteralPath (Join-Path $SelfDataDir 'Collect_BC160_Diagnostics.ps1')) { Join-Path $SelfDataDir 'Collect_BC160_Diagnostics.ps1' } else { Join-Path $DataDir 'Collect_BC160_Diagnostics.ps1' }
if (-not (Test-Path -LiteralPath $DiagScr)) {
  $DiagScr = Join-Path $CustomRoot 'Collect_BC160_Diagnostics.ps1'
}

$TargetUmdDir  = Join-Path $CustomRoot '26.12.1'
$BackupDir     = Join-Path $CustomRoot 'Backup_WHQL_Stock'
$Fsr4BackupDir = Join-Path $CustomRoot 'Backup_FSR4'
$Fsr4AssetsDir = Join-Path $CustomRoot 'FSR4_Assets'
$ClassReg      = 'HKLM:\SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}'
$PnpExe        = if (Test-Path "$env:SystemRoot\Sysnative\pnputil.exe") { "$env:SystemRoot\Sysnative\pnputil.exe" } else { "$env:SystemRoot\System32\pnputil.exe" }

$SwVersion    = '26.12.1'
$RelVersion   = '25.10.45.35-261204a-206915C-AMD-Software-Adrenalin-Edition'

# Exact verified byte patterns for Adrenalin 26.12.1 (amdxc64 / amdxcffx64 2.4.0.4541)
$PatXcFsr4       = [byte[]]@(0x8D,0x41,0xDC,0x83,0xF8,0x03,0x76,0x0F,0x83,0xF9,0x29,0x74,0x0A,0xC7,0x87,0x54,0x2B,0x00,0x00,0x00,0x00,0x00,0x00)
$PatXcFsr4Patch  = [byte[]]@(0x8D,0x41,0xDC,0x83,0xF8,0x03,0xEB,0x0F,0x83,0xF9,0x29,0x74,0x0A,0xC7,0x87,0x54,0x2B,0x00,0x00,0x00,0x00,0x00,0x00)
$PatFfxLite412   = [byte[]]@(0x32,0xC9,0x81,0xFA,0x90,0x00,0x00,0x00,0x75,0xE0,0xFF,0xC8,0x83,0xF8,0x7E,0x77,0xD9)
$PatFfxLitePatch = [byte[]]@(0x32,0xC9,0x81,0xFA,0x8F,0x00,0x00,0x00,0x75,0xE0,0xFF,0xC8,0x83,0xF8,0x7E,0x77,0xD9)
$PatFfxFull412   = [byte[]]@(0x81,0x7C,0x24,0x34,0x8F,0x00,0x00,0x00,0x75,0x10,0x8B,0x4C,0x24,0x30,0x83,0xC1,0xD8,0x83,0xF9,0x27,0x77,0x04)
$PatFfxFullPatch = [byte[]]@(0x81,0x7C,0x24,0x34,0x8F,0x00,0x00,0x00,0x75,0x10,0x8B,0x4C,0x24,0x30,0x83,0xC1,0xD8,0x83,0xF9,0x27,0x90,0x90)

# GPUs natively supported inside WHQL 26.12.1 (u0206915.inf): AM5 Ryzen 7000/9000 + Rembrandt/Mendocino + RDNA 1/2
$Native26Am5Ids = @('164E','13C0','1681','1506')
$Native26GpuIds = @('164E','13C0','1681','1506','7310','7312','731F','7340','7341','7347','73A2','73A3','73A5','73AF','73BF','73DF','73E0','73E1','73E3','73EF','73FF','7421','7422','7423','7424','743F')
# Secondary AMD GPUs that get their own official Microsoft Update Catalog WHQL driver side-by-side:
$Am5Rdna3Ids    = @('15BF','15C8','1900','1901','150E','1114')
$Am5Ids         = @('164E','13C0','1681','1506','15BF','15C8','1900','1901','150E','1114')
$Am4VegaIds     = @('15D8','15DD','15E7','1636','1638','164C','694C','694E','694F','164D')
$PolarisIds     = @('67DF','67FF','699F','6FDF','67EF')

$RidCerts = @(
  @{ Store='Root';             Thumb='3D84F9A29F697E4DEAA847EAF1AEFDEFCFEC8DD0'; Name='Radeon.ID Root CA' },
  @{ Store='Root';             Thumb='26CA9F104A75E74E29C0720645AA2C8E4185A3B1'; Name='Radeon.ID 3rdParty CA' },
  @{ Store='TrustedPublisher'; Thumb='A5046A07BB9879D51EACB629A3C8481E3AFC4DE5'; Name='Publisher www.amd-id.com' }
)

$KernelDefs = @{
  '26.12.1' = [PSCustomObject]@{
    Id       = '26.12.1'
    Label    = 'WHQL 26.12.1 (32.0.21045.35002, Native WDDM 3.2 — Mini-DP DP 1.4 + AM5 + Intel/NV + MS Catalog GPU2)'
    Ver      = '32.0.21045.35002'
    InfName  = 'u0206915.inf'
    InfDir   = $Kmd26112Dir
    BinSub   = 'B026884'
    SvcName  = 'amduw23g-206915-0f6fb46c'
    IsAm5    = $true
    NeedsGcf = $true
  }
}

$script:UiLang = if ($Lang) { $Lang } else { 'ru' }

function T([string]$Ru, [string]$En) {
  if ($script:UiLang -eq 'en') { return $En }
  return $Ru
}

function Select-Language {
  if ($Lang -in @('ru','en')) { $script:UiLang = $Lang; return }
  Clear-Host
  Write-Host '===============================================================================' -ForegroundColor Cyan
  Write-Host '  AMD BC-160 Official Native WHQL 26.12.1 All-in-One v4.1 — Language / Язык' -ForegroundColor Cyan
  Write-Host '===============================================================================' -ForegroundColor Cyan
  Write-Host '  [1] Русский (Enter)' -ForegroundColor Green
  Write-Host '  [2] English' -ForegroundColor Yellow
  Write-Host '===============================================================================' -ForegroundColor Cyan
  $ans = (Read-Host 'Select / Выбор [1-2]').Trim()
  $script:UiLang = if ($ans -eq '2') { 'en' } else { 'ru' }
}

function Pause-Key {
  Write-Host ''
  Read-Host (T 'Нажмите Enter для продолжения...' 'Press Enter to continue...') | Out-Null
}

function Get-DesktopPath {
  $d = [Environment]::GetFolderPath('Desktop')
  if ($d -and (Test-Path -LiteralPath $d)) { return $d }
  return $PackRoot
}

function Get-KernelInfPath($kdef) {
  if (-not $kdef -or -not (Test-Path -LiteralPath $kdef.InfDir)) { return $null }
  $exact = Join-Path $kdef.InfDir $kdef.InfName
  if (Test-Path -LiteralPath $exact) { return $exact }
  $any = Get-ChildItem -LiteralPath $kdef.InfDir -Filter 'u0*.inf' -File -ErrorAction SilentlyContinue | Select-Object -First 1
  if ($any) { return $any.FullName }
  return $null
}

function Get-Bc160ClassIndex {
  try {
    $pnp = Get-PnpDevice -PresentOnly -ErrorAction SilentlyContinue | Where-Object { $_.InstanceId -match 'VEN_1002&DEV_7360' } | Select-Object -First 1
    if (-not $pnp) {
      $pnp = Get-PnpDevice -ErrorAction Stop | Where-Object { $_.InstanceId -match 'VEN_1002&DEV_7360' } | Select-Object -First 1
    }
    if ($pnp) {
      $drvProp = Get-PnpDeviceProperty -InstanceId $pnp.InstanceId -KeyName 'DEVPKEY_Device_Driver' -ErrorAction SilentlyContinue
      if ($drvProp -and $drvProp.Data -match '4d36e968-e325-11ce-bfc1-08002be10318\}?\\(\d{4})$') {
        $idx = $Matches[1]
        if (Test-Path -LiteralPath (Join-Path $ClassReg $idx)) { return $idx }
      }
    }
  } catch {}
  try {
    $enumHits = Get-ChildItem 'HKLM:\SYSTEM\CurrentControlSet\Enum\PCI' -ErrorAction SilentlyContinue |
      Where-Object { $_.PSChildName -match 'VEN_1002&DEV_7360' }
    foreach ($eh in $enumHits) {
      foreach ($inst in (Get-ChildItem -LiteralPath $eh.PSPath -ErrorAction SilentlyContinue)) {
        $drv = (Get-ItemProperty -LiteralPath $inst.PSPath -Name 'Driver' -ErrorAction SilentlyContinue).Driver
        if ($drv -and $drv -match '4d36e968-e325-11ce-bfc1-08002be10318\}?\\(\d{4})$') {
          $idx = $Matches[1]
          if (Test-Path -LiteralPath (Join-Path $ClassReg $idx)) { return $idx }
        }
      }
    }
  } catch {}
  return ''
}

function Get-AmdAdapters {
  $bcIdx = Get-Bc160ClassIndex
  $list = @()
  Get-ChildItem -LiteralPath $ClassReg -ErrorAction SilentlyContinue |
    Where-Object { $_.PSChildName -match '^\d{4}$' } | ForEach-Object {
      $p = Get-ItemProperty -LiteralPath $_.PSPath -ErrorAction SilentlyContinue
      if ($p.MatchingDeviceId -match 'ven_1002' -or $p.ProviderName -match 'Advanced Micro Devices') {
        $u64 = @($p.UserModeDriverName)
        $isBc = ($bcIdx -and $_.PSChildName -eq $bcIdx) -or ($p.MatchingDeviceId -match '7360')
        $list += [PSCustomObject]@{
          Index       = $_.PSChildName
          PSPath      = $_.PSPath
          Desc        = $p.DriverDesc
          DeviceId    = $p.MatchingDeviceId
          DriverVer   = $p.DriverVersion
          InfPath     = $p.InfPath
          Provider    = $p.ProviderName
          IsBc160     = $isBc
          HasUmd      = ($u64.Count -ge 4)
          Dx12Path    = if ($u64.Count -ge 4) { [string]$u64[3] } else { '' }
        }
      }
    }
  return $list
}

function Find-Bc160Adapter {
  $all = @(Get-AmdAdapters)
  $bc = $all | Where-Object { $_.IsBc160 } | Select-Object -First 1
  if ($bc) { return $bc }
  $bc = $all | Where-Object { $_.DeviceId -match '7360' } | Select-Object -First 1
  if ($bc) { return $bc }
  return ($all | Select-Object -First 1)
}

function Get-DetectedAmdGpus {
  $list = @()
  try {
    $devs = @(Get-CimInstance Win32_PnPEntity -ErrorAction SilentlyContinue | Where-Object { $_.DeviceID -match 'PCI\\VEN_1002&DEV_([0-9A-F]{4})' })
    foreach ($d in $devs) {
      $pnpCls = [string]$d.PNPClass
      $devName = [string]$d.Name
      if ($pnpCls -in @('Display', '') -or ($pnpCls -notin @('MEDIA','AudioEndpoint','USB','System','HIDClass','SecurityDevices','Net','Sensor') -and $devName -match 'Display|Video|Radeon|VGA|BC-160|5600|Graphics')) {
        if ($d.DeviceID -match 'DEV_([0-9A-F]{4})') {
          $hwIds = @()
          if ($d.HardwareID) { $hwIds = @($d.HardwareID | Where-Object { $_ }) }
          $list += [PSCustomObject]@{
            DevId       = $Matches[1].ToUpper()
            InstanceId  = [string]$d.PNPDeviceID
            Name        = $devName
            HardwareIds = $hwIds
          }
        }
      }
    }
  } catch {}
  return $list
}

function Get-DetectedAmdPciIds {
  return @((Get-DetectedAmdGpus | ForEach-Object { $_.DevId }) | Sort-Object -Unique)
}

function Get-AmdApuInfo {
  $gpus = @(Get-DetectedAmdGpus | Where-Object { $_.DevId -ne '7360' })
  if ($gpus.Count -eq 0) {
    return [PSCustomObject]@{ Kind = 'None'; DevId = ''; InstanceId = ''; Name = ''; IsNative26 = $false; HardwareIds = @() }
  }
  $pick = $gpus | Select-Object -First 1
  $d = $pick.DevId
  $kind = 'LEGACY_AMD'
  $isNat = ($d -in $Native26GpuIds)
  if ($d -in $Native26Am5Ids) { $kind = 'AM5' }
  elseif ($d -in $Am5Rdna3Ids) { $kind = 'AM5_RDNA3' }
  elseif ($d -in $Am4VegaIds)  { $kind = 'AM4_VEGA' }
  elseif ($d -in $PolarisIds)  { $kind = 'POLARIS' }
  elseif ($isNat)              { $kind = 'RDNA12' }
  return [PSCustomObject]@{
    Kind        = $kind
    DevId       = $d
    InstanceId  = $pick.InstanceId
    Name        = $pick.Name
    IsNative26  = $isNat
    HardwareIds = @($pick.HardwareIds)
  }
}

function Get-DpAudioStatus {
  try {
    $aud = Get-PnpDevice -ErrorAction SilentlyContinue | Where-Object { $_.InstanceId -match 'VEN_1002&DEV_AB38' } | Select-Object -First 1
    if ($aud) {
      return (T "ВКЛ (1002:AB38, Status=$($aud.Status))" "ON (1002:AB38, Status=$($aud.Status))")
    }
  } catch {}
  return (T 'Скрыт заводом (откройте пункт [7] для разлока звука Mini-DP!)' 'Hidden by VBIOS (use Option [7] to unlock Mini-DP Audio!)')
}

function Ensure-DceVmMiniDpFix([string]$SvcName = '', [bool]$DirectDpMode = $true, [bool]$HasAmdIgpu = $false, [switch]$PreBind) {
  $hasLegacyNv = Test-HasLegacyNvidia
  $wantDceVm = ($DirectDpMode -or $hasLegacyNv)
  $svcs = @('amduw23g-206915-0f6fb46c', 'amduw23g-206089-9b4af6e9', 'amduw23g', 'amdwddmg')
  if ($SvcName -and ($SvcName -notin $svcs)) { $svcs += $SvcName }
  foreach ($sn in $svcs) {
    $sp = "HKLM:\SYSTEM\CurrentControlSet\Services\$sn"
    if ($sn -eq 'amduw23g-206915-0f6fb46c') {
      if (-not (Test-Path -LiteralPath $sp)) { try { New-Item -Path $sp -Force | Out-Null } catch {} }
      if (Test-Path -LiteralPath $sp) {
        Set-ItemProperty -LiteralPath $sp -Name 'PP_EnableBACOSupportFeature' -Type DWord -Value 0  -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $sp -Name 'PP_UserBACOEnable'           -Type DWord -Value 0  -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $sp -Name 'KMD_TdrDelayInSeconds'       -Type DWord -Value 10 -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $sp -Name 'KMD_BackingStoreMgrEnabled' -Type DWord -Value 0 -ErrorAction SilentlyContinue
        if ($wantDceVm -and (-not $HasAmdIgpu)) {
          Set-ItemProperty -LiteralPath $sp -Name 'KMD_EnableDceVmSupport'     -Type DWord -Value 1 -ErrorAction SilentlyContinue
        } else {
          Remove-ItemProperty -LiteralPath $sp -Name 'KMD_EnableDceVmSupport'  -ErrorAction SilentlyContinue
        }
      }
    } elseif ($wantDceVm -and (-not $HasAmdIgpu) -and ($sn -ne 'amduw23g-206089-9b4af6e9')) {
      if (Test-Path -LiteralPath $sp) {
        Set-ItemProperty -LiteralPath $sp -Name 'KMD_EnableDceVmSupport' -Type DWord -Value 1 -ErrorAction SilentlyContinue
      }
    } else {
      if (Test-Path -LiteralPath $sp) {
        Remove-ItemProperty -LiteralPath $sp -Name 'KMD_EnableDceVmSupport' -ErrorAction SilentlyContinue
      }
    }
  }
  $bc = Find-Bc160Adapter
  foreach ($adItem in @(Get-AmdAdapters)) {
    if (-not $adItem -or -not (Test-Path -LiteralPath $adItem.PSPath)) { continue }
    if ($adItem.IsBc160 -or ($bc -and $adItem.Index -eq $bc.Index)) {
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'PP_EnableBACOSupportFeature' -Type DWord -Value 0  -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'PP_UserBACOEnable'           -Type DWord -Value 0  -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_TdrDelayInSeconds'       -Type DWord -Value 10 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_BackingStoreMgrEnabled' -Type DWord -Value 0 -ErrorAction SilentlyContinue
      if ($wantDceVm) {
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableDceVmSupport'     -Type DWord -Value 1 -ErrorAction SilentlyContinue
      } else {
        Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableDceVmSupport'  -ErrorAction SilentlyContinue
      }
      Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'DalDCELogFilePath' -ErrorAction SilentlyContinue
    } else {
      Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableDceVmSupport' -ErrorAction SilentlyContinue
    }
  }
}

function Get-DisplayTopology {
  $parents = @()
  try {
    $mons = @(Get-PnpDevice -Class Monitor -Status OK -ErrorAction Stop)
    foreach ($m in $mons) {
      $pProp = Get-PnpDeviceProperty -InstanceId $m.InstanceId -KeyName 'DEVPKEY_Device_Parent' -ErrorAction SilentlyContinue
      if ($pProp -and $pProp.Data) { $parents += [string]$pProp.Data }
    }
  } catch {
    try {
      $wMons = @(Get-CimInstance Win32_PnPEntity -Filter "PNPClass='Monitor' AND Status='OK'" -ErrorAction SilentlyContinue)
      foreach ($wm in $wMons) {
        $r = Invoke-CimMethod -InputObject $wm -MethodName GetDeviceProperties -Arguments @{ devicePropertyKeys = @('DEVPKEY_Device_Parent') } -ErrorAction SilentlyContinue
        if ($r -and $r.deviceProperties -and $r.deviceProperties[0].Data) { $parents += [string]$r.deviceProperties[0].Data }
      }
    } catch {}
  }
  $parents = @($parents | Where-Object { $_ } | Sort-Object -Unique)

  $onBc160 = $false
  $onAm5 = $false
  $onAm4 = $false
  $onPolaris = $false
  $onNonAmd = $false
  $labels = @()

  foreach ($par in $parents) {
    if ($par -match 'VEN_1002&DEV_([0-9A-F]{4})') {
      $dev = $Matches[1].ToUpper()
      if ($dev -eq '7360') {
        $onBc160 = $true
        $labels += 'BC-160 Mini-DP (DEV_7360)'
      } elseif ($dev -in $Am5Ids) {
        $onAm5 = $true
        $labels += "AMD AM5 iGPU (DEV_$dev)"
      } elseif ($dev -in $Am4VegaIds) {
        $onAm4 = $true
        $labels += "AMD AM4 Vega APU (DEV_$dev)"
      } elseif ($dev -in $PolarisIds) {
        $onPolaris = $true
        $labels += "AMD Polaris RX 400/500 (DEV_$dev)"
      } else {
        $labels += "AMD GPU (DEV_$dev)"
      }
    } elseif ($par -match 'VEN_8086&DEV_([0-9A-F]{4})') {
      $onNonAmd = $true
      $labels += "Intel iGPU (DEV_$($Matches[1].ToUpper()))"
    } elseif ($par -match 'VEN_10DE&DEV_([0-9A-F]{4})') {
      $onNonAmd = $true
      $labels += "NVIDIA GPU (DEV_$($Matches[1].ToUpper()))"
    } else {
      $labels += $par
    }
  }

  $hasOtherNonAmdGpu = $false
  try {
    $otherVids = @(Get-CimInstance Win32_PnPEntity -Filter "PNPClass='Display'" -ErrorAction SilentlyContinue | Where-Object { $_.DeviceID -match 'VEN_(8086|10DE)' -and $_.Status -eq 'OK' })
    if ($otherVids.Count -gt 0) { $hasOtherNonAmdGpu = $true }
  } catch {}

  return [PSCustomObject]@{
    Parents           = $parents
    Labels            = @($labels | Sort-Object -Unique)
    OnBc160           = $onBc160
    OnAm5             = $onAm5
    OnAm4             = $onAm4
    OnPolaris         = $onPolaris
    OnNonAmd          = $onNonAmd
    HasOtherNonAmdGpu = $hasOtherNonAmdGpu
  }
}

function Resolve-AutoKernel([switch]$ForceManual) {
  $disp = Get-DisplayTopology
  $apu  = Get-AmdApuInfo

  Write-Host ''
  Write-Host (T '[Оборудование]' '[Hardware]') -ForegroundColor Cyan
  if ($disp.Labels.Count -gt 0) {
    Write-Host (T ("  Монитор : " + ($disp.Labels -join ', ')) ("  Display : " + ($disp.Labels -join ', '))) -ForegroundColor White
  }
  if ($apu.Kind -ne 'None') {
    Write-Host (T ("  GPU 2   : AMD {0} (DEV_{1})" -f $apu.Kind, $apu.DevId) ("  GPU 2   : AMD {0} (DEV_{1})" -f $apu.Kind, $apu.DevId)) -ForegroundColor White
  }

  $autoId = '26.12.1'
  $directDp = ($disp.OnBc160 -or ((-not $disp.OnAm5) -and (-not $disp.OnAm4) -and (-not $disp.OnPolaris) -and (-not $disp.OnNonAmd) -and (-not $disp.HasOtherNonAmdGpu) -and $apu.Kind -eq 'None'))

  if ($apu.Kind -ne 'None' -and (-not $apu.IsNative26)) {
    $directDp = [bool]$disp.OnBc160
    $reasonRu = "WHQL 26.12.1 (BC-160) + Microsoft Catalog (DEV_$($apu.DevId))"
    $reasonEn = "WHQL 26.12.1 (BC-160) + Microsoft Catalog (DEV_$($apu.DevId))"
  } elseif ($disp.OnBc160) {
    $directDp = $true
    $reasonRu = 'WHQL 26.12.1 (Mini-DP)'
    $reasonEn = 'WHQL 26.12.1 (Mini-DP)'
  } elseif ($disp.OnAm5 -or ($apu.Kind -eq 'AM5' -and (-not $disp.OnNonAmd))) {
    $directDp = $false
    $reasonRu = "WHQL 26.12.1 (BC-160 + AM5 DEV_$($apu.DevId))"
    $reasonEn = "WHQL 26.12.1 (BC-160 + AM5 DEV_$($apu.DevId))"
  } else {
    $reasonRu = 'WHQL 26.12.1 (32.0.21045.35002)'
    $reasonEn = 'WHQL 26.12.1 (32.0.21045.35002)'
  }

  $installIgpu = $false
  if ($InstallIgpuChoice) {
    $installIgpu = ($InstallIgpuChoice -match '^(yes|true|1|y)$')
  } elseif ($apu.Kind -ne 'None') {
    $srcHintRu = if ($apu.IsNative26) { 'из пакета WHQL 26.12.1' } else { 'из Microsoft Catalog' }
    $srcHintEn = if ($apu.IsNative26) { 'from bundled WHQL 26.12.1' } else { 'from Microsoft Catalog' }
    if ($disp.OnBc160) {
      $igAns = (Read-Host (T "  Установить драйвер на вторую AMD DEV_$($apu.DevId) ($srcHintRu)? [y/N]" "  Install driver for secondary AMD DEV_$($apu.DevId) ($srcHintEn)? [y/N]")).Trim()
      $installIgpu = ($igAns -match '^[yYдД]')
    } else {
      $igAns = (Read-Host (T "  Установить драйвер на вторую AMD DEV_$($apu.DevId) ($srcHintRu)? [Y/n]" "  Install driver for secondary AMD DEV_$($apu.DevId) ($srcHintEn)? [Y/n]")).Trim()
      $installIgpu = ($igAns -notmatch '^[nNнН]')
    }
  }

  Write-Host (T ("  Драйвер : $reasonRu") ("  Driver  : $reasonEn")) -ForegroundColor Green
  $chosenId = '26.12.1'

  return [PSCustomObject]@{
    Kdef         = $KernelDefs[$chosenId]
    DirectDpMode = $directDp
    InstallIgpu  = $installIgpu
    Topology     = $disp
    ApuInfo      = $apu
  }
}

function Get-CurrentUmdMode($bc) {
  if (-not $bc -or -not $bc.HasUmd) { return 'N/A' }
  if ($bc.Dx12Path -match 'AMD_UMD_Custom\\26\.(12\.1|11\.2)') {
    if (Test-Path -LiteralPath $bc.Dx12Path) {
      $st = (Get-AuthenticodeSignature -LiteralPath $bc.Dx12Path -ErrorAction SilentlyContinue).Status
      return "UMD $SwVersion Custom (Sig=$st)"
    }
    return "UMD $SwVersion (missing file!)"
  }
  if ($bc.DriverVer -eq '32.0.21045.35002') {
    return (T "Нативный WHQL 26.12.1 (DX12 SM 6.8 + Vulkan 1.4 + OpenGL 4.6)" "Native WHQL 26.12.1 (DX12 SM 6.8 + Vulkan 1.4 + OpenGL 4.6)")
  }
  if ($bc.DriverVer -like '32.0.21045.*') {
    return (T "Нативный WHQL 26.11.2 (DX12 SM 6.8 + Vulkan 1.4 + OpenGL 4.6)" "Native WHQL 26.11.2 (DX12 SM 6.8 + Vulkan 1.4 + OpenGL 4.6)")
  }
  return (T "Сток WHQL $($bc.DriverVer)" "Stock WHQL $($bc.DriverVer)")
}

function Get-Od8BridgeStatus {
  $cnAdl = 'C:\Program Files\AMD\CNext\CNext\atiadlxx.dll'
  if (Test-Path -LiteralPath $cnAdl) {
    return (T 'ВКЛ (CNext OD8 Tuning Bridge активен)' 'ON (CNext OD8 Tuning Bridge active)')
  }
  return (T 'ВЫКЛ (чистый нативный ADL)' 'OFF (pure native ADL)')
}

function Ensure-WhqlSetupApiType {
  if ('Bc160WhqlBind' -as [type]) { return }
  Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
using System.Text;
using FILETIME = System.Runtime.InteropServices.ComTypes.FILETIME;

public static class Bc160WhqlBind {
    const uint DIGCF_PRESENT             = 0x00000002;
    const uint DIGCF_ALLCLASSES          = 0x00000004;
    const uint SPDIT_CLASSDRIVER         = 0x00000001;
    const uint SPDIT_COMPATDRIVER        = 0x00000002;
    const uint SPDRP_DEVICEDESC          = 0x00000000;
    const uint SPDRP_HARDWAREID          = 0x00000001;
    const uint SPDRP_FRIENDLYNAME        = 0x0000000C;
    const uint DI_NEEDREBOOT             = 0x00000100;
    const uint DI_ENUMSINGLEINF          = 0x00010000;
    const uint DI_FLAGSEX_ALLOWEXCLUDED  = 0x00000800;
    const uint DIIRFLAG_FORCE_INF        = 0x00000002;

    [DllImport("advapi32.dll")]
    static extern int RegFlushKey(IntPtr hKey);

    public static void FlushHklm() {
        try { RegFlushKey(new IntPtr(unchecked((int)0x80000002))); } catch {}
    }

    [StructLayout(LayoutKind.Sequential)]
    struct SP_DEVINFO_DATA {
        public uint cbSize;
        public Guid ClassGuid;
        public uint DevInst;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct SP_DEVINSTALL_PARAMS_W {
        public uint cbSize;
        public uint Flags;
        public uint FlagsEx;
        public IntPtr hwndParent;
        public IntPtr InstallMsgHandler;
        public IntPtr InstallMsgHandlerContext;
        public IntPtr FileQueue;
        public UIntPtr ClassInstallReserved;
        public uint Reserved;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string DriverPath;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct SP_DRVINFO_DATA_W {
        public uint cbSize;
        public uint DriverType;
        public UIntPtr Reserved;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Description;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string MfgName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string ProviderName;
        public FILETIME DriverDate;
        public ulong DriverVersion;
    }

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr SetupDiGetClassDevs(IntPtr ClassGuid, string Enumerator, IntPtr hwndParent, uint Flags);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr SetupDiCreateDeviceInfoList(ref Guid ClassGuid, IntPtr hwndParent);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SetupDiOpenDeviceInfo(IntPtr DeviceInfoSet, string DeviceInstanceId, IntPtr hwndParent, uint OpenFlags, ref SP_DEVINFO_DATA DeviceInfoData);

    [DllImport("setupapi.dll", SetLastError = true)]
    static extern bool SetupDiEnumDeviceInfo(IntPtr DeviceInfoSet, uint MemberIndex, ref SP_DEVINFO_DATA DeviceInfoData);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SetupDiGetDeviceRegistryProperty(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, uint Property, out uint PropertyRegDataType, byte[] PropertyBuffer, uint PropertyBufferSize, out uint RequiredSize);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SetupDiSetDeviceRegistryProperty(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, uint Property, byte[] PropertyBuffer, uint PropertyBufferSize);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SetupDiGetDeviceInstanceId(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, StringBuilder DeviceInstanceId, uint DeviceInstanceIdSize, out uint RequiredSize);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SetupDiGetDeviceInstallParams(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, ref SP_DEVINSTALL_PARAMS_W DeviceInstallParams);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SetupDiSetDeviceInstallParams(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, ref SP_DEVINSTALL_PARAMS_W DeviceInstallParams);

    [DllImport("setupapi.dll", SetLastError = true)]
    static extern bool SetupDiBuildDriverInfoList(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, uint DriverType);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SetupDiEnumDriverInfo(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, uint DriverType, uint MemberIndex, ref SP_DRVINFO_DATA_W DriverInfoData);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SetupDiSetSelectedDriver(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, ref SP_DRVINFO_DATA_W DriverInfoData);

    [DllImport("setupapi.dll", SetLastError = true)]
    static extern bool SetupDiDestroyDriverInfoList(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, uint DriverType);

    [DllImport("setupapi.dll", SetLastError = true)]
    static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

    [DllImport("newdev.dll", SetLastError = true)]
    static extern bool DiInstallDevice(IntPtr hwndParent, IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, ref SP_DRVINFO_DATA_W DriverInfoData, uint Flags, out bool NeedReboot);

    public static string LastBoundDesc = "";
    public static string LastInstanceId = "";

    public static string FindBc160InstanceId() {
        IntPtr hAll = SetupDiGetClassDevs(IntPtr.Zero, "PCI", IntPtr.Zero, DIGCF_ALLCLASSES | DIGCF_PRESENT);
        if (hAll == new IntPtr(-1)) return null;
        try {
            var dev = new SP_DEVINFO_DATA();
            dev.cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINFO_DATA));
            for (uint i = 0; SetupDiEnumDeviceInfo(hAll, i, ref dev); i++) {
                byte[] buf = new byte[2048];
                uint regType, req;
                if (!SetupDiGetDeviceRegistryProperty(hAll, ref dev, SPDRP_HARDWAREID, out regType, buf, (uint)buf.Length, out req)) continue;
                string hwid = Encoding.Unicode.GetString(buf, 0, (int)Math.Min(req, (uint)buf.Length));
                if (hwid.IndexOf("VEN_1002", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (hwid.IndexOf("DEV_7360", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var sb = new StringBuilder(512);
                uint instReq;
                if (SetupDiGetDeviceInstanceId(hAll, ref dev, sb, (uint)sb.Capacity, out instReq)) {
                    return sb.ToString();
                }
            }
            return null;
        } finally {
            SetupDiDestroyDeviceInfoList(hAll);
        }
    }

    public static int SetBc160FriendlyName(string friendlyName) {
        IntPtr hAll = SetupDiGetClassDevs(IntPtr.Zero, "PCI", IntPtr.Zero, DIGCF_ALLCLASSES | DIGCF_PRESENT);
        if (hAll == new IntPtr(-1)) return -1;
        int updated = 0;
        try {
            var dev = new SP_DEVINFO_DATA();
            dev.cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINFO_DATA));
            byte[] nameBytes = Encoding.Unicode.GetBytes(friendlyName + "\0");
            for (uint i = 0; SetupDiEnumDeviceInfo(hAll, i, ref dev); i++) {
                byte[] buf = new byte[2048];
                uint regType, req;
                if (!SetupDiGetDeviceRegistryProperty(hAll, ref dev, SPDRP_HARDWAREID, out regType, buf, (uint)buf.Length, out req)) continue;
                string hwid = Encoding.Unicode.GetString(buf, 0, (int)Math.Min(req, (uint)buf.Length));
                if (hwid.IndexOf("VEN_1002", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (hwid.IndexOf("DEV_7360", StringComparison.OrdinalIgnoreCase) < 0) continue;
                bool ok1 = SetupDiSetDeviceRegistryProperty(hAll, ref dev, SPDRP_FRIENDLYNAME, nameBytes, (uint)nameBytes.Length);
                bool ok2 = SetupDiSetDeviceRegistryProperty(hAll, ref dev, SPDRP_DEVICEDESC, nameBytes, (uint)nameBytes.Length);
                if (ok1 || ok2) {
                    updated++;
                }
            }
            return updated;
        } finally {
            SetupDiDestroyDeviceInfoList(hAll);
        }
    }

    public static int InstallUntouchedWhql(string infFullPath, string[] preferredDescs, out bool needReboot) {
        needReboot = false;
        LastBoundDesc = "";
        LastInstanceId = "";

        string instId = FindBc160InstanceId();
        if (string.IsNullOrEmpty(instId)) return -1;
        LastInstanceId = instId;

        Guid dispGuid = new Guid("4d36e968-e325-11ce-bfc1-08002be10318");
        IntPtr hSet = SetupDiCreateDeviceInfoList(ref dispGuid, IntPtr.Zero);
        if (hSet == new IntPtr(-1)) return Marshal.GetLastWin32Error();
        try {
            var dev = new SP_DEVINFO_DATA();
            dev.cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINFO_DATA));
            if (!SetupDiOpenDeviceInfo(hSet, instId, IntPtr.Zero, 0, ref dev))
                return Marshal.GetLastWin32Error();

            var dip = new SP_DEVINSTALL_PARAMS_W();
            dip.cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINSTALL_PARAMS_W));
            if (!SetupDiGetDeviceInstallParams(hSet, ref dev, ref dip))
                return Marshal.GetLastWin32Error();

            // DI_NEEDREBOOT defers device hot-start until after [3/5]-[5/5] write BackStore=0, EnableUlps=0, BACO=0, SPPT & Adrenalin
            dip.Flags |= DI_ENUMSINGLEINF | DI_NEEDREBOOT;
            dip.FlagsEx |= DI_FLAGSEX_ALLOWEXCLUDED;
            dip.DriverPath = infFullPath;
            if (!SetupDiSetDeviceInstallParams(hSet, ref dev, ref dip))
                return Marshal.GetLastWin32Error();

            if (!SetupDiBuildDriverInfoList(hSet, ref dev, SPDIT_CLASSDRIVER))
                return Marshal.GetLastWin32Error();

            try {
                var drv = new SP_DRVINFO_DATA_W();
                drv.cbSize = (uint)Marshal.SizeOf(typeof(SP_DRVINFO_DATA_W));
                int bestRank = int.MaxValue;
                bool found = false;
                var bestDrv = new SP_DRVINFO_DATA_W();

                for (uint d = 0; SetupDiEnumDriverInfo(hSet, ref dev, SPDIT_CLASSDRIVER, d, ref drv); d++) {
                    for (int r = 0; r < preferredDescs.Length; r++) {
                        if (string.Equals(drv.Description, preferredDescs[r], StringComparison.OrdinalIgnoreCase)) {
                            if (r < bestRank) {
                                bestRank = r;
                                bestDrv = drv;
                                found = true;
                            }
                            break;
                        }
                    }
                }
                if (!found) return -2;

                LastBoundDesc = bestDrv.Description;
                if (!SetupDiSetSelectedDriver(hSet, ref dev, ref bestDrv))
                    return Marshal.GetLastWin32Error();
                if (!DiInstallDevice(IntPtr.Zero, hSet, ref dev, ref bestDrv, DIIRFLAG_FORCE_INF, out needReboot))
                    return Marshal.GetLastWin32Error();
                return 0;
            } finally {
                SetupDiDestroyDriverInfoList(hSet, ref dev, SPDIT_CLASSDRIVER);
            }
        } finally {
            SetupDiDestroyDeviceInfoList(hSet);
        }
    }

    public static int InstallCompatibleWhqlByInstance(string infFullPath, string targetInstanceId, out bool needReboot) {
        needReboot = false;
        LastBoundDesc = "";
        LastInstanceId = targetInstanceId ?? "";
        if (string.IsNullOrEmpty(targetInstanceId)) return -1;

        Guid dispGuid = new Guid("4d36e968-e325-11ce-bfc1-08002be10318");
        IntPtr hSet = SetupDiCreateDeviceInfoList(ref dispGuid, IntPtr.Zero);
        if (hSet == new IntPtr(-1)) return Marshal.GetLastWin32Error();
        try {
            var dev = new SP_DEVINFO_DATA();
            dev.cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINFO_DATA));
            if (!SetupDiOpenDeviceInfo(hSet, targetInstanceId, IntPtr.Zero, 0, ref dev))
                return Marshal.GetLastWin32Error();

            var dip = new SP_DEVINSTALL_PARAMS_W();
            dip.cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINSTALL_PARAMS_W));
            if (!SetupDiGetDeviceInstallParams(hSet, ref dev, ref dip))
                return Marshal.GetLastWin32Error();

            // DI_NEEDREBOOT defers device hot-start until after [3/5]-[5/5] write BackStore=0, EnableUlps=0, BACO=0, SPPT & Adrenalin
            dip.Flags |= DI_ENUMSINGLEINF | DI_NEEDREBOOT;
            dip.FlagsEx |= DI_FLAGSEX_ALLOWEXCLUDED;
            dip.DriverPath = infFullPath;
            if (!SetupDiSetDeviceInstallParams(hSet, ref dev, ref dip))
                return Marshal.GetLastWin32Error();

            if (!SetupDiBuildDriverInfoList(hSet, ref dev, SPDIT_COMPATDRIVER))
                return Marshal.GetLastWin32Error();

            try {
                var drv = new SP_DRVINFO_DATA_W();
                drv.cbSize = (uint)Marshal.SizeOf(typeof(SP_DRVINFO_DATA_W));
                if (!SetupDiEnumDriverInfo(hSet, ref dev, SPDIT_COMPATDRIVER, 0, ref drv))
                    return -2;
                LastBoundDesc = drv.Description;
                if (!SetupDiSetSelectedDriver(hSet, ref dev, ref drv))
                    return Marshal.GetLastWin32Error();
                if (!DiInstallDevice(IntPtr.Zero, hSet, ref dev, ref drv, DIIRFLAG_FORCE_INF, out needReboot))
                    return Marshal.GetLastWin32Error();
                return 0;
            } finally {
                SetupDiDestroyDriverInfoList(hSet, ref dev, SPDIT_COMPATDRIVER);
            }
        } finally {
            SetupDiDestroyDeviceInfoList(hSet);
        }
    }
}
"@
}

function Get-NormalizedPciHwIds([string]$DevId, [string[]]$HardwareIds = @(), [string]$InstanceId = '') {
  $set = New-Object System.Collections.Generic.List[string]
  foreach ($raw in @($HardwareIds)) {
    if (-not $raw) { continue }
    $s = ([string]$raw).Trim().ToLower()
    if ($s -match '^pci\\ven_1002&dev_[0-9a-f]{4}' -and (-not $set.Contains($s))) { $set.Add($s) }
  }
  if ($InstanceId) {
    $parts = ($InstanceId -split '\\')
    if ($parts.Count -ge 2) {
      $full = ('pci\' + $parts[1]).ToLower()
      if ($full -match '^pci\\ven_1002&dev_[0-9a-f]{4}') {
        if (-not $set.Contains($full)) { $set.Add($full) }
        $noRev = ($full -replace '&rev_[0-9a-f]{2}$', '')
        if ($noRev -ne $full -and (-not $set.Contains($noRev))) { $set.Add($noRev) }
        if ($full -match '(pci\\ven_1002&dev_[0-9a-f]{4}).*(&rev_[0-9a-f]{2})') {
          $devRev = $Matches[1] + $Matches[2]
          if (-not $set.Contains($devRev)) { $set.Add($devRev) }
        }
      }
    }
  }
  if ($DevId) {
    $base = ('pci\ven_1002&dev_' + $DevId.ToLower())
    if (-not $set.Contains($base)) { $set.Add($base) }
  }
  return @($set.ToArray())
}

function Resolve-MsCatalogDriverCab([string]$DevId, [string[]]$HardwareIds = @(), [string]$InstanceId = '') {
  [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
  $isWin11 = ([Environment]::OSVersion.Version.Build -ge 22000)

  # Collect real PnP Hardware IDs (SUBSYS+REV, SUBSYS, DEV+REV, DEV) so we NEVER pick an OEM-SUBSYS-locked laptop CAB for a desktop GPU!
  $liveHw = @($HardwareIds)
  if ($liveHw.Count -eq 0 -and $InstanceId) {
    try {
      $hp = (Get-PnpDeviceProperty -InstanceId $InstanceId -KeyName 'DEVPKEY_Device_HardwareIds' -ErrorAction SilentlyContinue).Data
      if ($hp) { $liveHw = @($hp) }
    } catch {}
  }
  $hwLower = @(Get-NormalizedPciHwIds -DevId $DevId -HardwareIds $liveHw -InstanceId $InstanceId)
  if ($hwLower.Count -eq 0) { return $null }

  # Build query order:
  # 1) Unquoted exact OEM SUBSYS (only if vendor != 1002 so HP/Dell/Lenovo laptops can get OEM-specific newest WHQL)
  # 2) Quoted exact "PCI\VEN_1002&DEV_XXXX&REV_ZZ" (surfaces generic desktop WHQL like 31.0.12027.9001 / 32.0.12033.1030 / 32.0.21030.2001!)
  # 3) Quoted "PCI\VEN_1002&DEV_XXXX" (R7/R9/HD7000 generic WHQL like 27.20.1034.6)
  # 4) Unquoted PCI\VEN_1002&DEV_XXXX fallback
  $queryObjs = New-Object System.Collections.Generic.List[object]
  $seenQ = @{}
  foreach ($h in $hwLower) {
    if ($h -match 'subsys_[0-9a-f]{4}([0-9a-f]{4})' -and $Matches[1] -ne '1002') {
      $uq = $h.ToUpper()
      if (-not $seenQ.ContainsKey($uq)) { $seenQ[$uq] = $true; $queryObjs.Add([PSCustomObject]@{ Q=$uq; IsOem=$true }) }
    }
  }
  foreach ($h in $hwLower) {
    if ($h -notmatch 'subsys_' -and $h -match 'rev_') {
      $qq = '"' + $h.ToUpper() + '"'
      if (-not $seenQ.ContainsKey($qq)) { $seenQ[$qq] = $true; $queryObjs.Add([PSCustomObject]@{ Q=$qq; IsOem=$false }) }
    }
  }
  $qBase = '"PCI\VEN_1002&DEV_' + $DevId.ToUpper() + '"'
  if (-not $seenQ.ContainsKey($qBase)) { $seenQ[$qBase] = $true; $queryObjs.Add([PSCustomObject]@{ Q=$qBase; IsOem=$false }) }
  $uBase = 'PCI\VEN_1002&DEV_' + $DevId.ToUpper()
  if (-not $seenQ.ContainsKey($uBase)) { $seenQ[$uBase] = $true; $queryObjs.Add([PSCustomObject]@{ Q=$uBase; IsOem=$false }) }

  $verified = @()
  $checkedGids = @{}

  foreach ($qObj in $queryObjs) {
    $qStr = $qObj.Q
    $q = [Uri]::EscapeDataString($qStr)
    $searchUrl = "https://www.catalog.update.microsoft.com/Search.aspx?q=$q"
    try {
      $resp = Invoke-WebRequest -Uri $searchUrl -UseBasicParsing -TimeoutSec 25 -Headers @{ 'User-Agent' = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64)' }
    } catch { continue }
    $rows = [regex]::Matches($resp.Content, '<tr[^>]+id="([0-9a-f-]{36})_R\d+"[\s\S]*?</tr>', 'IgnoreCase')
    if ($rows.Count -eq 0) { continue }

    $batch = @()
    foreach ($rw in $rows) {
      $gid = $rw.Groups[1].Value
      if ($checkedGids.ContainsKey($gid)) { continue }
      $txt = ($rw.Value -replace '<[^>]+>', ' | ' -replace '&amp;', '&' -replace '\s+', ' ').Trim()
      if ($txt -notmatch 'Advanced Micro Devices') { continue }
      if ($txt -notmatch 'Display|Drivers \(Video\)') { continue }
      if ($txt -match 'Audio|Chipset|SMBus|PSP|USB|GPIO|I2C|\bPCI\s+(Root|Bus|Bridge|Device)|Crash Defender|SoftwareComponent|\bExtension\b') { continue }
      $verStr = '0.0.0.0'
      if ($txt -match '(\d+\.\d+\.\d+\.\d+)') { $verStr = $Matches[1] }
      $verObj = [version]'0.0.0.0'
      try { $verObj = [version]$verStr } catch {}
      $sizeKey = if ($txt -match '\b(\d{7,10})\b') { $Matches[1] } else { '0' }
      $osScore = 1
      if ($isWin11) {
        if ($txt -match 'Windows 11') { $osScore = 3 }
        elseif ($txt -match 'Windows - Client|Windows 10') { $osScore = 2 }
      } else {
        if ($txt -match 'Windows 10') { $osScore = 3 }
        elseif ($txt -match 'Windows - Client') { $osScore = 2 }
      }
      $batch += [PSCustomObject]@{
        Guid    = $gid
        Version = $verObj
        VerStr  = $verStr
        SizeKey = $sizeKey
        GroupId = "$verStr|$sizeKey"
        OsScore = $osScore
        Summary = $txt.Substring(0, [Math]::Min(160, $txt.Length))
      }
    }
    if ($batch.Count -eq 0) { continue }

    # Verify top distinct builds (grouped by Version+ByteSize so C0360470 vs U0360470 aren't collapsed!) BEFORE downloading!
    $toInspect = @($batch | Sort-Object -Property @{Expression={$_.Version}; Descending=$true}, @{Expression={$_.OsScore}; Descending=$true} | Group-Object GroupId | ForEach-Object { $_.Group | Select-Object -First 1 } | Select-Object -First 8)
    foreach ($cand in $toInspect) {
      $checkedGids[$cand.Guid] = $true
      try {
        $sResp = Invoke-WebRequest -Uri ("https://www.catalog.update.microsoft.com/ScopedViewInline.aspx?updateid=" + $cand.Guid) -UseBasicParsing -TimeoutSec 20 -Headers @{ 'User-Agent' = 'Mozilla/5.0' }
        $stxt = [System.Net.WebUtility]::HtmlDecode($sResp.Content)
        $pkgHw = @([regex]::Matches($stxt, 'pci\\ven_1002&dev_[0-9a-f]{4}[^\s<"]*', 'IgnoreCase') | ForEach-Object { $_.Value.ToLower() } | Sort-Object -Unique)
        $matchRank = 0
        $matchedId = ''
        foreach ($h in $hwLower) {
          if ($pkgHw -contains $h) {
            $rk = if ($h -match 'subsys_' -and $h -match 'rev_') { 4 } elseif ($h -match 'subsys_') { 3 } elseif ($h -match 'rev_') { 2 } else { 1 }
            if ($rk -gt $matchRank) { $matchRank = $rk; $matchedId = $h }
          }
        }
        if ($matchRank -gt 0) {
          $verified += [PSCustomObject]@{
            Guid      = $cand.Guid
            Version   = $cand.Version
            VerStr    = $cand.VerStr
            OsScore   = $cand.OsScore
            MatchRank = $matchRank
            MatchedId = $matchedId
            Summary   = $cand.Summary
          }
        }
      } catch {}
    }
    # Do NOT break after OEM-only query before checking quoted generic DEV+REV (so Sapphire/MSI RX 580 gets 31.0.12027.9001 instead of older 30.0.13023.4001!)
    if ((-not $qObj.IsOem) -and $verified.Count -gt 0) { break }
  }

  if ($verified.Count -eq 0) { return $null }
  $best = $verified | Sort-Object -Property @{Expression={$_.Version}; Descending=$true}, @{Expression={$_.MatchRank}; Descending=$true}, @{Expression={$_.OsScore}; Descending=$true} | Select-Object -First 1
  $postBody = "updateIDs=" + [Uri]::EscapeDataString("[{`"size`":0,`"languages`":`"`",`"uidInfo`":`"$($best.Guid)`",`"updateID`":`"$($best.Guid)`"}]")
  $dResp = Invoke-WebRequest -Uri 'https://www.catalog.update.microsoft.com/DownloadDialog.aspx' -Method Post -Body $postBody -ContentType 'application/x-www-form-urlencoded' -UseBasicParsing -TimeoutSec 25 -Headers @{ 'User-Agent' = 'Mozilla/5.0' }
  $cabHit = [regex]::Match($dResp.Content, "https?://[^'""\s<>]+\.cab", 'IgnoreCase')
  if (-not $cabHit.Success) { return $null }
  return [PSCustomObject]@{
    DevId     = $DevId
    Guid      = $best.Guid
    Version   = $best.VerStr
    CabUrl    = $cabHit.Value
    MatchedId = $best.MatchedId
    Summary   = $best.Summary
  }
}

function Select-DisplayInfFromDir([string]$DirPath, [string]$DevId, [string]$MatchedId = '') {
  $infs = @(Get-ChildItem -LiteralPath $DirPath -Recurse -Filter '*.inf' -File -ErrorAction SilentlyContinue)
  $dispInfs = @()
  foreach ($inf in $infs) {
    try {
      # Only Class=Display ({4D36E968-E325-11CE-BFC1-08002BE10318})! NEVER pick amdwddme.inf (Class=Extension) or amdocl/amdwin (Class=SoftwareComponent)!
      $hdr = (Get-Content -LiteralPath $inf.FullName -TotalCount 60 -ErrorAction SilentlyContinue) -join "`n"
      if ($hdr -match '(?im)^\s*Class\s*=\s*(Extension|SoftwareComponent)\b') { continue }
      if ($hdr -match '(?im)^\s*Class\s*=\s*Display\b' -or $hdr -match '4D36E968-E325-11CE-BFC1-08002BE10318') {
        $dispInfs += $inf
      }
    } catch {}
  }
  if ($dispInfs.Count -eq 0) { return $null }
  if ($MatchedId) {
    $patExact = [regex]::Escape($MatchedId)
    foreach ($di in $dispInfs) {
      if (Select-String -LiteralPath $di.FullName -Pattern $patExact -Quiet -ErrorAction SilentlyContinue) { return $di.FullName }
    }
  }
  if ($DevId) {
    foreach ($di in $dispInfs) {
      if (Select-String -LiteralPath $di.FullName -Pattern ("DEV_" + $DevId) -Quiet -ErrorAction SilentlyContinue) { return $di.FullName }
    }
  }
  return $dispInfs[0].FullName
}

function Install-SecondaryAmdFromMsCatalog($ApuInfo) {
  if (-not $ApuInfo -or $ApuInfo.Kind -eq 'None' -or [string]::IsNullOrEmpty($ApuInfo.DevId)) { return $false }
  Write-Host (T "`n[GPU 2] Поиск WHQL для DEV_$($ApuInfo.DevId) в Microsoft Catalog..." "`n[GPU 2] Searching WHQL for DEV_$($ApuInfo.DevId) in Microsoft Catalog...") -ForegroundColor Cyan
  $meta = $null
  try {
    $meta = Resolve-MsCatalogDriverCab -DevId $ApuInfo.DevId -HardwareIds $ApuInfo.HardwareIds -InstanceId $ApuInfo.InstanceId
  } catch {
    Write-Host (T ("  [WARN] Microsoft Catalog недоступен: " + $_.Exception.Message) ("  [WARN] Microsoft Catalog unreachable: " + $_.Exception.Message)) -ForegroundColor Yellow
    return $false
  }
  if (-not $meta) {
    Write-Host (T "  [WARN] Пакет WHQL для DEV_$($ApuInfo.DevId) не найден." "  [WARN] No WHQL package found for DEV_$($ApuInfo.DevId).") -ForegroundColor Yellow
    return $false
  }
  Write-Host (T ("  [OK] Найден WHQL {0}, загрузка..." -f $meta.Version) ("  [OK] Found WHQL {0}, downloading..." -f $meta.Version)) -ForegroundColor Green

  $tmpDir = Join-Path $CustomRoot 'TempMsCat'
  if (Test-Path -LiteralPath $tmpDir) { Remove-Item -LiteralPath $tmpDir -Recurse -Force -ErrorAction SilentlyContinue }
  $extDir = Join-Path $tmpDir 'extracted'
  New-Item -ItemType Directory -Path $extDir -Force | Out-Null
  $cabFile = Join-Path $tmpDir ("ms_whql_{0}.cab" -f $ApuInfo.DevId)

  try {
    $curlExe = "$env:SystemRoot\System32\curl.exe"
    $dlOk = $false
    if (Test-Path -LiteralPath $curlExe) {
      $pDl = Start-Process -FilePath $curlExe -ArgumentList @('-L', '-f', '--retry', '3', '-sS', '-o', "`"$cabFile`"", "`"$($meta.CabUrl)`"") -Wait -PassThru -NoNewWindow
      if ($pDl.ExitCode -eq 0 -and (Test-Path -LiteralPath $cabFile) -and (Get-Item -LiteralPath $cabFile).Length -gt 10MB) { $dlOk = $true }
    }
    if (-not $dlOk) {
      $wc = New-Object System.Net.WebClient
      $wc.Headers.Add('User-Agent', 'Mozilla/5.0 (Windows NT 10.0; Win64; x64)')
      $wc.DownloadFile($meta.CabUrl, $cabFile)
      $wc.Dispose()
    }
    $mb = [math]::Round(((Get-Item -LiteralPath $cabFile).Length / 1MB), 1)
    Write-Host (T ("  [OK] Загружено {0} МБ, распаковка..." -f $mb) ("  [OK] Downloaded {0} MB, extracting..." -f $mb)) -ForegroundColor Cyan

    $pExp = Start-Process -FilePath "$env:SystemRoot\System32\expand.exe" -ArgumentList @('-F:*', "`"$cabFile`"", "`"$extDir`"") -Wait -PassThru -NoNewWindow
    if ($pExp.ExitCode -ne 0) {
      Write-Host ("  [WARN] expand.exe: {0}" -f $pExp.ExitCode) -ForegroundColor Yellow
    }

    $targetInf = Select-DisplayInfFromDir -DirPath $extDir -DevId $ApuInfo.DevId -MatchedId $meta.MatchedId
    if (-not $targetInf) {
      Write-Host (T '  [WARN] Display INF не найден в архиве.' '  [WARN] No Display INF found in package.') -ForegroundColor Yellow
      return $false
    }

    Write-Host (T ("  Установка {0}..." -f (Split-Path $targetInf -Leaf)) ("  Installing {0}..." -f (Split-Path $targetInf -Leaf))) -ForegroundColor Cyan
    Start-Process -FilePath $PnpExe -ArgumentList @('/add-driver', "`"$targetInf`"") -Wait -PassThru -NoNewWindow | Out-Null

    Ensure-WhqlSetupApiType
    [bool]$nr2 = $false
    $rc2 = [Bc160WhqlBind]::InstallCompatibleWhqlByInstance($targetInf, $ApuInfo.InstanceId, [ref]$nr2)
    if ($rc2 -eq 0) {
      Write-Host (T ("  [OK] GPU 2: установлен WHQL {0} ({1})." -f $meta.Version, [Bc160WhqlBind]::LastBoundDesc) ("  [OK] GPU 2: installed WHQL {0} ({1})." -f $meta.Version, [Bc160WhqlBind]::LastBoundDesc)) -ForegroundColor Green
      return $true
    } else {
      Start-Process -FilePath $PnpExe -ArgumentList @('/add-driver', "`"$targetInf`"", '/install') -Wait -PassThru -NoNewWindow | Out-Null
      $chkInf = ''
      try { $chkInf = [string](Get-PnpDeviceProperty -InstanceId $ApuInfo.InstanceId -KeyName 'DEVPKEY_Device_DriverInfPath' -ErrorAction SilentlyContinue).Data } catch {}
      if ($chkInf -and $chkInf -notmatch 'display\.inf') {
        Write-Host (T ("  [OK] GPU 2: установлен WHQL ({0})." -f $chkInf) ("  [OK] GPU 2: installed WHQL ({0})." -f $chkInf)) -ForegroundColor Green
        return $true
      }
      Write-Host (T "  [WARN] GPU 2 осталась на базовом драйвере ($chkInf)." "  [WARN] GPU 2 remains on basic display driver ($chkInf).") -ForegroundColor Yellow
      return $false
    }
  } catch {
    Write-Host ("  [WARN] GPU 2: " + $_.Exception.Message) -ForegroundColor Yellow
    return $false
  } finally {
    if (Test-Path -LiteralPath $tmpDir) { Remove-Item -LiteralPath $tmpDir -Recurse -Force -ErrorAction SilentlyContinue }
  }
}

function Ensure-AmdGcfPatcherType {
  if ('Bc160AmdGcf' -as [type]) { return }
  Add-Type -TypeDefinition @"
using System;
using System.Text;
using System.Collections.Generic;

public static class Bc160AmdGcf {
    const ulong k0 = 0xD6D018F5UL;
    const ulong k1 = 0xA2AA033BUL;
    const ulong k2 = 0x62992FC1UL;
    const ulong k3 = 0x30BC5B29UL;

    static ulong RotR(ulong x, int k) { return (x >> k) | (x << (64 - k)); }

    public static ulong MetroHash64Be(byte[] buffer, ulong seed) {
        int len = buffer.Length, ptr = 0, end = len;
        ulong hash = (seed + k2) * k0;
        if (len >= 32) {
            ulong v0 = hash, v1 = hash, v2 = hash, v3 = hash;
            while (ptr <= end - 32) {
                v0 += BitConverter.ToUInt64(buffer, ptr) * k0; v0 = RotR(v0, 29) + v2; ptr += 8;
                v1 += BitConverter.ToUInt64(buffer, ptr) * k1; v1 = RotR(v1, 29) + v3; ptr += 8;
                v2 += BitConverter.ToUInt64(buffer, ptr) * k2; v2 = RotR(v2, 29) + v0; ptr += 8;
                v3 += BitConverter.ToUInt64(buffer, ptr) * k3; v3 = RotR(v3, 29) + v1; ptr += 8;
            }
            v2 ^= RotR(((v0 + v3) * k0) + v1, 37) * k1;
            v3 ^= RotR(((v1 + v2) * k1) + v0, 37) * k0;
            v0 ^= RotR(((v0 + v2) * k0) + v3, 37) * k1;
            v1 ^= RotR(((v1 + v3) * k1) + v2, 37) * k0;
            hash += v0 ^ v1;
        }
        if ((end - ptr) >= 16) {
            ulong v0 = hash + (BitConverter.ToUInt64(buffer, ptr) * k2); ptr += 8; v0 = RotR(v0, 29) * k3;
            ulong v1 = hash + (BitConverter.ToUInt64(buffer, ptr) * k2); ptr += 8; v1 = RotR(v1, 29) * k3;
            v0 ^= RotR(v0 * k0, 21) + v1;
            v1 ^= RotR(v1 * k3, 21) + v0;
            hash += v1;
        }
        if ((end - ptr) >= 8) { hash += BitConverter.ToUInt64(buffer, ptr) * k3; ptr += 8; hash ^= RotR(hash, 55) * k1; }
        if ((end - ptr) >= 4) { hash += BitConverter.ToUInt32(buffer, ptr) * k3; ptr += 4; hash ^= RotR(hash, 26) * k1; }
        if ((end - ptr) >= 2) { hash += BitConverter.ToUInt16(buffer, ptr) * k3; ptr += 2; hash ^= RotR(hash, 48) * k1; }
        if ((end - ptr) >= 1) { hash += buffer[ptr] * k3; ptr += 1; hash ^= RotR(hash, 37) * k1; }
        hash ^= RotR(hash, 28);
        hash *= k0;
        hash ^= RotR(hash, 29);
        byte[] hb = BitConverter.GetBytes(hash);
        ulong be = 0;
        for (int i = 0; i < 8; i++) be = (be << 8) | hb[i];
        return be;
    }

    public static bool VerifyBuffer(byte[] data, string releaseVersion, ushort checkDevId, byte checkRevId, out string info) {
        info = "";
        if (data == null || data.Length < 12) { info = "TooShort"; return false; }
        uint count = BitConverter.ToUInt32(data, 0);
        if (data.Length != 12 + (int)count * 3) { info = "SizeMismatch"; return false; }
        ulong stored = BitConverter.ToUInt64(data, 4);
        byte[] rv = Encoding.ASCII.GetBytes(releaseVersion);
        byte[] combined = new byte[(data.Length - 12) + rv.Length];
        Buffer.BlockCopy(data, 12, combined, 0, data.Length - 12);
        Buffer.BlockCopy(rv, 0, combined, data.Length - 12, rv.Length);
        ulong calc = MetroHash64Be(combined, 0);
        if (calc != stored) { info = string.Format("HashMismatch stored=0x{0:X16} calc=0x{1:X16}", stored, calc); return false; }
        bool found = false;
        for (int i = 0; i < (int)count; i++) {
            int off = 12 + i * 3;
            ushort raw = BitConverter.ToUInt16(data, off);
            ushort dev = (ushort)((raw - (3 * i) - 12) & 0xFFFF);
            byte rev = data[off + 2];
            if (dev == checkDevId && rev == checkRevId) { found = true; break; }
            if (dev > checkDevId) break;
        }
        info = string.Format("HashOK(0x{0:X16}) count={1} has_{2:X4}_{3:X2}={4}", calc, count, checkDevId, checkRevId, found);
        return found;
    }

    public static byte[] AddDeviceEntry(byte[] orig, string releaseVersion, ushort addDevId, byte addRevId) {
        return AddDeviceEntries(orig, releaseVersion, addDevId, new byte[] { addRevId });
    }

    public static byte[] AddDeviceEntries(byte[] orig, string releaseVersion, ushort addDevId, byte[] addRevIds) {
        uint count = BitConverter.ToUInt32(orig, 0);
        var items = new List<uint>();
        for (int i = 0; i < (int)count; i++) {
            int off = 12 + i * 3;
            ushort raw = BitConverter.ToUInt16(orig, off);
            ushort dev = (ushort)((raw - (3 * i) - 12) & 0xFFFF);
            byte rev = orig[off + 2];
            items.Add(((uint)dev << 8) | rev);
        }
        if (addRevIds != null) {
            foreach (byte r in addRevIds) {
                uint key = ((uint)addDevId << 8) | r;
                if (!items.Contains(key)) items.Add(key);
            }
        }
        items.Sort();

        int newCount = items.Count;
        byte[] body = new byte[newCount * 3];
        for (int i = 0; i < newCount; i++) {
            ushort dev = (ushort)(items[i] >> 8);
            byte rev = (byte)(items[i] & 0xFF);
            ushort raw = (ushort)((dev + (3 * i) + 12) & 0xFFFF);
            body[3 * i]     = (byte)(raw & 0xFF);
            body[3 * i + 1] = (byte)(raw >> 8);
            body[3 * i + 2] = rev;
        }
        byte[] rv = Encoding.ASCII.GetBytes(releaseVersion);
        byte[] combined = new byte[body.Length + rv.Length];
        Buffer.BlockCopy(body, 0, combined, 0, body.Length);
        Buffer.BlockCopy(rv, 0, combined, body.Length, rv.Length);
        ulong hashBe = MetroHash64Be(combined, 0);

        byte[] result = new byte[12 + body.Length];
        Buffer.BlockCopy(BitConverter.GetBytes((uint)newCount), 0, result, 0, 4);
        Buffer.BlockCopy(BitConverter.GetBytes(hashBe), 0, result, 4, 8);
        Buffer.BlockCopy(body, 0, result, 12, body.Length);
        return result;
    }
}
"@
}

function Patch-DriverStoreAmdGcf([string]$ReleaseVer = $RelVersion) {
  Ensure-AmdGcfPatcherType
  $dsRoot = "$env:SystemRoot\System32\DriverStore\FileRepository"
  $dirs = @(Get-ChildItem -LiteralPath $dsRoot -Directory -Filter 'u0206915.inf_amd64_*' -ErrorAction SilentlyContinue)
  if ($dirs.Count -eq 0) {
    Write-Host (T '  [WARN] Папка DriverStore для u0206915.inf не найдена — пропуск патча amdgcf.dat.' '  [WARN] DriverStore folder for u0206915.inf not found — skipping amdgcf.dat patch.') -ForegroundColor Yellow
    return $false
  }

  # Cover ALL known BC-160 (Navi 12 DEV_7360) PCI revisions (C0..C7, including C3 and C7!) + actual live REV_XX from PnP
  $targetRevs = New-Object System.Collections.Generic.List[byte]
  foreach ($rv in @(0xC0, 0xC1, 0xC2, 0xC3, 0xC4, 0xC5, 0xC6, 0xC7)) { $targetRevs.Add([byte]$rv) }
  try {
    $bcPnpAll = @(Get-PnpDevice -Class Display -PresentOnly -ErrorAction SilentlyContinue | Where-Object { $_.InstanceId -match 'VEN_1002&DEV_7360' })
    foreach ($bp in $bcPnpAll) {
      if ($bp.InstanceId -match 'REV_([0-9A-Fa-f]{2})') {
        $liveRev = [Convert]::ToByte($Matches[1], 16)
        if (-not $targetRevs.Contains($liveRev)) { $targetRevs.Add($liveRev) }
      }
    }
  } catch {}
  $revArr = $targetRevs.ToArray()
  $revLabel = ($revArr | ForEach-Object { '{0:X2}' -f $_ }) -join '/'

  New-Item -ItemType Directory -Path $BackupDir -Force | Out-Null
  $bkPath = Join-Path $BackupDir 'amdgcf_26121.orig'
  $patchedAny = $false
  foreach ($d in $dirs) {
    $gcfPath = Join-Path $d.FullName 'B026884\amdgcf.dat'
    if (-not (Test-Path -LiteralPath $gcfPath)) { continue }
    $curBytes = [System.IO.File]::ReadAllBytes($gcfPath)
    $allPresent = $true
    $chkInfo = ''
    foreach ($rByte in $revArr) {
      if (-not [Bc160AmdGcf]::VerifyBuffer($curBytes, $ReleaseVer, 0x7360, $rByte, [ref]$chkInfo)) {
        $allPresent = $false
        break
      }
    }
    if ($allPresent) {
      $patchedAny = $true
      continue
    }
    $origBytes = if (Test-Path -LiteralPath $bkPath) {
      [System.IO.File]::ReadAllBytes($bkPath)
    } else {
      [System.IO.File]::WriteAllBytes($bkPath, $curBytes)
      $curBytes
    }
    $newBytes = [Bc160AmdGcf]::AddDeviceEntries($origBytes, $ReleaseVer, 0x7360, $revArr)
    $vInfo = ''
    foreach ($rByte in $revArr) {
      if (-not [Bc160AmdGcf]::VerifyBuffer($newBytes, $ReleaseVer, 0x7360, $rByte, [ref]$vInfo)) {
        throw ("Self-verify of patched amdgcf.dat failed for 7360:{0:X2}: {1}" -f $rByte, $vInfo)
      }
    }
    & takeown.exe /f "$gcfPath" /a 2>$null | Out-Null
    & icacls.exe "$gcfPath" /grant '*S-1-5-32-544:F' 2>$null | Out-Null
    try {
      $attr = [System.IO.File]::GetAttributes($gcfPath)
      if ($attr -band [System.IO.FileAttributes]::ReadOnly) {
        [System.IO.File]::SetAttributes($gcfPath, ($attr -band (-bnot [System.IO.FileAttributes]::ReadOnly)))
      }
    } catch {}
    [System.IO.File]::WriteAllBytes($gcfPath, $newBytes)
    Write-Host (T '  [OK] Обновлён amdgcf.dat.' '  [OK] Updated amdgcf.dat.') -ForegroundColor Green
    $patchedAny = $true
  }
  return $patchedAny
}

function Restore-StockDriverStoreAmdGcf {
  $stockSrc = Join-Path $Kmd26112Dir 'B026884\amdgcf.dat'
  if (-not (Test-Path -LiteralPath $stockSrc)) {
    $stockSrc = Join-Path $BackupDir 'amdgcf_26121.orig'
  }
  if (-not (Test-Path -LiteralPath $stockSrc)) { return $false }
  $stockBytes = [System.IO.File]::ReadAllBytes($stockSrc)
  $stockHash  = (Get-FileHash -LiteralPath $stockSrc -Algorithm SHA256).Hash
  $dsRoot = "$env:SystemRoot\System32\DriverStore\FileRepository"
  $dirs = @(Get-ChildItem -LiteralPath $dsRoot -Directory -Filter 'u0206915.inf_amd64_*' -ErrorAction SilentlyContinue)
  $restoredAny = $false
  foreach ($d in $dirs) {
    $gcfPath = Join-Path $d.FullName 'B026884\amdgcf.dat'
    if (-not (Test-Path -LiteralPath $gcfPath)) { continue }
    $curHash = (Get-FileHash -LiteralPath $gcfPath -Algorithm SHA256 -ErrorAction SilentlyContinue).Hash
    if ($curHash -eq $stockHash) { continue }
    & takeown.exe /f "$gcfPath" /a 2>$null | Out-Null
    & icacls.exe "$gcfPath" /grant '*S-1-5-32-544:F' 2>$null | Out-Null
    try {
      $attr = [System.IO.File]::GetAttributes($gcfPath)
      if ($attr -band [System.IO.FileAttributes]::ReadOnly) {
        [System.IO.File]::SetAttributes($gcfPath, ($attr -band (-bnot [System.IO.FileAttributes]::ReadOnly)))
      }
    } catch {}
    [System.IO.File]::WriteAllBytes($gcfPath, $stockBytes)
    $restoredAny = $true
  }
  return $restoredAny
}

function Safe-DeployDll([string]$SrcPath, [string]$DstPath) {
  if (-not (Test-Path -LiteralPath $SrcPath)) { return }
  # Skip if destination already has the exact same file (avoids Access Denied noise on locked System32 WHQL DLLs)
  if (Test-Path -LiteralPath $DstPath) {
    try {
      $sIt = Get-Item -LiteralPath $SrcPath -ErrorAction Stop
      $dIt = Get-Item -LiteralPath $DstPath -ErrorAction Stop
      if ($sIt.Length -eq $dIt.Length) {
        $sHash = (Get-FileHash -LiteralPath $SrcPath -Algorithm SHA256 -ErrorAction Stop).Hash
        $dHash = (Get-FileHash -LiteralPath $DstPath -Algorithm SHA256 -ErrorAction Stop).Hash
        if ($sHash -eq $dHash) { return }
      }
    } catch {}
  }
  $tmpOld = $DstPath + '.old_aio'
  if (Test-Path -LiteralPath $tmpOld) { Remove-Item -LiteralPath $tmpOld -Force -ErrorAction SilentlyContinue }
  if (Test-Path -LiteralPath $DstPath) {
    try { Copy-Item -LiteralPath $SrcPath -Destination $DstPath -Force -ErrorAction Stop; return }
    catch {
      try {
        Move-Item -LiteralPath $DstPath -Destination $tmpOld -Force -ErrorAction Stop
        Copy-Item -LiteralPath $SrcPath -Destination $DstPath -Force -ErrorAction Stop
        return
      } catch {
        # Destination locked by TrustedInstaller/system — take ownership and retry once via rename
        try {
          & takeown.exe /f "$DstPath" /a 2>$null | Out-Null
          & icacls.exe "$DstPath" /grant '*S-1-5-32-544:F' 2>$null | Out-Null
          Move-Item -LiteralPath $DstPath -Destination $tmpOld -Force -ErrorAction Stop
          Copy-Item -LiteralPath $SrcPath -Destination $DstPath -Force -ErrorAction Stop
        } catch {}
        return
      }
    }
  }
  try { Copy-Item -LiteralPath $SrcPath -Destination $DstPath -Force -ErrorAction Stop } catch {}
}

function Clear-ShaderCaches {
  foreach ($cDir in @(
    (Join-Path $env:LOCALAPPDATA 'AMD\DxCache'),
    (Join-Path $env:LOCALAPPDATA 'AMD\DxcCache'),
    (Join-Path $env:LOCALAPPDATA 'AMD\VkCache'),
    (Join-Path $env:LOCALAPPDATA 'AMD\GLCache'),
    (Join-Path $env:LOCALAPPDATA 'D3DSCache')
  )) {
    if (Test-Path -LiteralPath $cDir) {
      Get-ChildItem -LiteralPath $cDir -Force -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
    }
  }
}

function Purge-EacLeftovers([switch]$KeepCustomUmd, [switch]$RemoveOd8Bridge) {
  Write-Host (T "`n[Очистка] Проверка и удаление старых компонентов..." "`n[Cleanup] Removing stale driver components...") -ForegroundColor Cyan

  Get-Process -Name 'BC160_FSR4_Tray','RadeonSoftware','cncmd','AMDRSServ','AMDRSSrcExt','AMDOW','amddow' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
  Start-Sleep -Milliseconds 400

  if (-not $KeepCustomUmd) {
    if (Test-Path -LiteralPath $TargetUmdDir) {
      Remove-Item -LiteralPath $TargetUmdDir -Recurse -Force -ErrorAction SilentlyContinue
    }
  }

  if ($RemoveOd8Bridge) {
    $cnDir = 'C:\Program Files\AMD\CNext\CNext'
    foreach ($f in @('atiadlxx.dll','atiadlxx_real.dll','atiadlxx_od8.dll')) {
      $fp = Join-Path $cnDir $f
      if (Test-Path -LiteralPath $fp) {
        Remove-Item -LiteralPath $fp -Force -ErrorAction SilentlyContinue
        Write-Host "  [OK] Removed CNext bridge file: $fp" -ForegroundColor Green
      }
    }
  }

  # Remove Radeon.ID self-signed certificates
  foreach ($rc in $RidCerts) {
    & certutil.exe -delstore $rc.Store $rc.Thumb 2>$null | Out-Null
    try {
      $st = New-Object System.Security.Cryptography.X509Certificates.X509Store($rc.Store, 'LocalMachine')
      $st.Open('ReadWrite')
      $hit = $st.Certificates | Where-Object { $_.Thumbprint -eq $rc.Thumb }
      foreach ($h in $hit) { $st.Remove($h); Write-Host ("  [OK] Removed cert {0} from LocalMachine\{1}" -f $rc.Name, $rc.Store) -ForegroundColor Green }
      $st.Close()
    } catch {}
  }

  # Remove Radeon.ID packages from DriverStore
  try {
    $enumRaw = (& $PnpExe /enum-drivers 2>&1) -join "`n"
    foreach ($blk in ($enumRaw -split "(\r?\n){2,}")) {
      if ($blk -match 'u041278[89]|u041279[012]|uwppair\.inf|msftwhql\.inf|msftproxy\.inf|amd-id|Radeon\.ID|ardhosting') {
        if ($blk -match 'Published Name:\s*(oem\d+\.inf)') {
          $oem = $Matches[1]
          Write-Host "  Removing old Radeon.ID DriverStore package ($oem)..." -ForegroundColor Yellow
          & $PnpExe /delete-driver $oem /uninstall /force 2>&1 | Out-Null
        }
      }
    }
  } catch {}

  # Clean leftover .old_aio and R.ID extra files (NEVER delete System32\vulkan-1.dll!)
  foreach ($d in @("$env:SystemRoot\System32", "$env:SystemRoot\SysWOW64")) {
    Get-ChildItem -LiteralPath $d -Filter '*.old_aio' -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
  }
  foreach ($extra in @('vulkan-1-999-0-0-0.dll','libamdsmi_guest.dll','libamdsmi_host.dll','amdsasrv64.dll','amdsacli64.dll')) {
    $ep = Join-Path "$env:SystemRoot\System32" $extra
    if (Test-Path -LiteralPath $ep) { Remove-Item -LiteralPath $ep -Force -ErrorAction SilentlyContinue }
  }

  # Purge stale global AMD Khronos\Vulkan entries (fixes RDR2 FFFFFFFF & duplicate Vulkan GPUs)
  foreach ($vkKey in @(
    'HKLM:\SOFTWARE\Khronos\Vulkan\Drivers',
    'HKLM:\SOFTWARE\WOW6432Node\Khronos\Vulkan\Drivers',
    'HKLM:\SOFTWARE\Khronos\Vulkan\ImplicitLayers',
    'HKLM:\SOFTWARE\WOW6432Node\Khronos\Vulkan\ImplicitLayers'
  )) {
    if (Test-Path -LiteralPath $vkKey) {
      try {
        $regItem = Get-Item -LiteralPath $vkKey -ErrorAction SilentlyContinue
        if ($regItem) {
          foreach ($valName in @($regItem.GetValueNames())) {
            if ($valName -match 'amd-vulkan|amdvlk|AMD_UMD_Custom|AMD_BC160_UMD') {
              Remove-ItemProperty -LiteralPath $vkKey -Name $valName -ErrorAction SilentlyContinue
            }
          }
        }
      } catch {}
    }
  }

  # Restore stock HAGS (preserve user/Win11 OverlayTestMode MPO setting)
  Remove-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\GraphicsDrivers' -Name 'HwSchMode' -ErrorAction SilentlyContinue
  Write-Host (T '  [OK] Очистка завершена.' '  [OK] Cleanup complete.') -ForegroundColor Green
}

function Test-HasLegacyNvidia {
  try {
    $presentNv = @()
    try {
      foreach ($pd in @(Get-PnpDevice -Class Display -PresentOnly -ErrorAction SilentlyContinue)) {
        if ($pd.InstanceId -match 'VEN_10DE&DEV_([0-9A-Fa-f]{4})') { $presentNv += $Matches[1].ToUpperInvariant() }
      }
    } catch {}
    if ($presentNv.Count -eq 0) { return $false }
    foreach ($nv in @(Get-ChildItem -LiteralPath $ClassReg -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -match '^\d{4}$' })) {
      $np = Get-ItemProperty -LiteralPath $nv.PSPath -ErrorAction SilentlyContinue
      if ($np -and $np.MatchingDeviceId -match 'ven_10de&dev_([0-9a-f]{4})' -and $np.DriverVersion) {
        if ($Matches[1].ToUpperInvariant() -notin $presentNv) { continue }
        $dc = ($np.DriverVersion -replace '\.', '')
        if ($dc.Length -ge 5 -and [int]$dc.Substring($dc.Length - 5, 5) -lt 47000) { return $true }
      }
    }
  } catch {}
  return $false
}

function Set-Bc160DefaultHighPerfGpu {
  try {
    $dxKey = 'HKCU:\Software\Microsoft\DirectX\UserGpuPreferences'
    if (-not (Test-Path -LiteralPath $dxKey)) { New-Item -Path $dxKey -Force | Out-Null }
    $cur = [string](Get-ItemProperty -LiteralPath $dxKey -Name 'DirectXUserGlobalSettings' -ErrorAction SilentlyContinue).DirectXUserGlobalSettings
    $cleaned = ($cur -replace 'HighPerfAdapter=[^;]+;?', '').Trim()
    $isWin11 = ([Environment]::OSVersion.Version.Build -ge 22000)
    if ($isWin11) {
      # Disable Win11 "Optimizations for windowed games" (SwapEffectUpgradeEnable=0) in Hybrid mode to prevent DX10/DX11 Flip/CASO video-freeze deadlocks
      $cleaned = ($cleaned -replace 'SwapEffectUpgradeEnable=[^;]+;?', '').Trim()
    }
    if ($cleaned -and (-not $cleaned.EndsWith(';'))) { $cleaned += ';' }
    $newVal = $cleaned + 'HighPerfAdapter=1002&7360&A341002;'
    if ($isWin11) { $newVal += 'SwapEffectUpgradeEnable=0;' }
    Set-ItemProperty -LiteralPath $dxKey -Name 'DirectXUserGlobalSettings' -Type String -Value $newVal -ErrorAction SilentlyContinue
  } catch {}
}

function Ensure-MiniDpAudioSleepAndEndpointFix {
  try {
    # Enable S4 Hibernate (keeps Fast Startup OFF so UEFI BC160AudioUnlock.efi runs cleanly on wake)
    & powercfg.exe /hibernate on 2>$null | Out-Null
    Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Power' -Name 'HiberbootEnabled' -Type DWord -Value 0 -ErrorAction SilentlyContinue
    $flyKey = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FlyoutMenuSettings'
    if (-not (Test-Path -LiteralPath $flyKey)) { New-Item -Path $flyKey -Force | Out-Null }
    Set-ItemProperty -LiteralPath $flyKey -Name 'ShowHibernateOption' -Type DWord -Value 1 -ErrorAction SilentlyContinue

    # If Mini-DP audio controller (1002:AB38) is unlocked, install silent logon endpoint recovery (no-op when endpoint already exists!)
    $hasAb38 = @(Get-PnpDevice -PresentOnly -ErrorAction SilentlyContinue | Where-Object { $_.InstanceId -match 'PCI\\VEN_1002&DEV_AB38' -and $_.Status -eq 'OK' }).Count -gt 0
    if ($hasAb38) {
      New-Item -ItemType Directory -Path $CustomRoot -Force | Out-Null
      $recPs = Join-Path $CustomRoot 'BC160_AudioEndpoint_Recover.ps1'
      $recBody = @'
$ErrorActionPreference = 'SilentlyContinue'
Start-Sleep -Seconds 3
$ctrl = Get-PnpDevice -PresentOnly | Where-Object { $_.InstanceId -match 'PCI\\VEN_1002&DEV_AB38' -and $_.Status -eq 'OK' } | Select-Object -First 1
$dev  = Get-PnpDevice -Class MEDIA -PresentOnly | Where-Object { $_.InstanceId -match 'HDAUDIO\\FUNC_01&VEN_1002&DEV_AA01' -and $_.Status -eq 'OK' } | Select-Object -First 1
if (-not $ctrl -or -not $dev) { exit 0 }
foreach ($ep in @(Get-PnpDevice -Class AudioEndpoint -Status OK)) {
  $par = [string](Get-PnpDeviceProperty -InstanceId $ep.InstanceId -KeyName 'DEVPKEY_Device_Parent').Data
  if ($par -match 'VEN_1002&DEV_AA01') { exit 0 }
}
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class Bc160Bounce {
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
  public struct DEVMODE {
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
    public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
    public int dmFields, dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
    public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
    public short dmLogPixels;
    public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
    public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
  }
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool EnumDisplaySettings(string d, int m, ref DEVMODE dm);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int ChangeDisplaySettingsEx(string d, ref DEVMODE dm, IntPtr h, uint f, IntPtr l);
  public static void Bounce() {
    var orig = new DEVMODE { dmSize = (short)Marshal.SizeOf(typeof(DEVMODE)) };
    if (!EnumDisplaySettings(null, -1, ref orig) || orig.dmPelsWidth <= 0) return;
    var tmp = orig;
    tmp.dmPelsWidth = (orig.dmPelsWidth == 1920 && orig.dmPelsHeight == 1080) ? 1280 : 1920;
    tmp.dmPelsHeight = (tmp.dmPelsWidth == 1280) ? 720 : 1080;
    tmp.dmDisplayFrequency = 60;
    tmp.dmFields = 0x00580000;
    if (ChangeDisplaySettingsEx(null, ref tmp, IntPtr.Zero, 0, IntPtr.Zero) == 0) {
      System.Threading.Thread.Sleep(1200);
      orig.dmFields = 0x00580000;
      ChangeDisplaySettingsEx(null, ref orig, IntPtr.Zero, 0, IntPtr.Zero);
    }
  }
}
"@
[Bc160Bounce]::Bounce()
'@
      [IO.File]::WriteAllText($recPs, $recBody, (New-Object Text.UTF8Encoding($false)))
      $null = & cmd.exe /c "schtasks.exe /create /tn BC160_AudioEndpoint_Recover /tr `"powershell.exe -NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File \`"$recPs\`"`" /sc onlogon /rl highest /f >nul 2>&1"
    }
  } catch {}
}

function Ensure-RegAclHelperType {
  if ('Bc160RegAcl' -as [type]) { return $true }
  try {
    Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32;

public static class Bc160RegAcl {
  [StructLayout(LayoutKind.Sequential, Pack = 1)]
  private struct LUID { public uint LowPart; public int HighPart; }
  [StructLayout(LayoutKind.Sequential, Pack = 1)]
  private struct TOKEN_PRIVILEGES { public int PrivilegeCount; public LUID Luid; public int Attributes; }

  [DllImport("advapi32.dll", SetLastError = true)]
  private static extern bool OpenProcessToken(IntPtr ProcessHandle, uint DesiredAccess, out IntPtr TokenHandle);
  [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
  private static extern bool LookupPrivilegeValue(string lpSystemName, string lpName, out LUID lpLuid);
  [DllImport("advapi32.dll", SetLastError = true)]
  private static extern bool AdjustTokenPrivileges(IntPtr TokenHandle, bool DisableAllPrivileges, ref TOKEN_PRIVILEGES NewState, int BufferLength, IntPtr PreviousState, IntPtr ReturnLength);
  [DllImport("kernel32.dll", SetLastError = true)]
  private static extern bool CloseHandle(IntPtr hObject);
  [DllImport("kernel32.dll")]
  private static extern IntPtr GetCurrentProcess();

  private static void EnablePrivilege(string name) {
    IntPtr tok = IntPtr.Zero;
    try {
      if (!OpenProcessToken(GetCurrentProcess(), 0x0028u, out tok)) return;
      LUID luid;
      if (!LookupPrivilegeValue(null, name, out luid)) return;
      TOKEN_PRIVILEGES tp = new TOKEN_PRIVILEGES { PrivilegeCount = 1, Luid = luid, Attributes = 2 };
      AdjustTokenPrivileges(tok, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero);
    } finally {
      if (tok != IntPtr.Zero) CloseHandle(tok);
    }
  }

  public static bool EnsureHklmKeyWritable(string subKeyPath) {
    if (string.IsNullOrEmpty(subKeyPath)) return false;
    try {
      using (var k = Registry.LocalMachine.OpenSubKey(subKeyPath, RegistryKeyPermissionCheck.ReadWriteSubTree, RegistryRights.SetValue | RegistryRights.CreateSubKey)) {
        if (k != null) return false;
      }
      return false;
    } catch (UnauthorizedAccessException) {
    } catch (SecurityException) {
    } catch { return false; }

    try {
      EnablePrivilege("SeTakeOwnershipPrivilege");
      EnablePrivilege("SeRestorePrivilege");
      var adminSid = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
      using (var kOwn = Registry.LocalMachine.OpenSubKey(subKeyPath, RegistryKeyPermissionCheck.ReadWriteSubTree, RegistryRights.TakeOwnership)) {
        if (kOwn == null) return false;
        var secOwn = kOwn.GetAccessControl(AccessControlSections.Owner);
        secOwn.SetOwner(adminSid);
        kOwn.SetAccessControl(secOwn);
      }
      using (var kAcl = Registry.LocalMachine.OpenSubKey(subKeyPath, RegistryKeyPermissionCheck.ReadWriteSubTree, RegistryRights.ReadPermissions | RegistryRights.ChangePermissions)) {
        if (kAcl == null) return false;
        var secAcl = kAcl.GetAccessControl(AccessControlSections.Access);
        secAcl.AddAccessRule(new RegistryAccessRule(adminSid, RegistryRights.FullControl, InheritanceFlags.ContainerInherit, PropagationFlags.None, AccessControlType.Allow));
        kAcl.SetAccessControl(secAcl);
      }
      return true;
    } catch { return false; }
  }
}
"@ -ErrorAction Stop
    return $true
  } catch { return $false }
}

function ConvertTo-HklmSubKeyPath([string]$RegPath) {
  if ([string]::IsNullOrWhiteSpace($RegPath)) { return '' }
  $p = $RegPath -replace '^Microsoft\.PowerShell\.Core\\Registry::HKEY_LOCAL_MACHINE\\', ''
  $p = $p -replace '^HKEY_LOCAL_MACHINE\\', ''
  $p = $p -replace '^HKLM:\\', ''
  return $p.TrimStart('\')
}

function Ensure-RegistryKeyWritable([string]$RegPath) {
  $sub = ConvertTo-HklmSubKeyPath $RegPath
  if (-not $sub) { return $false }
  if (-not (Ensure-RegAclHelperType)) { return $false }
  return [Bc160RegAcl]::EnsureHklmKeyWritable($sub)
}

function Ensure-AdapterRegistryWritable([string]$AdapterPSPath) {
  if (-not $AdapterPSPath) { return }
  $fixedMain = Ensure-RegistryKeyWritable $AdapterPSPath
  $fixedUmd  = Ensure-RegistryKeyWritable (Join-Path $AdapterPSPath 'UMD')
  if ($fixedMain -or $fixedUmd) {
    Write-Host (T '  [OK] Разблокированы права реестра видеокарты (Administrators FullControl — фикс белого экрана / SPPT).' '  [OK] Unlocked GPU registry permissions (Administrators FullControl — fixes white screen / SPPT write).') -ForegroundColor Green
  }
}

function Enable-Bc160MsiMode {
  try {
    $pciRoot = 'HKLM:\SYSTEM\CurrentControlSet\Enum\PCI'
    if (-not (Test-Path -LiteralPath $pciRoot)) { return }
    $bcDevs = @(Get-ChildItem -LiteralPath $pciRoot -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -match 'VEN_1002&DEV_7360' })
    foreach ($dev in $bcDevs) {
      foreach ($inst in @(Get-ChildItem -LiteralPath $dev.PSPath -ErrorAction SilentlyContinue)) {
        $dpKey  = Join-Path $inst.PSPath 'Device Parameters'
        $imKey  = Join-Path $dpKey 'Interrupt Management'
        $msiKey = Join-Path $imKey 'MessageSignaledInterruptProperties'
        $curMsi = (Get-ItemProperty -LiteralPath $msiKey -Name 'MSISupported' -ErrorAction SilentlyContinue).MSISupported
        if ($curMsi -eq 1) { continue }
        Ensure-RegistryKeyWritable $inst.PSPath | Out-Null
        if (-not (Test-Path -LiteralPath $dpKey))  { New-Item -Path $dpKey  -Force -ErrorAction SilentlyContinue | Out-Null }
        Ensure-RegistryKeyWritable $dpKey | Out-Null
        if (-not (Test-Path -LiteralPath $imKey))  { New-Item -Path $imKey  -Force -ErrorAction SilentlyContinue | Out-Null }
        Ensure-RegistryKeyWritable $imKey | Out-Null
        if (-not (Test-Path -LiteralPath $msiKey)) { New-Item -Path $msiKey -Force -ErrorAction SilentlyContinue | Out-Null }
        Ensure-RegistryKeyWritable $msiKey | Out-Null
        Set-ItemProperty -LiteralPath $msiKey -Name 'MSISupported' -Type DWord -Value 1 -ErrorAction SilentlyContinue
        $chkMsi = (Get-ItemProperty -LiteralPath $msiKey -Name 'MSISupported' -ErrorAction SilentlyContinue).MSISupported
        if ($chkMsi -eq 1) {
          Write-Host (T '  [OK] MSI-Mode (MSISupported=1) включён для BC-160 (минимальная задержка прерываний).' '  [OK] MSI-Mode (MSISupported=1) enabled for BC-160 (lowest interrupt latency).') -ForegroundColor Green
        }
      }
    }
  } catch {}
}

function Apply-PowerAndStabilityKnobs([bool]$IsAm5Kernel, [bool]$DirectDpMode = $true, [bool]$HasAmdIgpu = $false) {
  $hasLegacyNv = Test-HasLegacyNvidia
  foreach ($adItem in @(Get-AmdAdapters)) {
    if ($adItem -and (Test-Path -LiteralPath $adItem.PSPath)) {
      if ($adItem.IsBc160) { Ensure-AdapterRegistryWritable $adItem.PSPath }
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'EnableUlps'                        -Type DWord  -Value 0          -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'EnableUlps_NA'                     -Type String -Value '1'        -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'PP_DisableULPS'                    -Type DWord  -Value 1          -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'PP_ULPSDelayIntervalInMilliSeconds' -Type DWord -Value 0x00600000 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'PP_GPUPowerDownEnabled'            -Type DWord  -Value 0          -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableD3ColdSupport'              -Type DWord  -Value 1          -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_ForceD3hotWhenD3coldSupported' -Type DWord  -Value 1          -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'PP_SkipQueryATPXPowerDown'         -Type DWord  -Value 1          -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableAdapterInitSkip'            -Type DWord  -Value 1          -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'AMDKMPFD'                          -Type ExpandString -Value ''   -ErrorAction SilentlyContinue
      # VCN/VCE stability for VR / video encode
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_DalWirelessLimit1080p'         -Type DWord  -Value 0          -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'wirelessvr_runtime_component_na'   -Type String -Value 'false'    -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableVCEPowerGating'             -Type DWord  -Value 1          -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableUVDPowerGatingDynamic'      -Type DWord  -Value 1          -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'EnableVceSwClockGating'            -Type DWord  -Value 0          -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'EnableUvdClockGating'              -Type DWord  -Value 0          -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'BuildConfigType'                   -Type DWord  -Value 0          -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'Distribution'                      -Type String -Value 'Crimson'  -ErrorAction SilentlyContinue
      Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'FireproSoftwareEdition'         -ErrorAction SilentlyContinue
      Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'FireproSoftwareVersion'         -ErrorAction SilentlyContinue
      if ($adItem.IsBc160) {
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableWorkstation'              -Type DWord  -Value 1          -ErrorAction SilentlyContinue
        # PP_EnableAllPMLogSensors=1 fakes unsupported BOARD_POWER (46)=0W on Navi 12 and hides real ASIC_POWER (23) in Adrenalin
        Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'PP_EnableAllPMLogSensors'     -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_SoftwareOverdriveSupport'    -Type DWord  -Value 1          -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'PP_EnableBACOSupportFeature'     -Type DWord  -Value 0          -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'PP_UserBACOEnable'               -Type DWord  -Value 0          -ErrorAction SilentlyContinue
        # Clock / DPM stability under 3D load (prevents SCLK/UCLK dips without forcing high idle clocks)
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'PP_SclkDeepSleepDisable'         -Type DWord  -Value 1          -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'PP_DisableVoltageIsland'         -Type DWord  -Value 1          -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'PP_DisableULV'                   -Type DWord  -Value 1          -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'PP_DisableGfxOffPerWorkload'     -Type DWord  -Value 1          -ErrorAction SilentlyContinue
        # Disable idle GFXOFF on both Mini-DP & Hybrid — prevents 2-5 min idle black-screen / no-signal WHEA lockups on 144-240Hz Mini-DP
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'PP_GfxOffControl'                -Type DWord  -Value 0          -ErrorAction SilentlyContinue
        # Enable Resizable BAR (SAM) support when BIOS exposes >256MB BAR0 (safe no-op on boards without ReBAR)
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_RebarControlSupport'         -Type DWord  -Value 1          -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableReBarForLegacyASIC'    -Type DWord  -Value 1          -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_TdrDelayInSeconds'           -Type DWord  -Value 10         -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_TdrDelay'                    -Type DWord  -Value 10         -ErrorAction SilentlyContinue
        # Force AMD Shader Cache = Always On (0x32 0x00) instead of AMD Optimized (reduces DX11/OpenGL stutter & improves 1% Low)
        try {
          $scUmdKey = Join-Path $adItem.PSPath 'UMD'
          if (-not (Test-Path -LiteralPath $scUmdKey)) { New-Item -Path $scUmdKey -Force -ErrorAction SilentlyContinue | Out-Null }
          Ensure-RegistryKeyWritable $scUmdKey | Out-Null
          Set-ItemProperty -LiteralPath $scUmdKey -Name 'ShaderCache' -Type Binary -Value ([byte[]]@(0x32, 0x00)) -ErrorAction SilentlyContinue
        } catch {}
        $isWin11Now = ([Environment]::OSVersion.Version.Build -ge 22000)
        if ($DirectDpMode) {
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableDceVmSupport'        -Type DWord  -Value 1          -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_BackingStoreMgrEnabled'    -Type DWord  -Value 0          -ErrorAction SilentlyContinue
          # Ultrawide / Mini-DP audio endpoint persistence across reboots (DCN2 DAL flags)
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableSeamlessBoot'        -Type DWord  -Value 0          -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DalDisableBootOptimizations'   -Type DWord  -Value 1          -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DalEnableHblankBorrow'         -Type DWord  -Value 1          -ErrorAction SilentlyContinue
          # Mini-DP keeps full native WDDM 3.2 MPO / Displayable / Independent Flip / 10-bit / HDR pipeline
          Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableDisplayableSupport' -ErrorAction SilentlyContinue
          Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_MPOSupport'               -ErrorAction SilentlyContinue
          Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_FlipIndependent'          -ErrorAction SilentlyContinue
          Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'KmdEnableHwFlipQueue'         -ErrorAction SilentlyContinue
        } else {
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'PP_GfxOffControl'                      -Type DWord -Value 0 -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableGfxCGPowerGating'               -Type DWord -Value 1 -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableDynamicGfxMGPowerGating'        -Type DWord -Value 1 -ErrorAction SilentlyContinue
          # v4.2.7 Intel/Hybrid SDMA Copy-Engine Anti-Deadlock Fix (fixes NodeOrdinal=1 SDMA stall & NtGdiDdDDIDestroyAllocation2 VRAM lock on Win11 26H2 / Intel UHD):
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_BackingStoreMgrEnabled'            -Type DWord -Value 0 -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableContextBasedPowerManagement' -Type DWord -Value 0 -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableDrmdmaPowerGating'              -Type DWord -Value 1 -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableDrmdmaMGCG'                     -Type DWord -Value 1 -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableSdmaMGCG'                       -Type DWord -Value 1 -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableSdmaMGLS'                       -Type DWord -Value 1 -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableSDMAPreemption'              -Type DWord -Value 0 -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableSdmaRefetchPageBugWA'        -Type DWord -Value 1 -ErrorAction SilentlyContinue
          $dxvaHybKey = Join-Path $adItem.PSPath 'UMD\DXVA'
          if (Test-Path -LiteralPath $dxvaHybKey) {
            Set-ItemProperty -LiteralPath $dxvaHybKey -Name 'Cm_EnableContextBasedPowerManagement'   -Type String -Value '0' -ErrorAction SilentlyContinue
          }
          if ($isWin11Now) {
            # Win11 Hybrid Anti-Freeze (per-adapter BC-160 ONLY — zero global DWM 10-bit/HDR color regression!):
            # Disables WDDM 3.x CASO/Displayable, headless MPO, cross-adapter iFlip & HwFlipQueue on headless BC-160 so Win11 matches Win10 stability
            Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableDisplayableSupport' -Type DWord -Value 0 -ErrorAction SilentlyContinue
            Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_MPOSupport'               -Type DWord -Value 0 -ErrorAction SilentlyContinue
            Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_FlipIndependent'          -Type DWord -Value 0 -ErrorAction SilentlyContinue
            Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KmdEnableHwFlipQueue'         -Type DWord -Value 0 -ErrorAction SilentlyContinue
          }
          if ($hasLegacyNv) {
            # Legacy NVIDIA (<470 / WDDM 2.x on Win10) needs DceVm=1 + BackStore=0 to avoid 5 FPS WARP fallback
            Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableDceVmSupport'      -Type DWord  -Value 1          -ErrorAction SilentlyContinue
          } else {
            # Headless WDDM 3.0+ (Intel UHD / AM4 5600G / AM5): no phantom display / DceVm to prevent DWM Alt-Tab & TV hangs
            Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableDceVmSupport'   -ErrorAction SilentlyContinue
          }
        }
      } else {
        # Auto-heal AM5/AM4 iGPU if an older build accidentally wrote BC-160 SPPT or custom UMD onto it
        $igProps = Get-ItemProperty -LiteralPath $adItem.PSPath -ErrorAction SilentlyContinue
        if ($igProps.PP_PhmSoftPowerPlayTable -and $igProps.PP_PhmSoftPowerPlayTable.Length -eq 1674) {
          Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'PP_PhmSoftPowerPlayTable' -ErrorAction SilentlyContinue
        }
        $igUmd64 = @($igProps.UserModeDriverName)
        if ($igUmd64.Count -ge 4 -and $igUmd64[3] -match 'AMD_UMD_Custom' -and $igUmd64[0] -match 'DriverStore') {
          $igDsDir = Split-Path $igUmd64[0] -Parent
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name UserModeDriverName -Type MultiString -Value @($igUmd64[0], $igUmd64[1], $igUmd64[2], (Join-Path $igDsDir 'amdxc64.dll')) -ErrorAction SilentlyContinue
          $igUmd32 = @($igProps.UserModeDriverNameWow)
          if ($igUmd32.Count -ge 4) {
            Set-ItemProperty -LiteralPath $adItem.PSPath -Name UserModeDriverNameWow -Type MultiString -Value @($igUmd32[0], $igUmd32[1], $igUmd32[2], (Join-Path $igDsDir 'amdxc32.dll')) -ErrorAction SilentlyContinue
          }
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name VulkanDriverName -Type String -Value (Join-Path $igDsDir 'amd-vulkan64.json') -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name VulkanImplicitLayers -Type String -Value (Join-Path $igDsDir 'amd-vulkan64.json') -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name VulkanDriverNameWow -Type String -Value (Join-Path $igDsDir 'amd-vulkan32.json') -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name VulkanImplicitLayersWow -Type String -Value (Join-Path $igDsDir 'amd-vulkan32.json') -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name OpenGLDriverName -Type MultiString -Value @((Join-Path $igDsDir 'atig6pxx.dll')) -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name OpenGLVendorName -Type MultiString -Value @((Join-Path $igDsDir 'atio6axx.dll'), (Join-Path $igDsDir 'atio6axx.dll')) -ErrorAction SilentlyContinue
        }
      }
    }
  }
  # Clean stray 1674B BC-160 SPPT off non-AMD (Intel/NVIDIA) adapters
  foreach ($dk in @(Get-ChildItem -LiteralPath $ClassReg -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -match '^\d{4}$' })) {
    $dp = Get-ItemProperty -LiteralPath $dk.PSPath -ErrorAction SilentlyContinue
    if ($dp -and $dp.MatchingDeviceId -match 'ven_8086|ven_10de' -and $dp.PP_PhmSoftPowerPlayTable -and $dp.PP_PhmSoftPowerPlayTable.Length -eq 1674) {
      Remove-ItemProperty -LiteralPath $dk.PSPath -Name 'PP_PhmSoftPowerPlayTable' -ErrorAction SilentlyContinue
    }
  }
  foreach ($kmpDir in @("$env:SystemRoot\System32\AMD\amdkmpfd", "$env:ProgramFiles\AMD\amdkmpfd_in")) {
    if (Test-Path -LiteralPath $kmpDir) { Remove-Item -LiteralPath $kmpDir -Recurse -Force -ErrorAction SilentlyContinue }
  }
  # Always disable Fast Startup + enable S4 Hibernate option + Mini-DP audio recovery when AB38 active
  Ensure-MiniDpAudioSleepAndEndpointFix
  Ensure-DceVmMiniDpFix -DirectDpMode:$DirectDpMode -HasAmdIgpu:$HasAmdIgpu
  if (-not $DirectDpMode) {
    Set-Bc160DefaultHighPerfGpu
  }
  $gdKey = 'HKLM:\SYSTEM\CurrentControlSet\Control\GraphicsDrivers'
  if (Test-Path -LiteralPath $gdKey) {
    $curTdr    = (Get-ItemProperty -LiteralPath $gdKey -Name 'TdrDelay'    -ErrorAction SilentlyContinue).TdrDelay
    $curTdrDdi = (Get-ItemProperty -LiteralPath $gdKey -Name 'TdrDdiDelay' -ErrorAction SilentlyContinue).TdrDdiDelay
    if ($null -eq $curTdr    -or [int]$curTdr    -lt 10) { Set-ItemProperty -LiteralPath $gdKey -Name 'TdrDelay'    -Type DWord -Value 10 -ErrorAction SilentlyContinue }
    if ($null -eq $curTdrDdi -or [int]$curTdrDdi -lt 10) { Set-ItemProperty -LiteralPath $gdKey -Name 'TdrDdiDelay' -Type DWord -Value 10 -ErrorAction SilentlyContinue }
    if (([Environment]::OSVersion.Version.Build -ge 22000) -and (-not $DirectDpMode)) {
      # Win11 Hybrid: disable HAGS (HwSchMode=1) so Intel/NV/AMD display GPU matches non-HAGS Navi 12 (prevents video-freeze while audio plays)
      Set-ItemProperty -LiteralPath $gdKey -Name 'HwSchMode' -Type DWord -Value 1 -ErrorAction SilentlyContinue
    }
  }
  try {
    $aspmQ = @(& powercfg.exe /q SCHEME_CURRENT SUB_PCIEXPRESS ASPM 2>$null | Where-Object { $_ -match '0x([0-9A-Fa-f]{8})' })
    $needAspm = ($aspmQ.Count -lt 2) -or ($aspmQ[-2] -notmatch '0x00000000\s*$') -or ($aspmQ[-1] -notmatch '0x00000000\s*$')
    if ($needAspm) {
      & powercfg.exe /setacvalueindex SCHEME_CURRENT SUB_PCIEXPRESS ASPM 0 2>$null | Out-Null
      & powercfg.exe /setdcvalueindex SCHEME_CURRENT SUB_PCIEXPRESS ASPM 0 2>$null | Out-Null
      & powercfg.exe /setactive SCHEME_CURRENT 2>$null | Out-Null
    }
  } catch {}
  Enable-Bc160MsiMode
  Write-Host (T '  [OK] Параметры адаптера, MSI-Mode, кэша шейдеров и питания применены.' '  [OK] Adapter, MSI-Mode, Shader Cache & power settings applied.') -ForegroundColor Green
}

function Set-HybridMode([bool]$Enable, [bool]$IsAm5Kernel = $false) {
  $allAmd = @(Get-AmdAdapters)
  foreach ($adItem in $allAmd) { if ($adItem -and $adItem.IsBc160 -and $adItem.PSPath) { Ensure-AdapterRegistryWritable $adItem.PSPath } }
  $targets = @(
    'HKLM:\SYSTEM\CurrentControlSet\Services\amduw23g-206915-0f6fb46c',
    'HKLM:\SYSTEM\CurrentControlSet\Services\amduw23g-206089-9b4af6e9',
    'HKLM:\SYSTEM\CurrentControlSet\Services\amdwddmg',
    'HKLM:\SYSTEM\CurrentControlSet\Services\amduw23g',
    'HKLM:\SYSTEM\CurrentControlSet\Services\amdkmdag',
    'HKLM:\SYSTEM\CurrentControlSet\Services\amdkmdap'
  )
  foreach ($adItem in $allAmd) { if ($adItem.PSPath) { $targets += $adItem.PSPath } }
  $targets = @($targets | Select-Object -Unique)

  $legacyPx = @(
    'PowerXpress','PowerXpressHybrid','PowerXpressLoad','PXScheme',
    'ADLPXScheme','KMD_ADLPXScheme','KMD_PXDefaultScheme',
    'KMD_PXForceOverlaySupport','PXForceOverlaySupport',
    'KMD_XGDDefaultMaxLocalDisplaysPerGpu','PX_MultiAdapter',
    'KMD_EnableCrossGpuCloneDisplayEnabled','KMD_EnableCrossGpuCloneDisplaySupport'
  )
  $hybKeys = @('KMD_HybridGraphicsSupport','KMD_HybridGraphicsLocalDisplaySupport','KMD_EnableCrossGpuDisplaySupport','KMD_EnableLocalDisplayForPXAA','KMD_EnableMultiadapter')

  if ($IsAm5Kernel) {
    # Official 24.5.1 AM5 works cleanly with native Multiadapter ONLY (no conflicting KMD_Hybrid* overrides!)
    foreach ($t in $targets) {
      if (-not (Test-Path -LiteralPath $t)) { continue }
      foreach ($del in ($legacyPx + @('KMD_HybridGraphicsSupport','KMD_HybridGraphicsLocalDisplaySupport','KMD_EnableCrossGpuDisplaySupport','KMD_EnableLocalDisplayForPXAA'))) {
        Remove-ItemProperty -LiteralPath $t -Name $del -ErrorAction SilentlyContinue
      }
    }
    foreach ($adItem in $allAmd) {
      if ($adItem -and (Test-Path -LiteralPath $adItem.PSPath)) {
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableMultiadapter' -Type DWord -Value 1 -ErrorAction SilentlyContinue
      }
    }
    Write-Host (T '  [OK] Режим вывода: AM5 Multiadapter.' '  [OK] Display mode: AM5 Multiadapter.') -ForegroundColor Green
    return
  }

  if ($Enable) {
    # Clean legacy & phantom-display keys across all services/adapters first
    foreach ($t in $targets) {
      if (-not (Test-Path -LiteralPath $t)) { continue }
      foreach ($del in ($legacyPx + $hybKeys + @('KMD_DisplayOnly','KMD_DisplayOnlyDriverEnabled','KMD_DisplayOnlyDriverSupport','KMD_DisplayOnlySupport','KMD_RenderOnly','KMD_RenderOnlyDriverEnabled','KMD_RenderOnlyDriverSupport','KMD_RenderOnlySupport'))) {
        Remove-ItemProperty -LiteralPath $t -Name $del -ErrorAction SilentlyContinue
      }
    }
    # Render-Only Hybrid Pair:
    # - Headless BC-160: HybridGraphicsSupport=1, LocalDisplaySupport=0 (no phantom outputs -> fixes DWM Alt-Tab/TV hangs!), Multiadapter=1, BackStore=1
    # - Secondary AMD iGPU (e.g. 5600G): HybridGraphicsSupport=1, Multiadapter=1
    $hasLegacyNv = Test-HasLegacyNvidia
    foreach ($adItem in $allAmd) {
      if (-not ($adItem -and (Test-Path -LiteralPath $adItem.PSPath))) { continue }
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_HybridGraphicsSupport' -Type DWord -Value 1 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableMultiadapter'    -Type DWord -Value 1 -ErrorAction SilentlyContinue
      if ($adItem.IsBc160) {
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_HybridGraphicsLocalDisplaySupport' -Type DWord -Value 0 -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableGfxCGPowerGating'               -Type DWord -Value 1 -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableDynamicGfxMGPowerGating'        -Type DWord -Value 1 -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'PP_GfxOffControl'                      -Type DWord -Value 0 -ErrorAction SilentlyContinue
        # v4.2.7 Intel/Hybrid SDMA & BackingStore Anti-Deadlock Fix (matches 24.Q4 Pro BackingStore=0 + disables SDMA power/clock gating & preemption)
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_BackingStoreMgrEnabled'            -Type DWord -Value 0 -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableContextBasedPowerManagement' -Type DWord -Value 0 -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableDrmdmaPowerGating'              -Type DWord -Value 1 -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableDrmdmaMGCG'                     -Type DWord -Value 1 -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableSdmaMGCG'                       -Type DWord -Value 1 -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableSdmaMGLS'                       -Type DWord -Value 1 -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableSDMAPreemption'              -Type DWord -Value 0 -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableSdmaRefetchPageBugWA'        -Type DWord -Value 1 -ErrorAction SilentlyContinue
        $dxvaKeySet = Join-Path $adItem.PSPath 'UMD\DXVA'
        if (Test-Path -LiteralPath $dxvaKeySet) {
          Set-ItemProperty -LiteralPath $dxvaKeySet -Name 'Cm_EnableContextBasedPowerManagement'   -Type String -Value '0' -ErrorAction SilentlyContinue
        }
        if ([Environment]::OSVersion.Version.Build -ge 22000) {
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableDisplayableSupport'        -Type DWord -Value 0 -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_MPOSupport'                      -Type DWord -Value 0 -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_FlipIndependent'                 -Type DWord -Value 0 -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KmdEnableHwFlipQueue'                -Type DWord -Value 0 -ErrorAction SilentlyContinue
        }
        if ($hasLegacyNv) {
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableDceVmSupport'     -Type DWord -Value 1 -ErrorAction SilentlyContinue
        } else {
          Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableDceVmSupport' -ErrorAction SilentlyContinue
        }
      }
    }
    if ([Environment]::OSVersion.Version.Build -ge 22000) {
      Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\GraphicsDrivers' -Name 'HwSchMode' -Type DWord -Value 1 -ErrorAction SilentlyContinue
    }
    $svc26 = 'HKLM:\SYSTEM\CurrentControlSet\Services\amduw23g-206915-0f6fb46c'
    if (Test-Path -LiteralPath $svc26) {
      Set-ItemProperty -LiteralPath $svc26 -Name 'KMD_HybridGraphicsSupport'             -Type DWord -Value 1 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $svc26 -Name 'KMD_HybridGraphicsLocalDisplaySupport' -Type DWord -Value 0 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $svc26 -Name 'KMD_EnableMultiadapter'                -Type DWord -Value 1 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $svc26 -Name 'KMD_BackingStoreMgrEnabled'            -Type DWord -Value 0 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $svc26 -Name 'KMD_EnableContextBasedPowerManagement' -Type DWord -Value 0 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $svc26 -Name 'DisableDrmdmaPowerGating'              -Type DWord -Value 1 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $svc26 -Name 'DisableDrmdmaMGCG'                     -Type DWord -Value 1 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $svc26 -Name 'DisableSdmaMGCG'                       -Type DWord -Value 1 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $svc26 -Name 'DisableSdmaMGLS'                       -Type DWord -Value 1 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $svc26 -Name 'KMD_EnableSDMAPreemption'              -Type DWord -Value 0 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $svc26 -Name 'KMD_EnableSdmaRefetchPageBugWA'        -Type DWord -Value 1 -ErrorAction SilentlyContinue
      if ($hasLegacyNv) {
        Set-ItemProperty -LiteralPath $svc26 -Name 'KMD_EnableDceVmSupport'     -Type DWord -Value 1 -ErrorAction SilentlyContinue
      } else {
        Remove-ItemProperty -LiteralPath $svc26 -Name 'KMD_EnableDceVmSupport' -ErrorAction SilentlyContinue
      }
    }
    # Ensure AMD External Events Utility is running (powers amdhdl64.dll DList GPU auto-selection)
    try {
      $eeu = Get-Service -Name 'AMD External Events Utility' -ErrorAction SilentlyContinue
      if ($eeu) {
        if ($eeu.StartType -ne 'Automatic') { Set-Service -Name $eeu.Name -StartupType Automatic -ErrorAction SilentlyContinue }
        if ($eeu.Status -ne 'Running') { Start-Service -Name $eeu.Name -ErrorAction SilentlyContinue }
      }
    } catch {}
    if ($hasLegacyNv) {
      try {
        $sRoots = @()
        $spReg = (Get-ItemProperty -Path 'HKCU:\Software\Valve\Steam' -Name 'SteamPath' -ErrorAction SilentlyContinue).SteamPath
        if ($spReg) { $sRoots += ($spReg -replace '/', '\').TrimEnd('\') }
        foreach ($d in @('C:\Program Files (x86)\Steam','C:\Program Files\Steam')) { if (Test-Path -LiteralPath $d) { $sRoots += $d } }
        foreach ($sr in ($sRoots | Select-Object -Unique)) {
          $ud = Join-Path $sr 'userdata'
          if (-not (Test-Path -LiteralPath $ud)) { continue }
          foreach ($u in @(Get-ChildItem -LiteralPath $ud -Directory -ErrorAction SilentlyContinue)) {
            $cv = Join-Path $u.FullName '730\local\cfg\cs2_video.txt'
            if (-not (Test-Path -LiteralPath $cv)) { continue }
            $txt = [IO.File]::ReadAllText($cv, [Text.Encoding]::UTF8)
            if ($txt -match '"(?:setting\.)?(?:vendor_id|VendorID)"\s+"4318"' -and $txt -match '"(?:setting\.)?(?:device_id|DeviceID)"\s+"4170"') {
              $txt2 = ($txt -replace '("(?i:setting\.vendor_id|VendorID)"\s+)"4318"', '${1}"4098"') -replace '("(?i:setting\.device_id|DeviceID)"\s+)"4170"', '${1}"29536"'
              [IO.File]::WriteAllText($cv, $txt2, (New-Object Text.UTF8Encoding($false)))
            }
          }
        }
      } catch {}
    }
    Set-Bc160DefaultHighPerfGpu
    try { Ensure-WhqlSetupApiType; [Bc160WhqlBind]::FlushHklm() } catch {}
    Write-Host (T '  [OK] Режим вывода: Hybrid (Render-Only).' '  [OK] Display mode: Hybrid (Render-Only).') -ForegroundColor Green
  } else {
    foreach ($t in $targets) {
      if (-not (Test-Path -LiteralPath $t)) { continue }
      foreach ($del in ($legacyPx + $hybKeys)) { Remove-ItemProperty -LiteralPath $t -Name $del -ErrorAction SilentlyContinue }
    }
    # Restore full Mini-DP output flags (DCE VM + BackingStore=0 + DCN2 DAL) so switching Hybrid -> Mini-DP never white/black-screens!
    $hasAmdNow = ((Get-AmdApuInfo).Kind -ne 'None')
    foreach ($adItem in $allAmd) {
      if ($adItem -and $adItem.IsBc160 -and (Test-Path -LiteralPath $adItem.PSPath)) {
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableDceVmSupport'      -Type DWord -Value 1 -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_BackingStoreMgrEnabled'  -Type DWord -Value 0 -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableSeamlessBoot'      -Type DWord -Value 0 -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DalDisableBootOptimizations' -Type DWord -Value 1 -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DalEnableHblankBorrow'       -Type DWord -Value 1 -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'PP_GfxOffControl'            -Type DWord -Value 0 -ErrorAction SilentlyContinue
        Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableDisplayableSupport' -ErrorAction SilentlyContinue
        Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_MPOSupport'               -ErrorAction SilentlyContinue
        Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_FlipIndependent'          -ErrorAction SilentlyContinue
        Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'KmdEnableHwFlipQueue'         -ErrorAction SilentlyContinue
        foreach ($sdmaK in @('DisableDrmdmaPowerGating','DisableDrmdmaMGCG','DisableSdmaMGCG','DisableSdmaMGLS','KMD_EnableSDMAPreemption','KMD_EnableSdmaRefetchPageBugWA')) {
          Remove-ItemProperty -LiteralPath $adItem.PSPath -Name $sdmaK -ErrorAction SilentlyContinue
        }
      }
    }
    Ensure-DceVmMiniDpFix -DirectDpMode:$true -HasAmdIgpu:$hasAmdNow
    try { Ensure-WhqlSetupApiType; [Bc160WhqlBind]::FlushHklm() } catch {}
    Write-Host (T '  [OK] Режим вывода: Mini-DP (DceVm=1, BackingStore=0). Перезагрузите ПК для применения.' '  [OK] Display mode: Mini-DP (DceVm=1, BackingStore=0). Reboot to apply.') -ForegroundColor Green
  }
}

function Sync-SpptProfilesToCustomRoot {
  $spptDstDir = Join-Path $CustomRoot 'SPPT'
  New-Item -ItemType Directory -Path $spptDstDir -Force -ErrorAction SilentlyContinue | Out-Null
  foreach ($fn in @('bc160_safe_stock_sppt.bin', 'bc160_undervolt_sppt.bin', 'bc160_stock_unlock_sppt.bin')) {
    $cand = Join-Path $Od8SrcDir $fn
    if (-not (Test-Path -LiteralPath $cand)) { $cand = Join-Path $SelfDataDir "SPPT\$fn" }
    if (-not (Test-Path -LiteralPath $cand)) { $cand = Join-Path $SelfDataDir "Adrenalin_26.12.1\OD8_Bridge\$fn" }
    if (Test-Path -LiteralPath $cand) {
      $dst = Join-Path $spptDstDir $fn
      if ($cand -ne $dst) { Copy-Item -LiteralPath $cand -Destination $dst -Force -ErrorAction SilentlyContinue }
    }
  }
}

function Sync-SoftRtToCustomRoot {
  foreach ($sub in @('SoftRT', 'VKD3D')) {
    $src = Join-Path $SelfDataDir $sub
    if (Test-Path -LiteralPath $src) {
      $dst = Join-Path $CustomRoot $sub
      New-Item -ItemType Directory -Path $dst -Force -ErrorAction SilentlyContinue | Out-Null
      Copy-Item -Path (Join-Path $src '*') -Destination $dst -Force -ErrorAction SilentlyContinue
    }
  }
}

function Apply-SpptSelection([switch]$ForcePrompt, [string]$ExplicitChoice = '') {
  $bc = Find-Bc160Adapter
  if (-not $bc) { Write-Host (T '  [ОШИБКА] BC-160 не найдена в реестре.' '  [ERROR] BC-160 not found in registry.') -ForegroundColor Red; return }
  Ensure-AdapterRegistryWritable $bc.PSPath
  Sync-SpptProfilesToCustomRoot

  $safeSpptPath = if (Test-Path -LiteralPath (Join-Path $Od8SrcDir 'bc160_safe_stock_sppt.bin'))   { Join-Path $Od8SrcDir 'bc160_safe_stock_sppt.bin' }   else { Join-Path $CustomRoot 'SPPT\bc160_safe_stock_sppt.bin' }
  $uvSpptPath   = if (Test-Path -LiteralPath (Join-Path $Od8SrcDir 'bc160_undervolt_sppt.bin'))    { Join-Path $Od8SrcDir 'bc160_undervolt_sppt.bin' }    else { Join-Path $CustomRoot 'SPPT\bc160_undervolt_sppt.bin' }
  $ocSpptPath   = if (Test-Path -LiteralPath (Join-Path $Od8SrcDir 'bc160_stock_unlock_sppt.bin')) { Join-Path $Od8SrcDir 'bc160_stock_unlock_sppt.bin' } else { Join-Path $CustomRoot 'SPPT\bc160_stock_unlock_sppt.bin' }
  $safeHash = if (Test-Path -LiteralPath $safeSpptPath) { (Get-FileHash -LiteralPath $safeSpptPath -Algorithm SHA256).Hash } else { '4021397B8A5DB22EEF70534F7C583CDCFF8254848B8BFFEC2746B61FDAC8605B' }
  $uvHash   = if (Test-Path -LiteralPath $uvSpptPath)   { (Get-FileHash -LiteralPath $uvSpptPath   -Algorithm SHA256).Hash } else { 'C682F3ACFC71373E061DCB34543D8882E1DA852C63E6ACB1FD9D018FCFD7B32A' }
  $ocHash   = if (Test-Path -LiteralPath $ocSpptPath)   { (Get-FileHash -LiteralPath $ocSpptPath   -Algorithm SHA256).Hash } else { 'A4E6F79FE601417620574E800016D513CAD51B230CDE2222A0A3619DD7834DA7' }

  if (-not $ForcePrompt -and -not $ExplicitChoice) {
    $existingSppt = (Get-ItemProperty -LiteralPath $bc.PSPath -Name 'PP_PhmSoftPowerPlayTable' -ErrorAction SilentlyContinue).PP_PhmSoftPowerPlayTable
    if ($null -ne $existingSppt -and $existingSppt.Length -ge 1000) {
      $curHash = ''
      try {
        $sha = [System.Security.Cryptography.SHA256]::Create()
        $curHash = ([BitConverter]::ToString($sha.ComputeHash([byte[]]$existingSppt)) -replace '-', '')
        $sha.Dispose()
      } catch {}
      if ($curHash -and $curHash -ne $safeHash -and $curHash -ne $uvHash -and $curHash -ne $ocHash) {
        Write-Host (T ("  [OK] Обнаружен пользовательский MorePowerTool SPPT ({0} байт) — сохранён без изменений." -f $existingSppt.Length) ("  [OK] Custom user MorePowerTool SPPT detected ({0} bytes) — preserved untouched." -f $existingSppt.Length)) -ForegroundColor Cyan
        return
      }
    }
  }

  $pick = if ($ExplicitChoice) { $ExplicitChoice } else { $SpptChoice }
  if ($pick) {
    $c = switch ($pick.ToLower()) {
      'undervolt' { '2' }
      'uv'        { '2' }
      '850'       { '2' }
      'oc'        { '3' }
      'overclock' { '3' }
      'none'      { '4' }
      'vbios'     { '4' }
      default     { '1' }
    }
  } else {
    Write-Host (T "`n  Профиль частот SPPT для BC-160:" "`n  SPPT clock profile for BC-160:") -ForegroundColor Cyan
    Write-Host (T "    [1] Безопасный СТОК + Tuning (1570 МГц / 1000 мВ / 175 Вт, тихая турбина) [Enter]" "    [1] Safe STOCK + Tuning (1570 MHz / 1000 mV / 175W, quiet fan) [Enter]") -ForegroundColor Green
    Write-Host (T "    [2] Андервольт / Undervolt   (1570 МГц / 850 мВ / 175 Вт — стабильно на всех чипах, холоднее)" "    [2] Undervolt SPPT           (1570 MHz / 850 mV / 175W — stable across all chips, cooler)") -ForegroundColor Cyan
    Write-Host (T "    [3] Разгон / OC Unlock SPPT  (1800 МГц / 1100 мВ / 190 Вт — при хорошем охлаждении)" "    [3] OC Unlock SPPT           (1800 MHz / 1100 mV / 190W — for well-cooled cards)") -ForegroundColor Yellow
    Write-Host (T "    [4] Без SPPT (чистый майнинговый VBIOS, ползунки закрыты)" "    [4] No SPPT (raw mining VBIOS, sliders locked)") -ForegroundColor DarkGray
    $c = (Read-Host (T '  Выбор [1-4] (Enter = 1)' '  Select [1-4] (Enter = 1)')).Trim()
  }
  if ($c -eq '4') {
    Remove-ItemProperty -LiteralPath $bc.PSPath -Name 'PP_PhmSoftPowerPlayTable' -ErrorAction SilentlyContinue
    Write-Host (T '  [OK] Профиль SPPT удалён (чистый VBIOS).' '  [OK] SPPT profile removed (raw VBIOS).') -ForegroundColor Yellow
  } elseif ($c -eq '3') {
    if (Test-Path -LiteralPath $ocSpptPath) {
      $spptBytes = [IO.File]::ReadAllBytes($ocSpptPath)
      Set-ItemProperty -LiteralPath $bc.PSPath -Name 'PP_PhmSoftPowerPlayTable' -Type Binary -Value $spptBytes -ErrorAction SilentlyContinue
      $chkSppt = (Get-ItemProperty -LiteralPath $bc.PSPath -Name 'PP_PhmSoftPowerPlayTable' -ErrorAction SilentlyContinue).PP_PhmSoftPowerPlayTable
      if ($chkSppt -and $chkSppt.Length -eq $spptBytes.Length) {
        Write-Host (T ("  [OK] Профиль SPPT: Разгон (1800 МГц / 1100 мВ / 190 Вт, {0} байт)." -f $chkSppt.Length) ("  [OK] SPPT profile: OC (1800 MHz / 1100 mV / 190W, {0} bytes)." -f $chkSppt.Length)) -ForegroundColor Yellow
      } else {
        Write-Host (T '  [ОШИБКА] Не удалось записать SPPT в реестр адаптера!' '  [ERROR] Failed to write SPPT to adapter registry!') -ForegroundColor Red
      }
    } else {
      Write-Host (T "  [ОШИБКА] Не найден файл $ocSpptPath" "  [ERROR] Missing $ocSpptPath") -ForegroundColor Red
    }
  } elseif ($c -eq '2') {
    if (Test-Path -LiteralPath $uvSpptPath) {
      $spptBytes = [IO.File]::ReadAllBytes($uvSpptPath)
      Set-ItemProperty -LiteralPath $bc.PSPath -Name 'PP_PhmSoftPowerPlayTable' -Type Binary -Value $spptBytes -ErrorAction SilentlyContinue
      $chkSppt = (Get-ItemProperty -LiteralPath $bc.PSPath -Name 'PP_PhmSoftPowerPlayTable' -ErrorAction SilentlyContinue).PP_PhmSoftPowerPlayTable
      if ($chkSppt -and $chkSppt.Length -eq $spptBytes.Length) {
        Write-Host (T ("  [OK] Профиль SPPT: Андервольт (1570 МГц / 850 мВ / 175 Вт, {0} байт)." -f $chkSppt.Length) ("  [OK] SPPT profile: Undervolt (1570 MHz / 850 mV / 175W, {0} bytes)." -f $chkSppt.Length)) -ForegroundColor Cyan
      } else {
        Write-Host (T '  [ОШИБКА] Не удалось записать SPPT в реестр адаптера!' '  [ERROR] Failed to write SPPT to adapter registry!') -ForegroundColor Red
      }
    } else {
      Write-Host (T "  [ОШИБКА] Не найден файл $uvSpptPath" "  [ERROR] Missing $uvSpptPath") -ForegroundColor Red
    }
  } else {
    if (Test-Path -LiteralPath $safeSpptPath) {
      $spptBytes = [IO.File]::ReadAllBytes($safeSpptPath)
      Set-ItemProperty -LiteralPath $bc.PSPath -Name 'PP_PhmSoftPowerPlayTable' -Type Binary -Value $spptBytes -ErrorAction SilentlyContinue
      $chkSppt = (Get-ItemProperty -LiteralPath $bc.PSPath -Name 'PP_PhmSoftPowerPlayTable' -ErrorAction SilentlyContinue).PP_PhmSoftPowerPlayTable
      if ($chkSppt -and $chkSppt.Length -eq $spptBytes.Length) {
        Write-Host (T ("  [OK] Профиль SPPT: Сток (1570 МГц / 1000 мВ / 175 Вт, {0} байт)." -f $chkSppt.Length) ("  [OK] SPPT profile: Stock (1570 MHz / 1000 mV / 175W, {0} bytes)." -f $chkSppt.Length)) -ForegroundColor Green
      } else {
        Write-Host (T '  [ОШИБКА] Не удалось записать SPPT в реестр адаптера!' '  [ERROR] Failed to write SPPT to adapter registry!') -ForegroundColor Red
      }
    } else {
      Write-Host (T "  [ОШИБКА] Не найден файл $safeSpptPath" "  [ERROR] Missing $safeSpptPath") -ForegroundColor Red
    }
  }
  if ($ForcePrompt -or $ExplicitChoice) {
    Write-Host (T '  [ВАЖНО] Перезагрузите ПК, чтобы ядро применило новый SPPT!' '  [IMPORTANT] Reboot your PC for the kernel to load the new SPPT!') -ForegroundColor Cyan
  }
}

function Backup-StockUmdPointers($bc) {
  if (-not $bc -or -not $bc.HasUmd) { return }
  if ($bc.Dx12Path -match 'AMD_UMD_Custom') { return }
  New-Item -ItemType Directory -Path $BackupDir -Force | Out-Null
  $jsonPath = Join-Path $BackupDir 'original_umd.json'
  $p = Get-ItemProperty -LiteralPath $bc.PSPath
  $snap = [ordered]@{
    Index                   = $bc.Index
    DriverVersion           = $p.DriverVersion
    UserModeDriverName      = @($p.UserModeDriverName)
    UserModeDriverNameWow   = @($p.UserModeDriverNameWow)
    VulkanDriverName        = $p.VulkanDriverName
    VulkanDriverNameWow     = $p.VulkanDriverNameWow
    VulkanImplicitLayers    = $p.VulkanImplicitLayers
    VulkanImplicitLayersWow = $p.VulkanImplicitLayersWow
    VulkanDriverNameNexus   = $p.VulkanDriverNameNexus
    OpenGLDriverName        = @($p.OpenGLDriverName)
    OpenGLDriverNameWoW     = @($p.OpenGLDriverNameWoW)
    OpenGLVendorName        = @($p.OpenGLVendorName)
    OpenGLVendorNameWoW     = @($p.OpenGLVendorNameWoW)
  }
  $snap | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $jsonPath -Encoding UTF8
}

function Enable-SignedUmd26112 {
  $bc = Find-Bc160Adapter
  if (-not $bc -or -not $bc.HasUmd) {
    Write-Host (T '  [ОШИБКА] Сначала установите базовое ядро WHQL (пункт [1])!' '  [ERROR] Install base WHQL kernel first (option [1])!') -ForegroundColor Red
    return
  }
  if ($bc.DriverVer -like '32.0.21045.*') {
    Write-Host (T '  [OK] Нативный стек 26.12.1 активен.' '  [OK] Native 26.12.1 stack active.') -ForegroundColor Green
    return
  }
  if (-not (Test-Path -LiteralPath (Join-Path $UmdSrcDir 'amdxc64.dll'))) {
    Write-Host (T "  [ОШИБКА] Исходники UMD 26.12.1 не найдены: $UmdSrcDir" "  [ERROR] UMD 26.12.1 source not found: $UmdSrcDir") -ForegroundColor Red
    return
  }

  Write-Host (T "`n[UMD 26.12.1] Проверка цифровых подписей AMD/WHQL..." "`n[UMD 26.12.1] Verifying AMD/WHQL Authenticode signatures...") -ForegroundColor Cyan
  $umdAllowList = @(
    'amd-vulkan32.json','amd-vulkan64.json','amdihk32.dll','amdihk64.dll',
    'amdvlk32.dll','amdvlk64.dll','amdvlk_nexus.cab',
    'amdxc32.dll','amdxc64.dll','amdxcffx64.dll','amdxcstub32.dll','amdxcstub64.dll',
    'atig6pxx.dll','atiglpxx.dll','atio6axx.dll','atioglxx.dll'
  )
  foreach ($chkDll in @('amdxc64.dll','amdxc32.dll','amdvlk64.dll','amdvlk32.dll','atio6axx.dll','atig6pxx.dll')) {
    $cp = Join-Path $UmdSrcDir $chkDll
    if (Test-Path -LiteralPath $cp) {
      $sg = (Get-AuthenticodeSignature -LiteralPath $cp).Status
      if ($sg -ne 'Valid') {
        Write-Host ("  [ABORT] {0} signature is NOT Valid ({1})! Refusing to install." -f $chkDll, $sg) -ForegroundColor Red
        return
      }
    }
  }
  Write-Host '  [OK] All 26.12.1 UMD binaries verified: Authenticode = Valid!' -ForegroundColor Green

  Backup-StockUmdPointers $bc
  Get-Process -Name 'cncmd','RadeonSoftware','AMDRSServ','AMDRSSrcExt','AMDOW','amddow' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
  Start-Sleep -Milliseconds 400

  New-Item -ItemType Directory -Path $TargetUmdDir -Force | Out-Null
  foreach ($fn in $umdAllowList) {
    $srcF = Join-Path $UmdSrcDir $fn
    if (-not (Test-Path -LiteralPath $srcF)) { continue }
    $dst = Join-Path $TargetUmdDir $fn
    try {
      if (Test-Path -LiteralPath $dst) { Remove-Item -LiteralPath $dst -Force -ErrorAction SilentlyContinue }
      Copy-Item -LiteralPath $srcF -Destination $dst -Force -ErrorAction Stop
    } catch {
      Write-Host ("    [WARN] Locked, keeping existing: {0}" -f $fn) -ForegroundColor Yellow
    }
  }

  foreach ($bits in @('64', '32')) {
    $jPath = Join-Path $TargetUmdDir "amd-vulkan$bits.json"
    if (Test-Path -LiteralPath $jPath) {
      $txt = Get-Content -LiteralPath $jPath -Raw
      $escaped = (Join-Path $TargetUmdDir "amdvlk$bits.dll") -replace '\\', '\\'
      $txt = $txt -replace '"library_path"\s*:\s*"[^"]+"', ('"library_path": "' + $escaped + '"')
      Set-Content -LiteralPath $jPath -Value $txt -Encoding ASCII
    }
  }

  # Apply UMD 26.11.2 to BC-160 (keep UMD[0..2] native WHQL for DX9/DX11/DWM stability!)
  $p = Get-ItemProperty -LiteralPath $bc.PSPath
  $cur64 = @($p.UserModeDriverName)
  $cur32 = @($p.UserModeDriverNameWow)

  Set-ItemProperty -LiteralPath $bc.PSPath -Name UserModeDriverName -Type MultiString -Value @($cur64[0], $cur64[1], $cur64[2], (Join-Path $TargetUmdDir 'amdxc64.dll'))
  if ($cur32.Count -ge 4 -and (Test-Path -LiteralPath (Join-Path $TargetUmdDir 'amdxc32.dll'))) {
    Set-ItemProperty -LiteralPath $bc.PSPath -Name UserModeDriverNameWow -Type MultiString -Value @($cur32[0], $cur32[1], $cur32[2], (Join-Path $TargetUmdDir 'amdxc32.dll'))
  }

  $vk64 = Join-Path $TargetUmdDir 'amd-vulkan64.json'
  $vk32 = Join-Path $TargetUmdDir 'amd-vulkan32.json'
  Set-ItemProperty -LiteralPath $bc.PSPath -Name VulkanDriverName -Type String -Value $vk64
  Set-ItemProperty -LiteralPath $bc.PSPath -Name VulkanImplicitLayers -Type String -Value $vk64
  if (Test-Path -LiteralPath $vk32) {
    Set-ItemProperty -LiteralPath $bc.PSPath -Name VulkanDriverNameWow -Type String -Value $vk32
    Set-ItemProperty -LiteralPath $bc.PSPath -Name VulkanImplicitLayersWow -Type String -Value $vk32
  }
  $nexus = Join-Path $TargetUmdDir 'amdvlk_nexus.cab'
  if (Test-Path -LiteralPath $nexus) {
    Set-ItemProperty -LiteralPath $bc.PSPath -Name VulkanDriverNameNexus -Type String -Value $nexus
  }

  Set-ItemProperty -LiteralPath $bc.PSPath -Name OpenGLDriverName -Type MultiString -Value @((Join-Path $TargetUmdDir 'atig6pxx.dll'))
  Set-ItemProperty -LiteralPath $bc.PSPath -Name OpenGLVendorName -Type MultiString -Value @((Join-Path $TargetUmdDir 'atio6axx.dll'), (Join-Path $TargetUmdDir 'atio6axx.dll'))
  if ((Test-Path -LiteralPath (Join-Path $TargetUmdDir 'atiglpxx.dll')) -and (Test-Path -LiteralPath (Join-Path $TargetUmdDir 'atioglxx.dll'))) {
    Set-ItemProperty -LiteralPath $bc.PSPath -Name OpenGLDriverNameWoW -Type MultiString -Value @((Join-Path $TargetUmdDir 'atiglpxx.dll'))
    Set-ItemProperty -LiteralPath $bc.PSPath -Name OpenGLVendorNameWoW -Type MultiString -Value @((Join-Path $TargetUmdDir 'atioglxx.dll'), (Join-Path $TargetUmdDir 'atioglxx.dll'))
  }

  Clear-ShaderCaches
  Write-Host (T '  [OK] Подписанный стек UMD 26.12.1 (DX12 SM 6.8 + Vulkan 1.4 + OpenGL 4.6) ВКЛЮЧЁН!' '  [OK] Signed UMD 26.12.1 (DX12 SM 6.8 + Vulkan 1.4 + OpenGL 4.6) ENABLED!') -ForegroundColor Green
}

function Restore-StockUmd {
  $bc = Find-Bc160Adapter
  if (-not $bc) { Write-Host (T '  [ОШИБКА] BC-160 не найдена в реестре.' '  [ERROR] BC-160 not found in registry.') -ForegroundColor Red; return }

  $jsonPath = Join-Path $BackupDir 'original_umd.json'
  if (Test-Path -LiteralPath $jsonPath) {
    $snap = Get-Content -LiteralPath $jsonPath -Raw | ConvertFrom-Json
    if ($snap.UserModeDriverName)      { Set-ItemProperty -LiteralPath $bc.PSPath -Name UserModeDriverName      -Type MultiString -Value @($snap.UserModeDriverName) }
    if ($snap.UserModeDriverNameWow)   { Set-ItemProperty -LiteralPath $bc.PSPath -Name UserModeDriverNameWow   -Type MultiString -Value @($snap.UserModeDriverNameWow) }
    if ($snap.VulkanDriverName)        { Set-ItemProperty -LiteralPath $bc.PSPath -Name VulkanDriverName        -Type String      -Value $snap.VulkanDriverName }
    if ($snap.VulkanImplicitLayers)    { Set-ItemProperty -LiteralPath $bc.PSPath -Name VulkanImplicitLayers    -Type String      -Value $snap.VulkanImplicitLayers }
    if ($snap.VulkanDriverNameWow)     { Set-ItemProperty -LiteralPath $bc.PSPath -Name VulkanDriverNameWow     -Type String      -Value $snap.VulkanDriverNameWow }
    if ($snap.VulkanImplicitLayersWow) { Set-ItemProperty -LiteralPath $bc.PSPath -Name VulkanImplicitLayersWow -Type String      -Value $snap.VulkanImplicitLayersWow }
    if ($snap.VulkanDriverNameNexus)   { Set-ItemProperty -LiteralPath $bc.PSPath -Name VulkanDriverNameNexus   -Type String      -Value $snap.VulkanDriverNameNexus }
    else                               { Remove-ItemProperty -LiteralPath $bc.PSPath -Name VulkanDriverNameNexus -ErrorAction SilentlyContinue }
    if ($snap.OpenGLDriverName)        { Set-ItemProperty -LiteralPath $bc.PSPath -Name OpenGLDriverName        -Type MultiString -Value @($snap.OpenGLDriverName) }
    if ($snap.OpenGLVendorName)        { Set-ItemProperty -LiteralPath $bc.PSPath -Name OpenGLVendorName        -Type MultiString -Value @($snap.OpenGLVendorName) }
    if ($snap.OpenGLDriverNameWoW)     { Set-ItemProperty -LiteralPath $bc.PSPath -Name OpenGLDriverNameWoW     -Type MultiString -Value @($snap.OpenGLDriverNameWoW) }
    if ($snap.OpenGLVendorNameWoW)     { Set-ItemProperty -LiteralPath $bc.PSPath -Name OpenGLVendorNameWoW     -Type MultiString -Value @($snap.OpenGLVendorNameWoW) }
  } else {
    $svcName = if ($bc.DriverVer -eq '32.0.21045.29003') { 'amduw23g-206089-9b4af6e9' } elseif ($bc.DriverVer -like '32.0.21045.*') { 'amduw23g-206915-0f6fb46c' } elseif ($bc.DriverVer -like '31.0.24033.*' -or $bc.DriverVer -like '32.0.13031.*') { 'amduw23g' } else { 'amdwddmg' }
    $svc = Get-ItemProperty "HKLM:\SYSTEM\CurrentControlSet\Services\$svcName" -ErrorAction SilentlyContinue
    if ($svc -and $svc.ImagePath) {
      $dsDir = Split-Path ($svc.ImagePath -replace '^\\SystemRoot\\', "$env:SystemRoot\") -Parent
      $p = Get-ItemProperty -LiteralPath $bc.PSPath
      $c64 = @($p.UserModeDriverName); $c32 = @($p.UserModeDriverNameWow)
      if ($c64.Count -ge 4) { Set-ItemProperty -LiteralPath $bc.PSPath -Name UserModeDriverName -Type MultiString -Value @($c64[0], $c64[1], $c64[2], (Join-Path $dsDir 'amdxc64.dll')) }
      if ($c32.Count -ge 4) { Set-ItemProperty -LiteralPath $bc.PSPath -Name UserModeDriverNameWow -Type MultiString -Value @($c32[0], $c32[1], $c32[2], (Join-Path $dsDir 'amdxc32.dll')) }
      Set-ItemProperty -LiteralPath $bc.PSPath -Name VulkanDriverName -Type String -Value (Join-Path $dsDir 'amd-vulkan64.json')
      Set-ItemProperty -LiteralPath $bc.PSPath -Name VulkanImplicitLayers -Type String -Value (Join-Path $dsDir 'amd-vulkan64.json')
      Set-ItemProperty -LiteralPath $bc.PSPath -Name VulkanDriverNameWow -Type String -Value (Join-Path $dsDir 'amd-vulkan32.json')
      Set-ItemProperty -LiteralPath $bc.PSPath -Name VulkanImplicitLayersWow -Type String -Value (Join-Path $dsDir 'amd-vulkan32.json')
      Remove-ItemProperty -LiteralPath $bc.PSPath -Name VulkanDriverNameNexus -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $bc.PSPath -Name OpenGLDriverName -Type MultiString -Value @((Join-Path $dsDir 'atig6pxx.dll'))
      Set-ItemProperty -LiteralPath $bc.PSPath -Name OpenGLVendorName -Type MultiString -Value @((Join-Path $dsDir 'atio6axx.dll'), (Join-Path $dsDir 'atio6axx.dll'))
      Set-ItemProperty -LiteralPath $bc.PSPath -Name OpenGLDriverNameWoW -Type MultiString -Value @((Join-Path $dsDir 'atiglpxx.dll'))
      Set-ItemProperty -LiteralPath $bc.PSPath -Name OpenGLVendorNameWoW -Type MultiString -Value @((Join-Path $dsDir 'atioglxx.dll'), (Join-Path $dsDir 'atioglxx.dll'))
    }
  }

  Get-Process -Name 'cncmd','RadeonSoftware','AMDRSServ','AMDRSSrcExt','AMDOW','amddow' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
  Start-Sleep -Milliseconds 300
  if (Test-Path -LiteralPath $TargetUmdDir) { Remove-Item -LiteralPath $TargetUmdDir -Recurse -Force -ErrorAction SilentlyContinue }
  Clear-ShaderCaches
  Write-Host (T '  [OK] Откат выполнен: восстановлен стоковый UMD.' '  [OK] Rollback complete: stock UMD restored.') -ForegroundColor Green
}

function Sync-AdlAndTuningBridge([bool]$EnableBridge = $true) {
  Get-Process -Name 'cncmd','RadeonSoftware','AMDRSServ','AMDRSSrcExt','AMDOW','amddow' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
  Start-Sleep -Milliseconds 500

  $bc = Find-Bc160Adapter
  $is26112 = ($bc -and $bc.DriverVer -like '32.0.21045.*')
  $cnDir   = 'C:\Program Files\AMD\CNext\CNext'

  # System32/SysWOW64 receive the active WHQL kernel's OWN Microsoft-signed atiadlxx/atiadlxy:
  #   - WHQL 26.12.1 (32.0.21045.35002) -> B026884\atiadlxx.dll (7.25.10.1590) + native amdadlx64/32 (ZERO OD8 Bridge needed!)
  #   - WHQL 22.10.3 (31.0.12029.4013)  -> B384893\atiadlxx.dll (7.22.20.1484) + amdadlx 2240 (+ optional OD8 Bridge)
  $nativeBinDir = if ($is26112) { Join-Path $Kmd26112Dir 'B026884' } else { Join-Path $Kmd22103Dir 'B384893' }
  $nativeAdl64  = Join-Path $nativeBinDir 'atiadlxx.dll'
  $nativeAdl32  = Join-Path $nativeBinDir 'atiadlxy.dll'
  $nativeAdlx64 = if ($is26112 -and (Test-Path -LiteralPath (Join-Path $nativeBinDir 'amdadlx64.dll'))) { Join-Path $nativeBinDir 'amdadlx64.dll' } else { Join-Path $AdlLegDir 'amdadlx64_2240.dll' }
  $nativeAdlx32 = if ($is26112 -and (Test-Path -LiteralPath (Join-Path $nativeBinDir 'amdadlx32.dll'))) { Join-Path $nativeBinDir 'amdadlx32.dll' } else { Join-Path $AdlLegDir 'amdadlx32_2240.dll' }
  if (-not (Test-Path -LiteralPath $nativeAdl64)) { $nativeAdl64 = Join-Path $Adl26Dir 'atiadlxx.dll' }
  if (-not (Test-Path -LiteralPath $nativeAdl32)) { $nativeAdl32 = Join-Path $AdlLegDir 'atiadlxy_2220.dll' }

  foreach ($pair in @(
    @($nativeAdl64,  "$env:SystemRoot\System32\atiadlxx.dll"),
    @($nativeAdlx64, "$env:SystemRoot\System32\amdadlx64.dll"),
    @($nativeAdl32,  "$env:SystemRoot\SysWOW64\atiadlxy.dll"),
    @($nativeAdl32,  "$env:SystemRoot\SysWOW64\atiadlxx.dll"),
    @($nativeAdlx32, "$env:SystemRoot\SysWOW64\amdadlx32.dll")
  )) {
    if (Test-Path -LiteralPath $pair[0]) {
      try { Safe-DeployDll $pair[0] $pair[1] } catch {}
    }
  }

  if (Test-Path -LiteralPath $cnDir) {
    $cnAdlx = if (Test-Path -LiteralPath (Join-Path $Kmd26112Dir 'B026884\amdadlx64.dll')) { Join-Path $Kmd26112Dir 'B026884\amdadlx64.dll' } else { Join-Path $Adl26Dir 'amdadlx64.dll' }
    if (Test-Path -LiteralPath $cnAdlx) { try { Safe-DeployDll $cnAdlx (Join-Path $cnDir 'amdadlx64.dll') } catch {} }

    if ($is26112) {
      # Native 26.12.1 KMD matches Adrenalin 26.12.1 ADL natively — remove stale unsigned OD8 Bridge files!
      foreach ($stale in @('atiadlxx.dll','atiadlxx_real.dll','atiadlxx_od8.dll')) {
        $sp = Join-Path $cnDir $stale
        if (Test-Path -LiteralPath $sp) { Remove-Item -LiteralPath $sp -Force -ErrorAction SilentlyContinue }
      }
      Write-Host (T '  [OK] Нативный ADL 26.12.1 активен.' '  [OK] Native ADL 26.12.1 active.') -ForegroundColor Green
    } elseif ($EnableBridge) {
      $bridgeDll = Join-Path $Od8SrcDir 'atiadlxx.dll'
      $od8Dll    = $nativeAdl64
      $realAdl   = Join-Path $Od8SrcDir 'atiadlxx_real.dll'
      if (-not (Test-Path -LiteralPath $realAdl)) { $realAdl = Join-Path $Adl26Dir 'atiadlxx.dll' }
      if ((Test-Path -LiteralPath $bridgeDll) -and (Test-Path -LiteralPath $od8Dll) -and (Test-Path -LiteralPath $realAdl)) {
        try {
          Safe-DeployDll $realAdl   (Join-Path $cnDir 'atiadlxx_real.dll')
          Safe-DeployDll $od8Dll    (Join-Path $cnDir 'atiadlxx_od8.dll')
          Safe-DeployDll $bridgeDll (Join-Path $cnDir 'atiadlxx.dll')
          $natVer = (Get-Item -LiteralPath $nativeAdl64).VersionInfo.FileVersion
          Write-Host (T "  [OK] Split-ADL + CNext OD8 Bridge установлены (System32 = родной WHQL $natVer, Adrenalin 26.12.1)." "  [OK] Split-ADL + CNext OD8 Bridge deployed (System32 = native WHQL $natVer, Adrenalin 26.12.1).") -ForegroundColor Green
        } catch {
          Write-Host ("  [WARN] CNext OD8 Bridge: " + $_.Exception.Message) -ForegroundColor Yellow
        }
      }
    } else {
      foreach ($stale in @('atiadlxx.dll','atiadlxx_real.dll','atiadlxx_od8.dll')) {
        $sp = Join-Path $cnDir $stale
        if (Test-Path -LiteralPath $sp) { Remove-Item -LiteralPath $sp -Force -ErrorAction SilentlyContinue }
      }
      Write-Host (T '  [OK] CNext OD8 Bridge отключён (строгий режим: 0 неподписанных файлов).' '  [OK] CNext OD8 Bridge disabled (strict mode: 0 unsigned files).') -ForegroundColor Yellow
    }
  }

  # Unlock Performance -> Tuning & WattMan UI ONLY on BC-160 / native 26.11.2 adapters!
  # NEVER overwrite ReleaseVersion on a parallel secondary AMD GPU running another WHQL version (breaks its amdgcf.dat hash -> Code 43!).
  foreach ($adItem in @(Get-AmdAdapters)) {
    if ($adItem -and (Test-Path -LiteralPath $adItem.PSPath)) {
      if (-not ($adItem.IsBc160 -or $adItem.DriverVer -like '32.0.21045.*')) { continue }
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'BuildConfigType'              -Type DWord  -Value 0 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'Distribution'                 -Type String -Value 'Crimson' -ErrorAction SilentlyContinue
      Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'FireproSoftwareEdition'    -ErrorAction SilentlyContinue
      Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'FireproSoftwareVersion'    -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'Edition'                      -Type String -Value 'Adrenalin' -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'RadeonSoftwareEdition'        -Type String -Value 'AMD Software: Adrenalin Edition' -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'RadeonSoftwareVersion'        -Type String -Value $SwVersion -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'ReleaseVersion'               -Type String -Value $RelVersion -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_SoftwareOverdriveSupport' -Type DWord  -Value 1 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'wattman_ui_component_na'      -Type String -Value 'false' -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'gpu_od_runtime_component_na'  -Type String -Value 'false' -ErrorAction SilentlyContinue
      if ($adItem.IsBc160) {
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableWorkstation'         -Type DWord  -Value 1 -ErrorAction SilentlyContinue
      }
    }
  }
}

function Unlock-ReLiveRegistry {
  $allAmd = @(Get-AmdAdapters)
  $targets = @(
    'HKLM:\SYSTEM\CurrentControlSet\Services\amduw23g-206915-0f6fb46c',
    'HKLM:\SYSTEM\CurrentControlSet\Services\amduw23g-206089-9b4af6e9',
    'HKLM:\SYSTEM\CurrentControlSet\Services\amdwddmg',
    'HKLM:\SYSTEM\CurrentControlSet\Services\amduw23g',
    'HKLM:\SYSTEM\CurrentControlSet\Services\amdkmdag',
    'HKLM:\SYSTEM\CurrentControlSet\Services\amdkmdap'
  )
  foreach ($adItem in $allAmd) { if ($adItem.PSPath) { $targets += $adItem.PSPath } }
  foreach ($t in ($targets | Select-Object -Unique)) {
    if (Test-Path -LiteralPath $t) {
      Set-ItemProperty -LiteralPath $t -Name '091577a6-b219-4adf-a77f-9effa5a8dbf2' -Type DWord -Value 1 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $t -Name 'e8bed19f-7926-4b69-bba7-9a561c53da2b' -Type DWord -Value 1 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $t -Name 'd2e66d21-a02c-49b5-bf8e-48aba154b71d' -Type DWord -Value 1 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $t -Name 'EnableReLiveOnHGLD'                   -Type DWord -Value 1 -ErrorAction SilentlyContinue
    }
  }
  foreach ($adItem in $allAmd) {
    if ($adItem -and (Test-Path -LiteralPath $adItem.PSPath)) {
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_DVRSupport'           -Type DWord  -Value 1       -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_EnableDesktopTexture' -Type DWord  -Value 1       -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DVRInstallEligible'       -Type DWord  -Value 1       -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'dvr_ui_component_na'      -Type String -Value 'false' -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'dvr_runtime_component_na' -Type String -Value 'false' -ErrorAction SilentlyContinue
      if ($adItem.IsBc160) {
        # Native Anti-Lag 2 Latency Monitor hotkey (Alt+Shift+L = 0x10124C) & DeLag component flags
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'KMD_DeLagIndicatorHotKey'          -Type DWord  -Value 0x0010124C -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'powermanagement_delag_component_na' -Type String -Value 'false'    -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'MLSR1_0_NA'                         -Type String -Value 'false'    -ErrorAction SilentlyContinue
        $dxcKey = Join-Path $adItem.PSPath 'UMD\DXC'
        if (-not (Test-Path -LiteralPath $dxcKey)) { New-Item -Path $dxcKey -Force | Out-Null }
        Set-ItemProperty -LiteralPath $dxcKey -Name 'AllowDelag' -Type String -Value '1' -ErrorAction SilentlyContinue
      }
    }
  }
  foreach ($cnKey in @('HKLM:\SOFTWARE\AMD\CN', 'HKCU:\Software\AMD\CN')) {
    if (-not (Test-Path -LiteralPath $cnKey)) { New-Item -Path $cnKey -Force | Out-Null }
    Set-ItemProperty -LiteralPath $cnKey -Name 'dvr_ui_component_na'      -Type String -Value 'false' -ErrorAction SilentlyContinue
    Set-ItemProperty -LiteralPath $cnKey -Name 'dvr_runtime_component_na' -Type String -Value 'false' -ErrorAction SilentlyContinue
    Set-ItemProperty -LiteralPath $cnKey -Name 'AllowRSOverlay'           -Type String -Value 'true'  -ErrorAction SilentlyContinue
    Set-ItemProperty -LiteralPath $cnKey -Name 'ShowRSOverlay'            -Type String -Value 'true'  -ErrorAction SilentlyContinue
    Set-ItemProperty -LiteralPath $cnKey -Name 'EnableReLiveOnHGLD'       -Type DWord  -Value 1       -ErrorAction SilentlyContinue
    if ($cnKey -eq 'HKLM:\SOFTWARE\AMD\CN') {
      # Native Adrenalin System Lag / Anti-Lag 2 latency metric override
      Set-ItemProperty -LiteralPath $cnKey -Name 'forceDelagNextSupport'        -Type DWord  -Value 1       -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $cnKey -Name 'MLSR1_0_NA'                   -Type String -Value 'false' -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $cnKey -Name 'MLSR_HYPR_TUNE_UI_SUPPORT_NA' -Type String -Value 'false' -ErrorAction SilentlyContinue
    }
    foreach ($stale in @('CNVersion','DriverVersion','RSXDriverVersion','OldReleaseVersion','WizardProfileReleaseVer','LastRecoveryCount','LastRecoveryTime')) {
      Remove-ItemProperty -LiteralPath $cnKey -Name $stale -ErrorAction SilentlyContinue
    }
  }
  $perfKey = 'HKLM:\SOFTWARE\AMD\CN\Performance'
  if (-not (Test-Path -LiteralPath $perfKey)) { New-Item -Path $perfKey -Force | Out-Null }
  if ($null -eq (Get-ItemProperty -LiteralPath $perfKey -Name 'RecordSystemLag' -ErrorAction SilentlyContinue).RecordSystemLag) {
    Set-ItemProperty -LiteralPath $perfKey -Name 'RecordSystemLag' -Type DWord -Value 681 -ErrorAction SilentlyContinue
  }
  if ($null -eq (Get-ItemProperty -LiteralPath $perfKey -Name 'RecordRenderLatency' -ErrorAction SilentlyContinue).RecordRenderLatency) {
    Set-ItemProperty -LiteralPath $perfKey -Name 'RecordRenderLatency' -Type DWord -Value 681 -ErrorAction SilentlyContinue
  }
  foreach ($dvrKey in @('HKLM:\SOFTWARE\AMD\DVR', 'HKCU:\Software\AMD\DVR')) {
    if (-not (Test-Path -LiteralPath $dvrKey)) { New-Item -Path $dvrKey -Force | Out-Null }
    Set-ItemProperty -LiteralPath $dvrKey -Name 'DvrEnabled'              -Type DWord -Value 1 -ErrorAction SilentlyContinue
    Set-ItemProperty -LiteralPath $dvrKey -Name 'DesktopRecordingEnabled' -Type DWord -Value 0 -ErrorAction SilentlyContinue
    Set-ItemProperty -LiteralPath $dvrKey -Name 'DDAccepted'              -Type DWord -Value 1 -ErrorAction SilentlyContinue
  }
}

function Remove-ConflictingAmdMsi([string]$DisplayPattern) {
  $roots = @(
    'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*',
    'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*'
  )
  foreach ($item in (Get-ItemProperty -Path $roots -ErrorAction SilentlyContinue | Where-Object { $_.DisplayName -match $DisplayPattern })) {
    $guid = ''
    if ($item.PSChildName -match '^\{[0-9A-Fa-f-]+\}$') { $guid = $item.PSChildName }
    elseif ($item.UninstallString -match '(\{[0-9A-Fa-f-]+\})') { $guid = $Matches[1] }
    if ($guid) {
      Write-Host ("    Removing conflicting MSI: {0} ({1})..." -f $item.DisplayName, $guid) -ForegroundColor Yellow
      Start-Process -FilePath 'msiexec.exe' -ArgumentList @('/x', $guid, '/qn', 'REBOOT=ReallySuppress') -Wait -PassThru | Out-Null
    }
  }
}

function Ensure-OpenClRuntime {
  $sys32 = "$env:SystemRoot\System32"
  $sys64 = "$env:SystemRoot\SysWOW64"
  $sysOcl64 = Join-Path $sys32 'OpenCL.dll'
  $sysOcl32 = Join-Path $sys64 'OpenCL.dll'

  # Stage official Microsoft WHQL SoftwareComponents (amdocl / amdxe / amdwin)
  foreach ($subInf in @(
    (Join-Path $Kmd26112Dir 'amdocl\amdocl.inf'),
    (Join-Path $Kmd26112Dir 'amdxe\amdxe.inf'),
    (Join-Path $Kmd26112Dir 'amdwin\amdwin-u0206915.inf')
  )) {
    if (Test-Path -LiteralPath $subInf) {
      try { Start-Process -FilePath $PnpExe -ArgumentList @('/add-driver', "`"$subInf`"", '/install') -Wait -PassThru -NoNewWindow | Out-Null } catch {}
    }
  }

  $dsRoot = "$env:SystemRoot\System32\DriverStore\FileRepository"
  $oclDir = Get-ChildItem -LiteralPath $dsRoot -Directory -Filter 'amdocl.inf_amd64_*' -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
  $oclSrcDir = if (Test-Path -LiteralPath (Join-Path $Kmd26112Dir 'amdocl\amd_comgr_2.dll')) {
    Join-Path $Kmd26112Dir 'amdocl'
  } elseif ($oclDir) {
    $oclDir.FullName
  } else { $null }

  # SoftwareComponent SWC\AMDOCL-25.10 does not execute CopyFiles on non-listed PCI DEV_7360 after clean DDU.
  # Explicitly deploy ALL official signed [OCL.System32] & [OCL.Syswow64] runtime files (especially amd_comgr_2.dll / amd_comgr32.dll!).
  if ($oclSrcDir) {
    if (-not (Test-Path -LiteralPath $sysOcl64)) {
      $src64 = Join-Path $oclSrcDir 'amd_opencl64.dll'
      if (Test-Path -LiteralPath $src64) {
        Copy-Item -LiteralPath $src64 -Destination $sysOcl64 -Force -ErrorAction SilentlyContinue
        Write-Host (T '  [OK] Установлен System32\OpenCL.dll.' '  [OK] Restored System32\OpenCL.dll.') -ForegroundColor Green
      }
    }
    if (-not (Test-Path -LiteralPath $sysOcl32)) {
      $src32 = Join-Path $oclSrcDir 'amd_opencl32.dll'
      if (Test-Path -LiteralPath $src32) {
        Copy-Item -LiteralPath $src32 -Destination $sysOcl32 -Force -ErrorAction SilentlyContinue
        Write-Host (T '  [OK] Установлен SysWOW64\OpenCL.dll.' '  [OK] Restored SysWOW64\OpenCL.dll.') -ForegroundColor Green
      }
    }
    $oclSys32Files = @(
      'amd_comgr_2.dll',
      'amdmmcl.dll',
      'amdmmcl6.dll',
      'amdhip64_6.dll',
      'hiprt0200064.dll',
      'hiprt02000_amd.hipfb',
      'oro_compiled_kernels.hipfb',
      'clinfo.exe'
    )
    $copiedOcl = 0
    foreach ($fn in $oclSys32Files) {
      $sp = Join-Path $oclSrcDir $fn
      $dp = Join-Path $sys32 $fn
      if (Test-Path -LiteralPath $sp) {
        $need = (-not (Test-Path -LiteralPath $dp)) -or ((Get-Item -LiteralPath $sp).Length -ne (Get-Item -LiteralPath $dp -ErrorAction SilentlyContinue).Length)
        if ($need) {
          try { Copy-Item -LiteralPath $sp -Destination $dp -Force -ErrorAction Stop; $copiedOcl++ } catch {}
        }
      }
    }
    $comgr32Src = Join-Path $oclSrcDir 'amd_comgr32.dll'
    $comgr32Dst = Join-Path $sys64 'amd_comgr32.dll'
    if (Test-Path -LiteralPath $comgr32Src) {
      $need32 = (-not (Test-Path -LiteralPath $comgr32Dst)) -or ((Get-Item -LiteralPath $comgr32Src).Length -ne (Get-Item -LiteralPath $comgr32Dst -ErrorAction SilentlyContinue).Length)
      if ($need32) {
        try { Copy-Item -LiteralPath $comgr32Src -Destination $comgr32Dst -Force -ErrorAction Stop; $copiedOcl++ } catch {}
      }
    }
    if ($copiedOcl -gt 0) {
      Write-Host (T ("  [OK] Установлены компоненты OpenCL/HIP ({0} файлов)." -f $copiedOcl) ("  [OK] Deployed OpenCL/HIP runtime components ({0} files)." -f $copiedOcl)) -ForegroundColor Green
    }
  }

  # Register Khronos OpenCL ICD vendor DLLs from newest DriverStore amdocl package AND bind adapter OpenCLDriverName keys
  try {
    $ocl64 = if ($oclDir) { Join-Path $oclDir.FullName 'amdocl64.dll' } else { $null }
    $ocl32 = if ($oclDir) { Join-Path $oclDir.FullName 'amdocl32.dll' } else { $null }
    if ($ocl64 -and (Test-Path -LiteralPath $ocl64)) {
      $vk64 = 'HKLM:\SOFTWARE\Khronos\OpenCL\Vendors'
      if (-not (Test-Path -LiteralPath $vk64)) { New-Item -Path $vk64 -Force | Out-Null }
      $ri = Get-Item -LiteralPath $vk64 -ErrorAction SilentlyContinue
      if ($ri) { foreach ($vn in @($ri.GetValueNames())) { if ($vn -match 'amdocl64\.dll' -and $vn -ne $ocl64) { Remove-ItemProperty -LiteralPath $vk64 -Name $vn -ErrorAction SilentlyContinue } } }
      Set-ItemProperty -LiteralPath $vk64 -Name $ocl64 -Type DWord -Value 0 -Force -ErrorAction SilentlyContinue
    }
    if ($ocl32 -and (Test-Path -LiteralPath $ocl32)) {
      $vk32 = 'HKLM:\SOFTWARE\WOW6432Node\Khronos\OpenCL\Vendors'
      if (-not (Test-Path -LiteralPath $vk32)) { New-Item -Path $vk32 -Force | Out-Null }
      $ri32 = Get-Item -LiteralPath $vk32 -ErrorAction SilentlyContinue
      if ($ri32) { foreach ($vn in @($ri32.GetValueNames())) { if ($vn -match 'amdocl32\.dll' -and $vn -ne $ocl32) { Remove-ItemProperty -LiteralPath $vk32 -Name $vn -ErrorAction SilentlyContinue } } }
      Set-ItemProperty -LiteralPath $vk32 -Name $ocl32 -Type DWord -Value 0 -Force -ErrorAction SilentlyContinue
    }
    foreach ($adItem in @(Get-AmdAdapters)) {
      if ($adItem -and (Test-Path -LiteralPath $adItem.PSPath) -and ($adItem.IsBc160 -or $adItem.DriverVer -like '32.0.21045.*')) {
        if ($ocl64 -and (Test-Path -LiteralPath $ocl64)) {
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'OpenCLDriverName' -Type MultiString -Value @($ocl64) -ErrorAction SilentlyContinue
        }
        if ($ocl32 -and (Test-Path -LiteralPath $ocl32)) {
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'OpenCLDriverNameWow' -Type MultiString -Value @($ocl32) -ErrorAction SilentlyContinue
        }
      }
    }
  } catch {}
}

function Ensure-VulkanRuntime {
  $sys32 = "$env:SystemRoot\System32"
  $sys64 = "$env:SystemRoot\SysWOW64"
  $dsRoot = "$env:SystemRoot\System32\DriverStore\FileRepository"
  $kmdDir = Get-ChildItem -LiteralPath $dsRoot -Directory -Filter 'u0206915.inf_amd64_*' -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
  $binDir = if ($kmdDir -and (Test-Path -LiteralPath (Join-Path $kmdDir.FullName 'B026884\amd-vulkan64.json'))) {
    Join-Path $kmdDir.FullName 'B026884'
  } elseif (Test-Path -LiteralPath (Join-Path $Kmd26112Dir 'B026884\amd-vulkan64.json')) {
    Join-Path $Kmd26112Dir 'B026884'
  } else { $null }
  if (-not $binDir) { return }

  # Fail-safe copy of official signed Vulkan loader DLLs if missing after DDU
  $vk64Src = Join-Path $binDir 'vulkan64.dll'
  $vk32Src = Join-Path $binDir 'vulkan32.dll'
  $copiedVk = 0
  if (Test-Path -LiteralPath $vk64Src) {
    foreach ($dstName in @('vulkan-1.dll', 'vulkan-1-999-0-0-0.dll')) {
      $dp = Join-Path $sys32 $dstName
      if (-not (Test-Path -LiteralPath $dp)) {
        try { Copy-Item -LiteralPath $vk64Src -Destination $dp -Force -ErrorAction Stop; $copiedVk++ } catch {}
      }
    }
  }
  if (Test-Path -LiteralPath $vk32Src) {
    foreach ($dstName in @('vulkan-1.dll', 'vulkan-1-999-0-0-0.dll')) {
      $dp = Join-Path $sys64 $dstName
      if (-not (Test-Path -LiteralPath $dp)) {
        try { Copy-Item -LiteralPath $vk32Src -Destination $dp -Force -ErrorAction Stop; $copiedVk++ } catch {}
      }
    }
  }
  if ($copiedVk -gt 0) {
    Write-Host (T ("  [OK] Восстановлен загрузчик Vulkan ({0} файлов)." -f $copiedVk) ("  [OK] Restored Vulkan loader ({0} files)." -f $copiedVk)) -ForegroundColor Green
  }

  # Ensure adapter Vulkan ICD JSON pointers exist and point to DriverStore
  $vkJson64 = Join-Path $binDir 'amd-vulkan64.json'
  $vkJson32 = Join-Path $binDir 'amd-vulkan32.json'
  if ((Test-Path -LiteralPath $vkJson64) -and (Test-Path -LiteralPath $vkJson32)) {
    foreach ($adItem in @(Get-AmdAdapters)) {
      if ($adItem -and (Test-Path -LiteralPath $adItem.PSPath) -and ($adItem.IsBc160 -or $adItem.DriverVer -like '32.0.21045.*')) {
        $curProps = Get-ItemProperty -LiteralPath $adItem.PSPath -ErrorAction SilentlyContinue
        if (-not $curProps.VulkanDriverName -or (-not (Test-Path -LiteralPath ([string]$curProps.VulkanDriverName)))) {
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'VulkanDriverName'     -Type String -Value $vkJson64 -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'VulkanImplicitLayers' -Type String -Value $vkJson64 -ErrorAction SilentlyContinue
        }
        if (-not $curProps.VulkanDriverNameWow -or (-not (Test-Path -LiteralPath ([string]$curProps.VulkanDriverNameWow)))) {
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'VulkanDriverNameWow'     -Type String -Value $vkJson32 -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'VulkanImplicitLayersWow' -Type String -Value $vkJson32 -ErrorAction SilentlyContinue
        }
      }
    }
  }
}

function Set-Bc160FriendlyName([string]$DisplayName = 'AMD BC-160') {
  try {
    Ensure-WhqlSetupApiType
    $cnt = [Bc160WhqlBind]::SetBc160FriendlyName($DisplayName)
    $bc = Find-Bc160Adapter
    if ($bc -and (Test-Path -LiteralPath $bc.PSPath)) {
      Set-ItemProperty -LiteralPath $bc.PSPath -Name 'DriverDesc' -Type String -Value $DisplayName -ErrorAction SilentlyContinue
      $utf16 = [System.Text.Encoding]::Unicode.GetBytes($DisplayName + "`0")
      Set-ItemProperty -LiteralPath $bc.PSPath -Name 'HardwareInformation.AdapterString' -Type Binary -Value $utf16 -ErrorAction SilentlyContinue
    }
    if ($cnt -gt 0) {
      Write-Host (T "  [OK] Имя адаптера: $DisplayName." "  [OK] Adapter name: $DisplayName.") -ForegroundColor Green
    }
  } catch {
    Write-Host ("  [WARN] Set-Bc160FriendlyName: " + $_.Exception.Message) -ForegroundColor Yellow
  }
}

function Install-Adrenalin26112AndTuning([bool]$EnableOd8Bridge = $true, [switch]$SkipLaunch) {
  Ensure-OpenClRuntime
  Ensure-VulkanRuntime
  Set-Bc160FriendlyName 'AMD BC-160'
  if (-not (Test-Path -LiteralPath (Join-Path $AdrenalinDir 'ccc-next64.msi'))) {
    Write-Host (T "  [ОШИБКА] Не найден ccc-next64.msi в $AdrenalinDir" "  [ERROR] Missing ccc-next64.msi in $AdrenalinDir") -ForegroundColor Red
    return
  }

  Get-Process -Name 'cncmd','RadeonSoftware','AMDRSServ','AMDRSSrcExt','AMDOW','amddow' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
  Start-Sleep -Milliseconds 800

  # Ensure VC++ x64 runtime
  $vcReg = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x64' -ErrorAction SilentlyContinue
  $vcExe = Join-Path $AdrenalinDir 'VC_redist.x64.exe'
  if ((-not $vcReg -or $vcReg.Installed -ne 1) -and (Test-Path -LiteralPath $vcExe)) {
    Write-Host (T '  Установка Visual C++ x64 Runtime...' '  Installing Visual C++ x64 Runtime...') -ForegroundColor Cyan
    Start-Process -FilePath $vcExe -ArgumentList '/install', '/quiet', '/norestart' -Wait | Out-Null
  }

  # Sync Adrenalin version & edition tags ONLY on BC-160 / native 26.11.2 adapters (preserve parallel secondary GPU ReleaseVersion!)
  foreach ($adItem in @(Get-AmdAdapters)) {
    if ($adItem -and (Test-Path -LiteralPath $adItem.PSPath)) {
      if (-not ($adItem.IsBc160 -or $adItem.DriverVer -like '32.0.21045.*')) { continue }
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'BuildConfigType'       -Type DWord  -Value 0 -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'Distribution'          -Type String -Value 'Crimson' -ErrorAction SilentlyContinue
      Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'FireproSoftwareEdition' -ErrorAction SilentlyContinue
      Remove-ItemProperty -LiteralPath $adItem.PSPath -Name 'FireproSoftwareVersion' -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'Edition'               -Type String -Value 'Adrenalin' -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'RadeonSoftwareEdition' -Type String -Value 'AMD Software: Adrenalin Edition' -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'RadeonSoftwareVersion' -Type String -Value $SwVersion -ErrorAction SilentlyContinue
      Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'ReleaseVersion'        -Type String -Value $RelVersion -ErrorAction SilentlyContinue
      if ($adItem.IsBc160) {
        Set-ItemProperty -LiteralPath $adItem.PSPath -Name 'DisableWorkstation'  -Type DWord  -Value 1 -ErrorAction SilentlyContinue
      }
    }
  }

  # Copy MSIs to pure ASCII temp folder so Cyrillic paths never break msiexec
  $tmpMsi = Join-Path $CustomRoot 'TempMSI'
  if (Test-Path -LiteralPath $tmpMsi) { Remove-Item -LiteralPath $tmpMsi -Recurse -Force -ErrorAction SilentlyContinue }
  New-Item -ItemType Directory -Path $tmpMsi -Force | Out-Null
  Copy-Item -LiteralPath (Join-Path $AdrenalinDir 'ccc-next64.msi') -Destination $tmpMsi -Force
  if (Test-Path -LiteralPath (Join-Path $AdrenalinDir 'amddvr64.msi')) {
    Copy-Item -LiteralPath (Join-Path $AdrenalinDir 'amddvr64.msi') -Destination $tmpMsi -Force
  }

  $cnMsi  = Join-Path $tmpMsi 'ccc-next64.msi'
  $dvrMsi = Join-Path $tmpMsi 'amddvr64.msi'

  # If previous MSI registration exists while HKLM\SOFTWARE\AMD\CN\InstallDir or AMDBranding is missing (breaks Desktop Context Menu!),
  # uninstall stale AMD Settings / DVR MSIs first so msiexec /i recreates every registry key and shell handler cleanly.
  $cnRegChk = Get-ItemProperty 'HKLM:\SOFTWARE\AMD\CN' -ErrorAction SilentlyContinue
  if (-not $cnRegChk -or -not $cnRegChk.InstallDir -or -not (Test-Path 'HKLM:\SOFTWARE\AMDBranding')) {
    Remove-ConflictingAmdMsi 'AMD Settings|AMD Software|Radeon Software|CCC|CNext|AMD DVR|ReLive'
  }

  Write-Host (T '  Установка Adrenalin 26.12.1 (ccc-next64.msi)...' '  Installing Adrenalin 26.12.1 (ccc-next64.msi)...') -ForegroundColor Green
  $p1 = Start-Process -FilePath 'msiexec.exe' -ArgumentList @('/i', "`"$cnMsi`"", 'LAUNCHED_FROM_CIM=1', 'REBOOT=ReallySuppress', 'MSIFASTINSTALL=3', '/passive') -Wait -PassThru
  if ($p1.ExitCode -eq 1638) {
    Remove-ConflictingAmdMsi 'AMD Settings|AMD Software|Radeon Software|CCC|CNext'
    $p1 = Start-Process -FilePath 'msiexec.exe' -ArgumentList @('/i', "`"$cnMsi`"", 'LAUNCHED_FROM_CIM=1', 'REBOOT=ReallySuppress', 'MSIFASTINSTALL=3', '/passive') -Wait -PassThru
  }
  Write-Host ("  ccc-next64.msi: {0}" -f $p1.ExitCode) -ForegroundColor $(if ($p1.ExitCode -in 0, 3010){'Green'} else {'Red'})

  if (Test-Path -LiteralPath $dvrMsi) {
    Write-Host (T '  Установка ReLive (amddvr64.msi)...' '  Installing ReLive (amddvr64.msi)...') -ForegroundColor Green
    $p2 = Start-Process -FilePath 'msiexec.exe' -ArgumentList @('/i', "`"$dvrMsi`"", 'LAUNCHED_FROM_CIM=1', 'REBOOT=ReallySuppress', 'MSIFASTINSTALL=3', '/passive') -Wait -PassThru
    if ($p2.ExitCode -eq 1638) {
      Remove-ConflictingAmdMsi 'AMD DVR|ReLive'
      $p2 = Start-Process -FilePath 'msiexec.exe' -ArgumentList @('/i', "`"$dvrMsi`"", 'LAUNCHED_FROM_CIM=1', 'REBOOT=ReallySuppress', 'MSIFASTINSTALL=3', '/passive') -Wait -PassThru
    }
    Write-Host ("  amddvr64.msi: {0}" -f $p2.ExitCode) -ForegroundColor $(if ($p2.ExitCode -in 0, 3010){'Green'} else {'Yellow'})
  }
  Remove-Item -LiteralPath $tmpMsi -Recurse -Force -ErrorAction SilentlyContinue

  # Remove conflicting legacy WVR64 OpenVR hook if present (fixes Steam Link / Virtual Desktop)
  try {
    $unregCmd = 'C:\Program Files\AMD\WVR\OpenVR\bin\win64\unregisterdriver.cmd'
    if (Test-Path -LiteralPath $unregCmd) {
      Start-Process -FilePath 'cmd.exe' -ArgumentList @('/c', "`"$unregCmd`"") -Wait -NoNewWindow -ErrorAction SilentlyContinue | Out-Null
    }
    Remove-ConflictingAmdMsi 'AMD Wireless VR|WVR64|AMD WVR64'
  } catch {}

  Sync-AdlAndTuningBridge -EnableBridge:$EnableOd8Bridge
  Unlock-ReLiveRegistry

  # Set Adrenalin UI language matching installer language
  try {
    $cnUserKey = 'HKCU:\Software\AMD\CN'
    if (-not (Test-Path -LiteralPath $cnUserKey)) { New-Item -Path $cnUserKey -Force | Out-Null }
    $qmName = if ($script:UiLang -eq 'ru') { 'CNext_ru_RU.qm' } else { 'CNext_en_US.qm' }
    Set-ItemProperty -LiteralPath $cnUserKey -Name 'LastUsedQmFileName' -Type String -Value $qmName -ErrorAction SilentlyContinue
  } catch {}

  try {
    $eeuAdr = Get-Service -Name 'AMD External Events Utility' -ErrorAction SilentlyContinue
    if ($eeuAdr) {
      if ($eeuAdr.StartType -ne 'Automatic') { Set-Service -Name $eeuAdr.Name -StartupType Automatic -ErrorAction SilentlyContinue }
      if ($eeuAdr.Status -ne 'Running') { Start-Service -Name $eeuAdr.Name -ErrorAction SilentlyContinue }
    }
  } catch {}
  Get-Process -Name 'cncmd','RadeonSoftware' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
  Start-Sleep -Milliseconds 500
  if (-not $SkipLaunch) {
    $rsExe = 'C:\Program Files\AMD\CNext\CNext\RadeonSoftware.exe'
    if (Test-Path -LiteralPath $rsExe) {
      Write-Host (T '  Запуск AMD Software: Adrenalin Edition 26.12.1...' '  Launching AMD Software: Adrenalin Edition 26.12.1...') -ForegroundColor Green
      Start-Process -FilePath 'explorer.exe' -ArgumentList "`"$rsExe`""
    }
  } else {
    Write-Host (T '  [OK] Adrenalin 26.12.1 установлен.' '  [OK] Adrenalin 26.12.1 installed.') -ForegroundColor Green
  }
}

function Install-Am5BootWakeTask {
  $wakeScript = "$env:SystemRoot\System32\BC160_AM5_BootWake.ps1"
  $taskName = 'BC160_AM5_BootWake'
  $wakeLines = @(
    '$log = "$env:SystemRoot\Temp\BC160_AM5_BootWake.log"',
    '$pnp = "$env:SystemRoot\System32\pnputil.exe"',
    '$ts = Get-Date -Format "yyyy-MM-dd HH:mm:ss"',
    'Add-Content -Path $log -Value "[$ts] BootWake started"',
    'for ($i = 0; $i -lt 15; $i++) {',
    '  $igpu = Get-PnpDevice -Class Display -ErrorAction SilentlyContinue | Where-Object { $_.InstanceId -match "VEN_1002" -and $_.InstanceId -notmatch "DEV_7360" -and $_.Status -eq "OK" } | Select-Object -First 1',
    '  if ($igpu) { break }',
    '  Start-Sleep -Seconds 1',
    '}',
    'Start-Sleep -Seconds 2',
    '$bc = Get-PnpDevice -Class Display -ErrorAction SilentlyContinue | Where-Object { $_.InstanceId -match "DEV_7360" } | Select-Object -First 1',
    'if ($bc -and $bc.Status -ne "OK") {',
    '  & $pnp /restart-device $bc.InstanceId 2>&1 | Out-Null',
    '  Start-Sleep -Seconds 3',
    '  $bc2 = Get-PnpDevice -InstanceId $bc.InstanceId -ErrorAction SilentlyContinue',
    '  Add-Content -Path $log -Value ("[$ts] Restarted BC-160 -> Status={0} Problem={1}" -f $bc2.Status, $bc2.Problem)',
    '}'
  )
  [System.IO.File]::WriteAllText($wakeScript, ($wakeLines -join "`r`n"), (New-Object System.Text.UTF8Encoding($false)))
  $psExe64 = "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe"
  $action = New-ScheduledTaskAction -Execute $psExe64 -Argument "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$wakeScript`""
  $trigger = New-ScheduledTaskTrigger -AtStartup
  $principal = New-ScheduledTaskPrincipal -UserId 'NT AUTHORITY\SYSTEM' -LogonType ServiceAccount -RunLevel Highest
  $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable -ExecutionTimeLimit (New-TimeSpan -Minutes 2)
  Unregister-ScheduledTask -TaskName $taskName -Confirm:$false -ErrorAction SilentlyContinue
  Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Principal $principal -Settings $settings -Description 'Auto-wake AMD BC-160 on AM5 if cold boot shows Code 43' | Out-Null
  Write-Host "  [OK] BootWake task '$taskName' installed." -ForegroundColor Green
}

function Remove-Am5BootWakeTask {
  Unregister-ScheduledTask -TaskName 'BC160_AM5_BootWake' -Confirm:$false -ErrorAction SilentlyContinue
  $wakeScript = "$env:SystemRoot\System32\BC160_AM5_BootWake.ps1"
  if (Test-Path -LiteralPath $wakeScript) { Remove-Item -LiteralPath $wakeScript -Force -ErrorAction SilentlyContinue }
  Write-Host '  [OK] BootWake task removed.' -ForegroundColor Yellow
}

function Register-DesktopContextMenu([bool]$Enable = $true) {
  $shellKey = 'HKLM:\SOFTWARE\Classes\DesktopBackground\Shell\BC160Software'
  if (-not $Enable) {
    if (Test-Path -LiteralPath $shellKey) {
      Remove-Item -LiteralPath $shellKey -Recurse -Force -ErrorAction SilentlyContinue
    }
    Write-Host (T '  [OK] Пункт «AMD BC-160 Software» удалён из контекстного меню Рабочего стола.' '  [OK] Removed "AMD BC-160 Software" from Desktop context menu.') -ForegroundColor Yellow
    return
  }
  $exePath = Join-Path $CustomRoot 'BC160_Updater.exe'
  if (-not (Test-Path -LiteralPath $exePath)) { return }
  try {
    New-Item -Path $shellKey -Force | Out-Null
    Set-ItemProperty -LiteralPath $shellKey -Name '(Default)' -Value 'AMD BC-160 Software' -ErrorAction SilentlyContinue
    Set-ItemProperty -LiteralPath $shellKey -Name 'MUIVerb'   -Value 'AMD BC-160 Software' -ErrorAction SilentlyContinue
    Set-ItemProperty -LiteralPath $shellKey -Name 'Icon'      -Value "$exePath,0"          -ErrorAction SilentlyContinue
    Set-ItemProperty -LiteralPath $shellKey -Name 'Position'  -Value 'Top'                 -ErrorAction SilentlyContinue
    $cmdKey = Join-Path $shellKey 'command'
    New-Item -Path $cmdKey -Force | Out-Null
    Set-ItemProperty -LiteralPath $cmdKey -Name '(Default)' -Value "`"$exePath`"" -ErrorAction SilentlyContinue
  } catch {}
}

function Install-UpdaterApp([string]$EditionName = 'FSR4-Lite', [string]$KernelVer = '') {
  $src = $UpdaterSrc
  if (-not (Test-Path -LiteralPath $src)) { $src = Join-Path $PackRoot 'BC160_Updater.exe' }
  if (-not (Test-Path -LiteralPath $src)) { return }
  New-Item -ItemType Directory -Path $CustomRoot -Force | Out-Null
  $dst = Join-Path $CustomRoot 'BC160_Updater.exe'
  Get-Process -Name 'BC160_Updater' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
  Start-Sleep -Milliseconds 250
  Copy-Item -LiteralPath $src -Destination $dst -Force -ErrorAction SilentlyContinue
  if (Test-Path -LiteralPath $DiagScr) {
    Copy-Item -LiteralPath $DiagScr -Destination (Join-Path $CustomRoot 'Collect_BC160_Diagnostics.ps1') -Force -ErrorAction SilentlyContinue
  }
  # Keep a standalone copy of this script and Audio Unlocker inside C:\AMD_UMD_Custom so Tools & Verify always work from Desktop menu
  if (Test-Path -LiteralPath $PSCommandPath) {
    $dstPs1 = Join-Path $CustomRoot 'Install_BC160_WHQL_v3.0.ps1'
    if ($PSCommandPath -ne $dstPs1) {
      Copy-Item -LiteralPath $PSCommandPath -Destination $dstPs1 -Force -ErrorAction SilentlyContinue
    }
  }
  $audioSrcDir = Join-Path $PackRoot 'Tools\BC160-Audio-Unlocker'
  if (Test-Path -LiteralPath $audioSrcDir) {
    $audioDstDir = Join-Path $CustomRoot 'Tools\BC160-Audio-Unlocker'
    New-Item -ItemType Directory -Path $audioDstDir -Force | Out-Null
    Copy-Item -Path (Join-Path $audioSrcDir '*') -Destination $audioDstDir -Recurse -Force -ErrorAction SilentlyContinue
  }
  $staleFixesDir = Join-Path $CustomRoot 'Tools\GameFixes'
  if (Test-Path -LiteralPath $staleFixesDir) {
    Remove-Item -LiteralPath $staleFixesDir -Recurse -Force -ErrorAction SilentlyContinue
  }
  $validPackRoot = if ((Test-Path -LiteralPath (Join-Path $PackRoot 'BC160_Installer.exe')) -and (Test-Path -LiteralPath (Join-Path $PackRoot 'Data\KMD_26.12.1')) -and ($PackRoot.TrimEnd('\') -ne [IO.Path]::GetPathRoot($PackRoot).TrimEnd('\'))) { $PackRoot } else { '' }
  $verObj = [ordered]@{
    version = '4.2.8'
    edition      = $EditionName
    kernel       = $KernelVer
    umd          = $SwVersion
    install_dir  = $validPackRoot
    installed_at = (Get-Date -Format 'yyyy-MM-dd HH:mm:ss')
  }
  $verJson = $verObj | ConvertTo-Json -Depth 3
  [System.IO.File]::WriteAllText((Join-Path $CustomRoot 'installed_version.json'), $verJson, (New-Object System.Text.UTF8Encoding($false)))
  $null = & cmd.exe /c "schtasks.exe /create /tn BC160_Updater_Tray /tr `"`"$dst`" --tray`" /sc onlogon /rl highest /f >nul 2>&1"
  Register-DesktopContextMenu -Enable:$true
  try {
    $ws = New-Object -ComObject WScript.Shell
    $lnkPath = Join-Path "$env:ProgramData\Microsoft\Windows\Start Menu\Programs" 'AMD BC-160 Software.lnk'
    $sc = $ws.CreateShortcut($lnkPath)
    $sc.TargetPath = $dst
    $sc.WorkingDirectory = $CustomRoot
    $sc.Description = 'AMD BC-160 Software'
    $sc.Save()
  } catch {}
  try { Start-Process -FilePath $dst -ArgumentList '--tray' } catch {}
  Write-Host (T '  [OK] Установлен BC160_Updater.exe.' '  [OK] Installed BC160_Updater.exe.') -ForegroundColor Green
}

function Install-MorePowerTool {
  if (-not (Test-Path -LiteralPath $MptSrcExe)) {
    Write-Host (T "  [WARN] MorePowerTool_BC160.exe не найден в пакете: $MptSrcExe" "  [WARN] MorePowerTool_BC160.exe not found in package: $MptSrcExe") -ForegroundColor Yellow
    return
  }
  $mptDstDir = Join-Path $CustomRoot 'Tools\MorePowerTool'
  New-Item -ItemType Directory -Path $mptDstDir -Force | Out-Null
  $mptDst = Join-Path $mptDstDir 'MorePowerTool_BC160.exe'
  if ($MptSrcExe -ne $mptDst) {
    Copy-Item -LiteralPath $MptSrcExe -Destination $mptDst -Force -ErrorAction SilentlyContinue
  }
  try {
    $ws = New-Object -ComObject WScript.Shell
    foreach ($lnkDir in @((Get-DesktopPath), "$env:ProgramData\Microsoft\Windows\Start Menu\Programs")) {
      if ($lnkDir -and (Test-Path -LiteralPath $lnkDir)) {
        $lnk = Join-Path $lnkDir 'MorePowerTool (BC-160).lnk'
        $sc = $ws.CreateShortcut($lnk)
        $sc.TargetPath = $mptDst
        $sc.WorkingDirectory = $mptDstDir
        $sc.Description = 'MorePowerTool (patched for AMD BC-160 Navi 12)'
        $sc.Save()
      }
    }
  } catch {}
  Write-Host (T '  [OK] Установлен MorePowerTool.' '  [OK] Installed MorePowerTool.') -ForegroundColor Green
}

function Invoke-AudioUnlocker {
  if (-not (Test-Path -LiteralPath $AudioToolBat)) {
    Write-Host (T "  [ОШИБКА] Не найден вшитый анлокер звука: $AudioToolBat" "  [ERROR] Embedded Audio Unlocker not found: $AudioToolBat") -ForegroundColor Red
    return
  }
  Write-Host (T "`n[Звук Mini-DP] Запуск вшитого BC160-Audio-Unlocker (UEFI 1002:AB38, Secure Boot ON)..." "`n[Mini-DP Audio] Launching embedded BC160-Audio-Unlocker (UEFI 1002:AB38, Secure Boot ON)...") -ForegroundColor Cyan
  Start-Process -FilePath 'cmd.exe' -ArgumentList @('/c', "`"$AudioToolBat`"") -WorkingDirectory (Split-Path $AudioToolBat -Parent) -Wait
}

function Invoke-CleanAmdDrivers([string[]]$PreserveOemInfs = @()) {
  Write-Host (T "`n[Очистка] Удаление предыдущих драйверов AMD..." "`n[Clean Install] Removing previous AMD display drivers...") -ForegroundColor Yellow
  if ($PreserveOemInfs.Count -gt 0) {
    Write-Host (T ("  Сохраняется пакет GPU 2: " + ($PreserveOemInfs -join ', ')) ("  Preserving GPU 2 package: " + ($PreserveOemInfs -join ', '))) -ForegroundColor Cyan
  }

  # 1) Stop AMD display processes and services (chipset / Intel / NVIDIA untouched)
  Get-Process -Name 'BC160_FSR4_Tray','BC160_FSR4_Auto','RadeonSoftware','cncmd','AMDRSServ','AMDRSSrcExt','AMDOW','amddow','atieclxx','atiesrxx' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
  $autoExeClean = Join-Path $CustomRoot 'BC160_FSR4_Auto.exe'
  if (Test-Path -LiteralPath $autoExeClean) {
    try { Start-Process -FilePath $autoExeClean -ArgumentList '--remove-all' -WindowStyle Hidden -Wait -ErrorAction SilentlyContinue } catch {}
  }
  $null = & cmd.exe /c 'schtasks.exe /delete /tn BC160_FSR4_Tray /f >nul 2>&1'
  $null = & cmd.exe /c 'schtasks.exe /delete /tn BC160_FSR4_Auto /f >nul 2>&1'
  foreach ($svcName in @('AMD External Events Utility','AMD Crash Defender Service','AUEPLauncher')) {
    try { Stop-Service -Name $svcName -Force -ErrorAction SilentlyContinue } catch {}
  }
  Start-Sleep -Milliseconds 600

  # 1b) Uninstall Adrenalin / DVR MSI packages cleanly so fresh install recreates Desktop Context Menu & HKLM\SOFTWARE\AMD\CN\InstallDir
  Remove-ConflictingAmdMsi 'AMD Settings|AMD Software|Radeon Software|CCC|CNext|AMD DVR|ReLive'

  # 2) Uninstall & delete ALL AMD / Radeon.ID Display packages (Class GUID {4d36e968-...} ONLY!), respecting PreserveOemInfs
  $removedCount = 0
  try {
    $enumRaw = (& $PnpExe /enum-drivers 2>&1) -join "`n"
    foreach ($blk in ($enumRaw -split "(\r?\n){2,}")) {
      $isDisplay = ($blk -match '4d36e968-e325-11ce-bfc1-08002be10318')
      $isAmdDisp = ($blk -match 'Advanced Micro Devices|ATI Technologies|Radeon\.ID|Amernime|u0\d+\.inf|c0\d+\.inf|uwppair\.inf|msftwhql\.inf|msftproxy\.inf|amd-id')
      $isOrphanExt = ($blk -match 'Original Name:\s*amdwddme\.inf')
      if (($isDisplay -and $isAmdDisp) -or $isOrphanExt) {
        if ($blk -match '(oem\d+\.inf)') {
          $oem = $Matches[1]
          if ($PreserveOemInfs -contains $oem) {
            Write-Host ((T "  [Пропуск] Сохраняю активный пакет второй AMD: {0}" "  [Skip] Keeping active secondary AMD package: {0}") -f $oem) -ForegroundColor Cyan
            continue
          }
          $orig = if ($blk -match 'Original Name:\s*([^\r\n]+)') { $Matches[1].Trim() } else { '' }
          Write-Host ((T "  [Удаление] {0} ({1})..." "  [Remove] {0} ({1})...") -f $oem, $orig) -ForegroundColor DarkYellow
          & $PnpExe /delete-driver $oem /uninstall /force 2>&1 | Out-Null
          $removedCount++
        }
      }
    }
  } catch {}
  Write-Host (T ("  [OK] Удалено пакетов видеодрайвера AMD из DriverStore: {0}" -f $removedCount) ("  [OK] Removed AMD display DriverStore packages: {0}" -f $removedCount)) -ForegroundColor Green

  # 3) Remove stale AMD display software, old UMD/FSR4 assets, and shader caches (preserve C:\AMD_UMD_Custom\Backups!)
  $wipeDirs = @(
    'C:\Program Files\AMD\CNext',
    'C:\Program Files\AMD\Performance Profile Client',
    (Join-Path $CustomRoot '26.11.2'),
    $TargetUmdDir,
    $Fsr4AssetsDir,
    "$env:LOCALAPPDATA\AMD\DxCache",
    "$env:LOCALAPPDATA\AMD\DxcCache",
    "$env:LOCALAPPDATA\AMD\GLCache",
    "$env:LOCALAPPDATA\AMD\VkCache",
    "$env:LOCALAPPDATA\AMD\CN",
    "$env:ProgramData\AMD\CN"
  )
  foreach ($wd in $wipeDirs) {
    if ($wd -and (Test-Path -LiteralPath $wd)) {
      Remove-Item -LiteralPath $wd -Recurse -Force -ErrorAction SilentlyContinue
    }
  }

  # 4) Clean stale AMD Adrenalin / BC-160 SPPT / DCEVM registry leftovers on AMD Display class keys
  foreach ($rk in @('HKLM:\SOFTWARE\AMD\CN','HKLM:\SOFTWARE\AMD\DVR','HKCU:\Software\AMD\CN')) {
    if (Test-Path -LiteralPath $rk) { Remove-Item -LiteralPath $rk -Recurse -Force -ErrorAction SilentlyContinue }
  }
  foreach ($adItem in @(Get-AmdAdapters)) {
    if ($adItem -and (Test-Path -LiteralPath $adItem.PSPath)) {
      foreach ($pName in @('PP_PhmSoftPowerPlayTable','KMD_EnableDceVmSupport','KMD_HybridGraphicsSupport','KMD_HybridGraphicsLocalDisplaySupport')) {
        Remove-ItemProperty -LiteralPath $adItem.PSPath -Name $pName -ErrorAction SilentlyContinue
      }
    }
  }

  Purge-EacLeftovers -RemoveOd8Bridge
  try { & $PnpExe /scan-devices 2>&1 | Out-Null } catch {}
  Start-Sleep -Seconds 1
  Write-Host (T '  [OK] Чистая очистка старых драйверов AMD завершена!' '  [OK] Clean AMD display driver removal complete!') -ForegroundColor Green
}

function Invoke-FullInstall([switch]$ForceManualKernel, [switch]$ForceReinstallKmd, [switch]$CleanInstall) {
  $logPath = Join-Path (Get-DesktopPath) ("BC160_WHQL_v4_Install_{0}.log" -f (Get-Date -Format 'yyyyMMdd_HHmmss'))
  try { Start-Transcript -Path $logPath -Force | Out-Null } catch {}

  try {
    $plan = Resolve-AutoKernel -ForceManual:$ForceManualKernel
    $kdef = $plan.Kdef
    $isAm5Active = ($kdef.IsAm5 -and $plan.InstallIgpu -and ($plan.ApuInfo.Kind -eq 'AM5' -or $plan.Topology.OnAm5))
    $infPath = Get-KernelInfPath $kdef
    if (-not $infPath) {
      Write-Host (T "`n[ОШИБКА] Не найден INF для $($kdef.Id) в папке: $($kdef.InfDir)" "`n[ERROR] Missing INF for $($kdef.Id) in: $($kdef.InfDir)") -ForegroundColor Red
      return
    }

    # Verify untouched Microsoft WHQL catalog signature
    $catPath = [IO.Path]::ChangeExtension($infPath, '.cat')
    if (Test-Path -LiteralPath $catPath) {
      $catSig = Get-AuthenticodeSignature -LiteralPath $catPath -ErrorAction SilentlyContinue
      $catCn  = if ($catSig -and $catSig.SignerCertificate) { ($catSig.SignerCertificate.Subject -replace '.*CN=([^,]+).*','$1') } else { '?' }
      Write-Host ((T "`n[Проверка подписи] {0} -> Status={1} | Signer={2}" "`n[Signature] {0} -> Status={1} | Signer={2}") -f (Split-Path $catPath -Leaf), $catSig.Status, $catCn) -ForegroundColor $(if ($catSig.Status -eq 'Valid' -and $catCn -match 'Microsoft') {'Green'} else {'Red'})
    }

    $bcNow = Find-Bc160Adapter
    $alreadySameKmd = (-not $CleanInstall) -and ($bcNow -and $bcNow.DriverVer -eq $kdef.Ver -and $bcNow.HasUmd)

    $preserveInfs = @()
    if ($plan.ApuInfo.Kind -ne 'None' -and (-not $plan.ApuInfo.IsNative26) -and (-not $plan.InstallIgpu) -and $plan.ApuInfo.InstanceId) {
      try {
        $secInf = (Get-PnpDeviceProperty -InstanceId $plan.ApuInfo.InstanceId -KeyName 'DEVPKEY_Device_DriverInfPath' -ErrorAction SilentlyContinue).Data
        if ($secInf -and $secInf -match '^oem\d+\.inf$') { $preserveInfs += $secInf }
      } catch {}
    }

    if ($CleanInstall) {
      Write-Host '[PROGRESS:10]'
      Invoke-CleanAmdDrivers -PreserveOemInfs $preserveInfs
      $ForceReinstallKmd = $true
    } else {
      Purge-EacLeftovers -KeepCustomUmd:$alreadySameKmd
    }

    $hasAmdSecond = ($plan.ApuInfo.Kind -ne 'None')
    Write-Host '[PROGRESS:15]'
    Ensure-DceVmMiniDpFix -SvcName $kdef.SvcName -DirectDpMode:$plan.DirectDpMode -HasAmdIgpu:$hasAmdSecond -PreBind

    # If secondary AMD GPU is NOT natively in 26.11.2 (AM4 Vega / RX Vega / RX 400-500 / R7-R9 / AM5 8000G / RX 7000+),
    # download & install its official WHQL driver from Microsoft Update Catalog in parallel!
    if ($plan.InstallIgpu -and $hasAmdSecond -and (-not $plan.ApuInfo.IsNative26)) {
      Write-Host '[PROGRESS:22]'
      $secOk = Install-SecondaryAmdFromMsCatalog $plan.ApuInfo
      if (-not $secOk) {
        Write-Host (T '  [INFO] Продолжаю установку основного WHQL 26.12.1 на BC-160 (вторую AMD можно доустановить позже с включённым интернетом).' '  [INFO] Continuing primary WHQL 26.12.1 install on BC-160 (secondary AMD can be installed later when online).') -ForegroundColor Yellow
      }
    }

    $disabledTemporarily = $false
    $instId = $null

    if (-not $ForceReinstallKmd -and $alreadySameKmd) {
      Write-Host (T "`n[1/5] Ядро WHQL $($kdef.Id) ($($kdef.Ver)) уже установлено." "`n[1/5] WHQL $($kdef.Id) ($($kdef.Ver)) already installed.") -ForegroundColor Green
      if ($kdef.NeedsGcf) { Patch-DriverStoreAmdGcf -ReleaseVer $RelVersion | Out-Null }
    } else {
      $autoInstallIgpu = ([bool]$plan.InstallIgpu -and [bool]$plan.ApuInfo.IsNative26)
      if ($autoInstallIgpu) {
        Write-Host (T "`n[1/5] Установка WHQL $($kdef.Id) в DriverStore и на GPU 2..." "`n[1/5] Staging WHQL $($kdef.Id) into DriverStore + GPU 2...") -ForegroundColor Cyan
        $pStage = Start-Process -FilePath $PnpExe -ArgumentList @('/add-driver', "`"$infPath`"", '/install') -Wait -PassThru -NoNewWindow
        if ($plan.ApuInfo.InstanceId) {
          $chkNatInf = ''
          try { $chkNatInf = [string](Get-PnpDeviceProperty -InstanceId $plan.ApuInfo.InstanceId -KeyName 'DEVPKEY_Device_DriverInfPath' -ErrorAction SilentlyContinue).Data } catch {}
          if (-not $chkNatInf -or $chkNatInf -match 'display\.inf') {
            Ensure-WhqlSetupApiType
            [bool]$nrNat = $false
            $rcNat = [Bc160WhqlBind]::InstallCompatibleWhqlByInstance($infPath, $plan.ApuInfo.InstanceId, [ref]$nrNat)
            if ($rcNat -eq 0) {
              Write-Host (T ("  [OK] GPU 2: {0}." -f [Bc160WhqlBind]::LastBoundDesc) ("  [OK] GPU 2: {0}." -f [Bc160WhqlBind]::LastBoundDesc)) -ForegroundColor Green
            }
          }
        }
      } else {
        Write-Host (T "`n[1/5] Добавление WHQL $($kdef.Id) в DriverStore..." "`n[1/5] Staging WHQL $($kdef.Id) into DriverStore...") -ForegroundColor Cyan
        $pStage = Start-Process -FilePath $PnpExe -ArgumentList @('/add-driver', "`"$infPath`"") -Wait -PassThru -NoNewWindow
      }
      Write-Host ("  pnputil: {0}" -f $pStage.ExitCode) -ForegroundColor $(if ($pStage.ExitCode -in 0, 259, 3010) {'Green'} else {'Yellow'})

      # Keep DriverStore amdgcf.dat 100% untouched stock BEFORE DiInstallDevice so u0206915.cat WHQL check passes with zero unsigned warning!
      # Patch-DriverStoreAmdGcf runs strictly AFTER DiInstallDevice (while DI_NEEDREBOOT defers driver start until reboot).
      if ($kdef.NeedsGcf) {
        Restore-StockDriverStoreAmdGcf | Out-Null
      }
      Ensure-DceVmMiniDpFix -SvcName $kdef.SvcName -DirectDpMode:$plan.DirectDpMode -HasAmdIgpu:$hasAmdSecond -PreBind

      Ensure-WhqlSetupApiType
      $instId = [Bc160WhqlBind]::FindBc160InstanceId()
      if ($instId -and (-not $plan.DirectDpMode)) {
        try {
          Disable-PnpDevice -InstanceId $instId -Confirm:$false -ErrorAction Stop | Out-Null
          Start-Sleep -Seconds 1
          $disabledTemporarily = $true
        } catch {}
      }

      Write-Host (T "`n[2/5] Привязка BC-160 к WHQL $($kdef.Id)..." "`n[2/5] Binding BC-160 to WHQL $($kdef.Id)...") -ForegroundColor Green
      $prefs = @('AMD Radeon RX 5600 XT', 'AMD Radeon RX 5700', 'AMD Radeon RX 5700 XT', 'AMD Radeon Pro W5700', 'AMD Radeon RX 5600M')
      [bool]$needReb = $false
      $rc = [Bc160WhqlBind]::InstallUntouchedWhql($infPath, $prefs, [ref]$needReb)
      if ($rc -ne 0) {
        if ($disabledTemporarily -and $instId) { try { Enable-PnpDevice -InstanceId $instId -Confirm:$false -ErrorAction SilentlyContinue | Out-Null } catch {} }
        Write-Host ("  [ERROR] SetupAPI failed (code {0}, Device={1})." -f $rc, [Bc160WhqlBind]::LastInstanceId) -ForegroundColor Red
        return
      }
      Write-Host ("  [OK] {0} -> {1} ({2})" -f [Bc160WhqlBind]::LastInstanceId, [Bc160WhqlBind]::LastBoundDesc, $kdef.Ver) -ForegroundColor Green
      if ($kdef.NeedsGcf) {
        $bcPost = Find-Bc160Adapter
        if ($bcPost -and (Test-Path -LiteralPath $bcPost.PSPath)) {
          Set-ItemProperty -LiteralPath $bcPost.PSPath -Name 'ReleaseVersion' -Type String -Value $RelVersion -ErrorAction SilentlyContinue
          Set-ItemProperty -LiteralPath $bcPost.PSPath -Name 'KMD_BackingStoreMgrEnabled' -Type DWord -Value 0 -ErrorAction SilentlyContinue
        }
        Patch-DriverStoreAmdGcf -ReleaseVer $RelVersion | Out-Null
      }
      Ensure-DceVmMiniDpFix -SvcName $kdef.SvcName -DirectDpMode:$plan.DirectDpMode -HasAmdIgpu:$hasAmdSecond
      Clear-ShaderCaches
      Start-Sleep -Seconds 1
    }

    Write-Host '[PROGRESS:45]'
    Write-Host (T "`n[3/5] Настройка параметров адаптера и SPPT..." "`n[3/5] Configuring adapter settings & SPPT...") -ForegroundColor Cyan
    Apply-PowerAndStabilityKnobs -IsAm5Kernel:$isAm5Active -DirectDpMode:$plan.DirectDpMode -HasAmdIgpu:$hasAmdSecond
    Set-Bc160FriendlyName 'AMD BC-160'
    Set-HybridMode -Enable:(-not $plan.DirectDpMode) -IsAm5Kernel:$isAm5Active
    Apply-SpptSelection
    try { Ensure-WhqlSetupApiType; [Bc160WhqlBind]::FlushHklm() } catch {}

    Write-Host '[PROGRESS:60]'
    $bcUmdChk = Find-Bc160Adapter
    if ($EnableUmdChoice -notmatch '^(no|false|0|n)$' -and (-not ($bcUmdChk -and $bcUmdChk.DriverVer -like '32.0.21045.*'))) {
      Enable-SignedUmd26112
    }

    if ($disabledTemporarily -and $instId) {
      try { Enable-PnpDevice -InstanceId $instId -Confirm:$false -ErrorAction SilentlyContinue | Out-Null } catch {}
      Start-Sleep -Seconds 2
    } elseif ($instId -and (-not $plan.DirectDpMode) -and (-not $needReb)) {
      $bcLive = Get-PnpDevice -InstanceId $instId -ErrorAction SilentlyContinue
      if ($bcLive -and $bcLive.Status -ne 'OK') {
        try {
          & $PnpExe /restart-device $instId 2>&1 | Out-Null
          Start-Sleep -Seconds 2
        } catch {}
      }
    }

    if ($isAm5Active) {
      Install-Am5BootWakeTask
    }

    Write-Host '[PROGRESS:75]'
    Write-Host (T "`n[4/5] Установка Adrenalin 26.12.1..." "`n[4/5] Installing Adrenalin 26.12.1...") -ForegroundColor Cyan
    $od8On = ($EnableOd8Choice -notmatch '^(no|false|0|n)$')
    Install-Adrenalin26112AndTuning -EnableOd8Bridge:$od8On -SkipLaunch

    Write-Host '[PROGRESS:82]'
    if ($InstallMptChoice -notmatch '^(no|false|0|n)$') {
      Install-MorePowerTool
    }
    Clear-StaleNvidiaHighPerfAdapter
    Apply-Re9Dx12Fix | Out-Null

    Write-Host '[PROGRESS:88]'
    $skipFsr4 = ($Fsr4Choice -match '^(off|none|no|clean)$')
    if (-not $GuiAction) {
      Write-Host (T "`n[FSR 4] Выберите режим авто-FSR 4.1.2 (без трея, чистый WHQL драйвер):" "`n[FSR 4] Select Auto-FSR 4.1.2 mode (no tray, clean WHQL driver):") -ForegroundColor Cyan
      Write-Host (T "  [1] FSR 4.1.2 Navi 12 (оптимизирован под BC-160 — быстрее на ~0.4 мс) [Enter]" "  [1] FSR 4.1.2 Navi 12 (optimized for BC-160 — ~0.4 ms faster) [Enter]") -ForegroundColor Green
      Write-Host (T "  [2] FSR 4.1.2 Lite (сток AMD)" "  [2] FSR 4.1.2 Lite (stock AMD)") -ForegroundColor Cyan
      Write-Host (T "  [3] FSR 4.1.2 Full (тяжелее)" "  [3] FSR 4.1.2 Full (heavier)") -ForegroundColor Cyan
      Write-Host (T "  [4] Без FSR 4" "  [4] Disable FSR 4") -ForegroundColor Yellow
      $fAns = (Read-Host (T '  Выбор [1-4] (Enter = 1)' '  Select [1-4] (Enter = 1)')).Trim()
      if ($fAns -eq '2') { $Fsr4Choice = 'lite' }
      elseif ($fAns -eq '3') { $Fsr4Choice = 'full' }
      elseif ($fAns -eq '4') { $skipFsr4 = $true }
      else { $Fsr4Choice = 'navi12' }
    }

    if ($skipFsr4) {
      Write-Host (T "`n[5/5] Режим без FSR 4 (чистый WHQL драйвер)..." "`n[5/5] Clean WHQL driver mode (FSR 4 off)...") -ForegroundColor Cyan
      try { Set-Fsr4Mode -Mode Stock -Quiet } catch {}
      Write-Host '[PROGRESS:95]'
      Install-UpdaterApp -EditionName 'Clean' -KernelVer $kdef.Ver
      Write-Host '[PROGRESS:100]'
      Write-Host "`n===============================================================================" -ForegroundColor Green
      Write-Host (T '  Установка завершена. Перезагрузите ПК.' '  Installation complete. Please reboot your PC.') -ForegroundColor Green
      Write-Host "===============================================================================" -ForegroundColor Green
    } else {
      $fsrModeTarget = switch ($Fsr4Choice.ToLower()) { 'navi12' { 'Navi12' }; 'lite' { 'Lite412' }; 'full' { 'Full412' }; 'stock' { 'Stock' }; default { 'Navi12' } }
      Write-Host (T "`n[5/5] Настройка FSR 4 ($fsrModeTarget, авто-прокси)..." "`n[5/5] Configuring FSR 4 ($fsrModeTarget, auto-proxy)...") -ForegroundColor Green
      try {
        Set-Fsr4Mode -Mode $fsrModeTarget
      } catch {
        Write-Host ("  [WARN] FSR 4: " + $_.Exception.Message) -ForegroundColor Yellow
      }
      Write-Host '[PROGRESS:95]'
      Install-UpdaterApp -EditionName 'FSR4-Auto' -KernelVer $kdef.Ver
      Write-Host '[PROGRESS:100]'
      Write-Host "`n===============================================================================" -ForegroundColor Green
      Write-Host (T '  Установка завершена. Перезагрузите ПК.' '  Installation complete. Please reboot your PC.') -ForegroundColor Green
      Write-Host "===============================================================================" -ForegroundColor Green
    }

    if (-not $GuiAction) {
      Write-Host (T "`n  Автоперезагрузка ПК через 10 секунд (нажмите любую клавишу для отмены)..." "`n  Auto-rebooting PC in 10 seconds (press any key to cancel)...") -ForegroundColor Yellow
      $cancelled = $false
      for ($sec = 10; $sec -ge 1; $sec--) {
        Write-Host -NoNewline ("`r  {0}: {1,2}s  " -f (T 'Перезагрузка через' 'Rebooting in'), $sec) -ForegroundColor Yellow
        for ($t = 0; $t -lt 10; $t++) {
          if ([Console]::KeyAvailable) { $null = [Console]::ReadKey($true); $cancelled = $true; break }
          Start-Sleep -Milliseconds 100
        }
        if ($cancelled) { break }
      }
      Write-Host ''
      if (-not $cancelled) {
        Write-Host (T '  Перезагрузка...' '  Rebooting...') -ForegroundColor Green
        Start-Process 'shutdown.exe' -ArgumentList '/r /t 1'
      } else {
        Write-Host (T '  Автоперезагрузка отменена. Не забудьте перезагрузить ПК вручную!' '  Auto-reboot cancelled. Remember to reboot your PC manually!') -ForegroundColor DarkYellow
      }
    }
  } finally {
    try { Stop-Transcript | Out-Null } catch {}
    Write-Host "  Log: $logPath" -ForegroundColor DarkGray
  }
}

function Find-BytePattern([byte[]]$hay, [byte[]]$ndl) {
  for ($i = 0; $i -le $hay.Length - $ndl.Length; $i++) {
    if ($hay[$i] -ne $ndl[0]) { continue }
    $ok = $true
    for ($j = 1; $j -lt $ndl.Length; $j++) {
      if ($hay[$i + $j] -ne $ndl[$j]) { $ok = $false; break }
    }
    if ($ok) { return $i }
  }
  return -1
}

function Test-BytesAt([string]$Path, [int]$Offset, [byte[]]$Pat) {
  if (-not (Test-Path -LiteralPath $Path)) { return $false }
  try {
    $fs = [System.IO.File]::Open($Path, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
    try {
      if ($fs.Length -lt ($Offset + $Pat.Length)) { return $false }
      $buf = New-Object byte[] $Pat.Length
      [void]$fs.Seek($Offset, [System.IO.SeekOrigin]::Begin)
      if ($fs.Read($buf, 0, $buf.Length) -ne $buf.Length) { return $false }
      for ($i = 0; $i -lt $Pat.Length; $i++) { if ($buf[$i] -ne $Pat[$i]) { return $false } }
      return $true
    } finally { $fs.Dispose() }
  } catch { return $false }
}

function Safe-CopyReplace([string]$Src, [string]$Dst) {
  $oldTmp = $Dst + '.old_fsr4'
  Remove-Item -LiteralPath $oldTmp -Force -ErrorAction SilentlyContinue
  if (Test-Path -LiteralPath $Dst) {
    try { Remove-Item -LiteralPath $Dst -Force -ErrorAction Stop }
    catch { Move-Item -LiteralPath $Dst -Destination $oldTmp -Force -ErrorAction Stop }
  }
  Copy-Item -LiteralPath $Src -Destination $Dst -Force -ErrorAction Stop
}

function Grant-AdminAccess([string]$Path) {
  if (-not (Test-Path -LiteralPath $Path)) { return }
  & takeown.exe /f "$Path" /a 2>$null | Out-Null
  & icacls.exe "$Path" /grant '*S-1-5-32-544:F' 2>$null | Out-Null
}

function Get-DriverStoreFfxPath($bc) {
  if (-not $bc) { $bc = Find-Bc160Adapter }
  $svcOrder = if ($bc -and $bc.DriverVer -eq '32.0.21045.29003') {
    @('amduw23g-206089-9b4af6e9','amduw23g-206915-0f6fb46c','amduw23g','amdwddmg')
  } elseif ($bc -and $bc.DriverVer -like '32.0.21045.*') {
    @('amduw23g-206915-0f6fb46c','amduw23g-206089-9b4af6e9','amduw23g','amdwddmg')
  } elseif ($bc -and ($bc.DriverVer -like '31.0.24033.*' -or $bc.DriverVer -like '32.0.13031.*')) {
    @('amduw23g','amduw23g-206915-0f6fb46c','amduw23g-206089-9b4af6e9','amdwddmg')
  } else {
    @('amdwddmg','amduw23g-206915-0f6fb46c','amduw23g-206089-9b4af6e9','amduw23g')
  }
  foreach ($sn in $svcOrder) {
    $svc = Get-ItemProperty "HKLM:\SYSTEM\CurrentControlSet\Services\$sn" -ErrorAction SilentlyContinue
    if ($svc -and $svc.ImagePath) {
      $dir = Split-Path ($svc.ImagePath -replace '^\\SystemRoot\\', "$env:SystemRoot\") -Parent
      if ($dir -and (Test-Path -LiteralPath $dir)) { return (Join-Path $dir 'amdxcffx64.dll') }
    }
  }
  return $null
}

function Get-CurrentFsr4Mode($bc) {
  if (-not $bc) { return 'N/A' }
  $isNative26 = ($bc.DriverVer -like '32.0.21045.*')
  $dsFfx      = Get-DriverStoreFfxPath $bc
  $dsDir      = if ($dsFfx) { Split-Path $dsFfx -Parent } else { $null }
  if ($isNative26 -and $dsDir -and (Test-Path -LiteralPath (Join-Path $dsDir 'amdxc64.dll'))) {
    $activeXc  = Join-Path $dsDir 'amdxc64.dll'
    $activeFfx = $dsFfx
  } else {
    $activeXc  = if ($bc.Dx12Path -and (Test-Path -LiteralPath $bc.Dx12Path)) { $bc.Dx12Path } else { Join-Path $TargetUmdDir 'amdxc64.dll' }
    $activeFfx = if ($bc.Dx12Path -match 'AMD_UMD_Custom') { Join-Path $TargetUmdDir 'amdxcffx64.dll' } else { $dsFfx }
  }
  $sig = if ($activeXc -and (Test-Path -LiteralPath $activeXc)) { (Get-AuthenticodeSignature -LiteralPath $activeXc -ErrorAction SilentlyContinue).Status } else { 'Missing' }

  # Zero-Tray Auto-Proxy mode (DriverStore stays 100% signed Microsoft WHQL!)
  $autoExe = Join-Path $CustomRoot 'BC160_FSR4_Auto.exe'
  if ($sig -eq 'Valid' -and (Test-Path -LiteralPath $autoExe)) {
    $mVal = $null
    try { $mVal = (Get-ItemProperty -Path 'HKCU:\Software\BC160_FSR4' -Name 'Mode' -ErrorAction SilentlyContinue).Mode } catch {}
    if ($null -eq $mVal) {
      try { $mVal = (Get-ItemProperty -Path 'HKLM:\SOFTWARE\BC160_FSR4' -Name 'Mode' -ErrorAction SilentlyContinue).Mode } catch {}
    }
    if ($mVal -eq 3) { return (T 'FSR 4.1.2 Navi 12 (Авто-прокси, WHQL Чисто)' 'FSR 4.1.2 Navi 12 (Auto-Proxy, Clean WHQL)') }
    if ($mVal -eq 1) { return (T 'FSR 4.1.2 Lite (Авто-прокси, WHQL Чисто)' 'FSR 4.1.2 Lite (Auto-Proxy, Clean WHQL)') }
    if ($mVal -eq 2) { return (T 'FSR 4.1.2 Full (Авто-прокси, WHQL Чисто)' 'FSR 4.1.2 Full (Auto-Proxy, Clean WHQL)') }
    return (T 'Выкл (WHQL Чисто)' 'Off (Clean WHQL)')
  }

  if ($sig -eq 'Valid') { return (T 'Чистый AMD (WHQL)' 'Stock Signed AMD (WHQL)') }
  if ($activeFfx -and (Test-BytesAt $activeFfx 0x111F14 $PatFfxLitePatch)) { return (T 'FSR 4.1.2 Lite (старый режим DriverStore)' 'FSR 4.1.2 Lite (Legacy DriverStore)') }
  if ($activeFfx -and (Test-BytesAt $activeFfx 0x112949 $PatFfxFullPatch)) { return (T 'FSR 4.1.2 Full (старый режим DriverStore)' 'FSR 4.1.2 Full (Legacy DriverStore)') }
  return "Custom ($sig)"
}

function Ensure-Dx12Pass37PatcherType {
  if ('Bc160Dx12Patch' -as [type]) { return }
  Add-Type -TypeDefinition @"
using System;
using System.IO;

public static class Bc160Dx12Patch {
    // Pass 0x37 guard inside amdxc64.dll (26.12.1 JeRVA=0x5B1F6B, 26.11.2 JeRVA=0x5B1D1B, plus wildcard fallback):
    //   BA 37 00 00 00 49 8B CE E8 [rel32] 84 C0 [0F 84 B6 00 00 00 -> E9 B7 00 00 00 90]
    static readonly byte[] P37_HEAD    = { 0xBA,0x37,0x00,0x00,0x00,0x49,0x8B,0xCE,0xE8 };
    static readonly byte[] P37_ORIG    = { 0x0F,0x84,0xB6,0x00,0x00,0x00 };
    static readonly byte[] P37_SKIP    = { 0xE9,0xB7,0x00,0x00,0x00,0x90 };
    static readonly byte[] P37_TGT_SIG = { 0x49,0x8B,0x9E,0x48,0x02,0x00,0x00,0x48 };

    static bool MatchAt(byte[] b, int fo, byte[] exp) {
        if (fo < 0 || fo + exp.Length > b.Length) return false;
        for (int i = 0; i < exp.Length; i++) if (b[fo + i] != exp[i]) return false;
        return true;
    }

    static int FindPass37JeFo(byte[] b, byte[] jePat) {
        int lim = b.Length - (15 + 6 + 0xB6 + P37_TGT_SIG.Length);
        for (int i = 0; i < lim; i++) {
            if (b[i] != 0xBA || b[i + 1] != 0x37 || b[i + 2] != 0x00 || b[i + 3] != 0x00 || b[i + 4] != 0x00) continue;
            if (!MatchAt(b, i, P37_HEAD)) continue;
            if (b[i + 13] != 0x84 || b[i + 14] != 0xC0) continue;
            int jeFo = i + 15;
            if (!MatchAt(b, jeFo, jePat)) continue;
            if (MatchAt(b, jeFo + 6 + 0xB6, P37_TGT_SIG)) return jeFo;
        }
        return -1;
    }

    static uint CalcPeChecksum(byte[] b) {
        int pe = BitConverter.ToInt32(b, 0x3C);
        int csumOff = pe + 24 + 64;
        ulong sum = 0;
        for (int i = 0; i < b.Length; i += 2) {
            if (i == csumOff || i == csumOff + 2) continue;
            uint w = (i + 1 < b.Length) ? (uint)(b[i] | (b[i + 1] << 8)) : b[i];
            sum += w;
            sum = (sum & 0xFFFFUL) + (sum >> 16);
        }
        sum = (sum & 0xFFFFUL) + (sum >> 16);
        return (uint)(sum + (ulong)b.Length);
    }

    public static bool IsCleanV2Fsr4Asset(string path) {
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;
        byte[] b = File.ReadAllBytes(path);
        if (b.Length < 50000000) return false;
        bool fsrOk = (b.Length > 0x26B9E9 && b[0x26B9E8] == 0xEB && b[0x26B9E9] == 0x0F)
                  || (b.Length > 0x26B7E9 && b[0x26B7E8] == 0xEB && b[0x26B7E9] == 0x0F);
        if (!fsrOk) return false;
        return FindPass37JeFo(b, P37_SKIP) >= 0;
    }

    public static string BuildFsr4WithDx12Fix(string stockXcPath, string outFsr4Path, byte[] patFsr4) {
        byte[] b = File.ReadAllBytes(stockXcPath);
        int xi = -1;
        for (int i = 0; i <= b.Length - patFsr4.Length; i++) {
            if (b[i] != patFsr4[0]) continue;
            bool ok = true;
            for (int j = 1; j < patFsr4.Length; j++) { if (b[i + j] != patFsr4[j]) { ok = false; break; } }
            if (ok) { xi = i; break; }
        }
        if (xi < 0) throw new Exception("FsrOverride pattern not found in amdxc64.dll.");
        b[xi + 6] = 0xEB;

        bool p37Applied = false;
        int jeFo = FindPass37JeFo(b, P37_ORIG);
        if (jeFo >= 0) {
            Array.Copy(P37_SKIP, 0, b, jeFo, P37_SKIP.Length);
            p37Applied = true;
        }
        int pe = BitConverter.ToInt32(b, 0x3C);
        uint csum = CalcPeChecksum(b);
        Array.Copy(BitConverter.GetBytes(csum), 0, b, pe + 24 + 64, 4);
        string tmp = outFsr4Path + ".tmp";
        File.WriteAllBytes(tmp, b);
        if (File.Exists(outFsr4Path)) File.Delete(outFsr4Path);
        File.Move(tmp, outFsr4Path);
        return (p37Applied ? "FSR4+DX12P37_" : "FSR4_") + csum.ToString("X8");
    }
}
"@
}

function Clear-StaleNvidiaHighPerfAdapter {
  try {
    $hasNv = @(Get-CimInstance Win32_PnPEntity -ErrorAction SilentlyContinue | Where-Object { $_.PNPClass -eq 'Display' -and $_.DeviceID -match 'VEN_10DE' }).Count -gt 0
    if ($hasNv) { return }
    $dxKey = 'HKCU:\Software\Microsoft\DirectX\UserGpuPreferences'
    if (Test-Path -LiteralPath $dxKey) {
      $gs = [string](Get-ItemProperty -LiteralPath $dxKey -Name 'DirectXUserGlobalSettings' -ErrorAction SilentlyContinue).DirectXUserGlobalSettings
      if ($gs -match 'HighPerfAdapter=10DE&[^;]+;?') {
        $newGs = ($gs -replace 'HighPerfAdapter=10DE&[^;]+;?', '').Trim()
        if ($newGs) { Set-ItemProperty -LiteralPath $dxKey -Name 'DirectXUserGlobalSettings' -Value $newGs -ErrorAction SilentlyContinue }
        else        { Remove-ItemProperty -LiteralPath $dxKey -Name 'DirectXUserGlobalSettings' -ErrorAction SilentlyContinue }
      }
    }
  } catch {}
}

function Find-Re9GameDir {
  try {
    $ugpPath = 'HKCU:\Software\Microsoft\DirectX\UserGpuPreferences'
    if (Test-Path -LiteralPath $ugpPath) {
      $props = Get-ItemProperty -LiteralPath $ugpPath -ErrorAction SilentlyContinue
      if ($props) {
        foreach ($p in $props.PSObject.Properties) {
          if ($p.Name -like '*re9.exe' -and (Test-Path -LiteralPath $p.Name)) {
            return (Split-Path -Parent $p.Name)
          }
        }
      }
    }
  } catch {}
  $roots = New-Object System.Collections.Generic.List[string]
  foreach ($sVdf in @('C:\Program Files (x86)\Steam\steamapps\libraryfolders.vdf', 'C:\Program Files\Steam\steamapps\libraryfolders.vdf')) {
    if (Test-Path -LiteralPath $sVdf) {
      try {
        $vtxt = [IO.File]::ReadAllText($sVdf)
        foreach ($m in [regex]::Matches($vtxt, '"path"\s+"([^"]+)"')) {
          $lib = ($m.Groups[1].Value -replace '\\\\', '\')
          $cmn = Join-Path $lib 'steamapps\common'
          if (Test-Path -LiteralPath $cmn) { $roots.Add($cmn) }
        }
      } catch {}
    }
  }
  foreach ($dr in @([System.IO.DriveInfo]::GetDrives() | Where-Object { $_.IsReady -and $_.DriveType -eq 'Fixed' })) {
    foreach ($sub in @('Games', 'torrent', 'SteamLibrary\steamapps\common')) {
      $candRoot = Join-Path $dr.RootDirectory.FullName $sub
      if ((Test-Path -LiteralPath $candRoot) -and (-not $roots.Contains($candRoot))) { $roots.Add($candRoot) }
    }
  }
  foreach ($r in $roots) {
    foreach ($name in @('Resident Evil Requiem', 'RESIDENT EVIL requiem', 'RESIDENT EVIL REQUIEM')) {
      $d = Join-Path $r $name
      if (Test-Path -LiteralPath (Join-Path $d 're9.exe')) { return $d }
    }
  }
  return $null
}

function Apply-Re9Dx12Fix {
  try {
    if (Get-Process -Name 're9' -ErrorAction SilentlyContinue) { return $false }
    $re9Dir = Find-Re9GameDir
    if (-not $re9Dir) { return $false }
    $slDll = Join-Path $re9Dir 'sl.interposer.dll'
    $slBak = Join-Path $re9Dir 'sl.interposer.dll.bc160_bak'
    if ((Test-Path -LiteralPath $slBak) -and (-not (Test-Path -LiteralPath $slDll))) {
      Move-Item -LiteralPath $slBak -Destination $slDll -Force -ErrorAction SilentlyContinue
    }
    foreach ($cfName in @('shader.cache', 'piplinelist.bin')) {
      $cfDst = Join-Path $re9Dir $cfName
      if (-not (Test-Path -LiteralPath $cfDst)) {
        $oldCf = Get-ChildItem -LiteralPath $re9Dir -Filter ($cfName + '.old_*') -File -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
        if ($oldCf) { Move-Item -LiteralPath $oldCf.FullName -Destination $cfDst -Force -ErrorAction SilentlyContinue }
      }
    }
    $cfg = Join-Path $re9Dir 'config.ini'
    if (-not (Test-Path -LiteralPath $cfg)) { return $false }
    try {
      $fiCfg = Get-Item -LiteralPath $cfg -ErrorAction SilentlyContinue
      if ($fiCfg -and ($fiCfg.Attributes -band [IO.FileAttributes]::ReadOnly)) {
        $fiCfg.Attributes = $fiCfg.Attributes -bxor [IO.FileAttributes]::ReadOnly
      }
    } catch {}
    $cfgBak = Join-Path $re9Dir 'config.ini.bc160_bak'
    $isFirstRun = (-not (Test-Path -LiteralPath $cfgBak))
    if ($isFirstRun) {
      Copy-Item -LiteralPath $cfg -Destination $cfgBak -Force -ErrorAction SilentlyContinue
    }
    $map = [ordered]@{
      'TightFitShaderCache'       = 'Enable'
      'EcoShaderCache'            = 'True'
      'AliasBarrierWorkaround'    = 'Enable'
      'ForceAliasBarrier'         = 'Enable'
      'UseComputeQueuePairing'    = 'Disable'
      'UsingIndepentRenderWorker' = 'Disable'
    }
    try {
      $totRamGb = [math]::Round((Get-CimInstance Win32_ComputerSystem -ErrorAction SilentlyContinue).TotalPhysicalMemory / 1GB)
      if ($totRamGb -gt 0 -and $totRamGb -le 18) { $map['ParallelBuildProcessorCount'] = '4' }
    } catch {}
    if ($isFirstRun) {
      $map['UpscalingAlgorithm']   = 'None'
      $map['FrameGeneration']      = 'Off'
      $map['RayTracingSetting']    = 'Off'
      $map['StrandsEnable']        = 'False'
      $map['TextureQuality']       = 'Normal'
      $map['VolumetricFogQuality'] = 'Normal'
      $map['HDRMode']              = 'Off'
    }
    $lines = [IO.File]::ReadAllLines($cfg, [Text.Encoding]::UTF8)
    $changed = 0
    for ($i = 0; $i -lt $lines.Count; $i++) {
      if ($lines[$i] -match '^\s*([^=\s\[]+)\s*=(.*)$') {
        $k = $Matches[1]; $v = $Matches[2].Trim()
        if ($map.Contains($k) -and $v -ne $map[$k]) {
          $lines[$i] = ("{0}={1}" -f $k, $map[$k])
          $changed++
        }
      }
    }
    if ($changed -gt 0) {
      [IO.File]::WriteAllLines($cfg, $lines, (New-Object Text.UTF8Encoding($false)))
      $d3dCache = Join-Path $env:LOCALAPPDATA 'D3DSCache'
      if (Test-Path -LiteralPath $d3dCache) {
        Get-ChildItem -LiteralPath $d3dCache -Force -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
      }
    }
    return $true
  } catch { return $false }
}

function Restore-CleanWhqlDriverStore($bc) {
  if (-not $bc) { $bc = Find-Bc160Adapter }
  if (-not $bc) { return }
  $dsFfx      = Get-DriverStoreFfxPath $bc
  $dsDir      = if ($dsFfx) { Split-Path $dsFfx -Parent } else { $null }
  $dsXc       = if ($dsDir) { Join-Path $dsDir 'amdxc64.dll' } else { $null }
  $isNative26 = ($bc.DriverVer -like '32.0.21045.*')

  # Find 100% Microsoft WHQL signed originals (package KMD_26.11.2 or backup assets)
  $signedXc  = $null
  $signedFfx = $null
  foreach ($c in @((Join-Path $UmdSrcDir 'amdxc64.dll'), (Join-Path $Fsr4AssetsDir 'amdxc64_stock.dll'), (Join-Path $TargetUmdDir 'amdxc64.dll'))) {
    if ($c -and (Test-Path -LiteralPath $c) -and (Get-AuthenticodeSignature -LiteralPath $c -ErrorAction SilentlyContinue).Status -eq 'Valid') {
      $signedXc = $c; break
    }
  }
  foreach ($c in @((Join-Path $UmdSrcDir 'amdxcffx64.dll'), (Join-Path $Fsr4AssetsDir 'amdxcffx64_stock.dll'), (Join-Path $TargetUmdDir 'amdxcffx64.dll'))) {
    if ($c -and (Test-Path -LiteralPath $c) -and (Get-AuthenticodeSignature -LiteralPath $c -ErrorAction SilentlyContinue).Status -eq 'Valid') {
      $signedFfx = $c; break
    }
  }

  $p = Get-ItemProperty -LiteralPath $bc.PSPath -ErrorAction SilentlyContinue
  $cur64 = @($p.UserModeDriverName)
  if ($isNative26 -and $dsDir -and (Test-Path -LiteralPath $dsDir)) {
    if ($cur64.Count -ge 4 -and $dsXc -and $cur64[3] -ne $dsXc) {
      $newUmd64 = $cur64.Clone()
      $newUmd64[3] = $dsXc
      Set-ItemProperty -LiteralPath $bc.PSPath -Name UserModeDriverName -Type MultiString -Value $newUmd64
    }
    if ($signedXc -and $dsXc -and ((Get-AuthenticodeSignature -LiteralPath $dsXc -ErrorAction SilentlyContinue).Status -ne 'Valid')) {
      Grant-AdminAccess $dsDir
      if (Test-Path -LiteralPath $dsXc) { Grant-AdminAccess $dsXc }
      Safe-CopyReplace $signedXc $dsXc
    }
    if ($signedFfx -and $dsFfx -and ((Get-AuthenticodeSignature -LiteralPath $dsFfx -ErrorAction SilentlyContinue).Status -ne 'Valid')) {
      Grant-AdminAccess $dsDir
      if (Test-Path -LiteralPath $dsFfx) { Grant-AdminAccess $dsFfx }
      Safe-CopyReplace $signedFfx $dsFfx
    }
  }
}

function Invoke-Fsr4AutoTool([string]$Arguments, [switch]$CaptureOutput) {
  $autoExe = Join-Path $CustomRoot 'BC160_FSR4_Auto.exe'
  if (-not (Test-Path -LiteralPath $autoExe)) { $autoExe = Join-Path $Fsr4SrcDir 'BC160_FSR4_Auto.exe' }
  if (-not (Test-Path -LiteralPath $autoExe)) { return -1 }
  $psi = New-Object System.Diagnostics.ProcessStartInfo($autoExe, $Arguments)
  $psi.UseShellExecute = $false
  $psi.CreateNoWindow = $true
  $psi.RedirectStandardOutput = $true
  $psi.RedirectStandardError  = $true
  $psi.StandardOutputEncoding = [Text.Encoding]::UTF8
  $p = [System.Diagnostics.Process]::Start($psi)
  $out = $p.StandardOutput.ReadToEnd()
  $p.WaitForExit(30000) | Out-Null
  if ($CaptureOutput -and $out) {
    foreach ($ln in ($out -split "`r?`n")) {
      if ($ln.Trim()) { Write-Host $ln -ForegroundColor Gray }
    }
  }
  return $p.ExitCode
}

function Install-Fsr4AutoProxy([switch]$RunScan) {
  $proxyDstDir = Join-Path $CustomRoot 'FSR4_Proxy'
  New-Item -ItemType Directory -Path $CustomRoot, $proxyDstDir -Force | Out-Null

  # Remove obsolete tray switcher & stale 340 MB unsigned copies
  Get-Process -Name 'BC160_FSR4_Tray','BC160_FSR4_Auto' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
  Start-Sleep -Milliseconds 250
  $null = & cmd.exe /c 'schtasks.exe /delete /tn BC160_FSR4_Tray /f >nul 2>&1'
  foreach ($oldFile in @((Join-Path $CustomRoot 'BC160_FSR4_Tray.exe'))) {
    if (Test-Path -LiteralPath $oldFile) { Remove-Item -LiteralPath $oldFile -Force -ErrorAction SilentlyContinue }
  }
  if (Test-Path -LiteralPath $Fsr4AssetsDir) {
    Remove-Item -LiteralPath $Fsr4AssetsDir -Recurse -Force -ErrorAction SilentlyContinue
  }

  $srcAuto = Join-Path $Fsr4SrcDir 'BC160_FSR4_Auto.exe'
  $srcDxgi = Join-Path $Fsr4SrcDir 'BC160_dxgi_proxy.dll'
  $srcVer  = Join-Path $Fsr4SrcDir 'BC160_version_proxy.dll'
  $dstAuto = Join-Path $CustomRoot 'BC160_FSR4_Auto.exe'
  $dstDxgi = Join-Path $proxyDstDir 'BC160_dxgi_proxy.dll'
  $dstVer  = Join-Path $proxyDstDir 'BC160_version_proxy.dll'
  if (-not (Test-Path -LiteralPath $srcAuto) -and (Test-Path -LiteralPath $dstAuto)) { $srcAuto = $dstAuto }
  if (-not (Test-Path -LiteralPath $srcDxgi) -and (Test-Path -LiteralPath $dstDxgi)) { $srcDxgi = $dstDxgi }
  if (-not (Test-Path -LiteralPath $srcVer)  -and (Test-Path -LiteralPath $dstVer))  { $srcVer  = $dstVer }
  if (-not (Test-Path -LiteralPath $srcAuto)) { throw "Missing BC160_FSR4_Auto.exe in $Fsr4SrcDir" }
  if (-not (Test-Path -LiteralPath $srcDxgi)) { throw "Missing BC160_dxgi_proxy.dll in $Fsr4SrcDir" }

  if ($srcAuto -ne $dstAuto) { Copy-Item -LiteralPath $srcAuto -Destination $dstAuto -Force }
  if ($srcDxgi -ne $dstDxgi) { Copy-Item -LiteralPath $srcDxgi -Destination $dstDxgi -Force }
  if ((Test-Path -LiteralPath $srcVer) -and ($srcVer -ne $dstVer)) {
    Copy-Item -LiteralPath $srcVer -Destination $dstVer -Force
  }

  # Deploy optimized FSR 4.1.2 Navi 12 engine DLLs + preset into C:\AMD_UMD_Custom\FSR4_Navi12
  $naviSrcDir = Join-Path $Fsr4SrcDir 'Navi12'
  $naviDstDir = Join-Path $CustomRoot 'FSR4_Navi12'
  if (Test-Path -LiteralPath (Join-Path $naviSrcDir 'amd_fidelityfx_upscaler_dx12.dll')) {
    New-Item -ItemType Directory -Path $naviDstDir -Force | Out-Null
    foreach ($nf in @('amd_fidelityfx_upscaler_dx12.dll', 'amd_fidelityfx_upscaler_dx12_lite.dll', 'cyboman-fsr4.ini')) {
      $nsp = Join-Path $naviSrcDir $nf
      $ndp = Join-Path $naviDstDir $nf
      if (Test-Path -LiteralPath $nsp) {
        $needN = (-not (Test-Path -LiteralPath $ndp)) -or ((Get-Item -LiteralPath $nsp).Length -ne (Get-Item -LiteralPath $ndp -ErrorAction SilentlyContinue).Length)
        if ($needN -or $nf -eq 'cyboman-fsr4.ini') {
          try { Copy-Item -LiteralPath $nsp -Destination $ndp -Force -ErrorAction Stop } catch {}
        }
      }
    }
  }

  # Register silent invisible NTFS USN watcher (0% CPU idle, no tray icon)
  $null = & cmd.exe /c "schtasks.exe /create /tn BC160_FSR4_Auto /tr `"`"$dstAuto`" --watch`" /sc onlogon /rl highest /f >nul 2>&1"
  if ($RunScan) {
    Invoke-Fsr4AutoTool '--scan' -CaptureOutput | Out-Null
  }
  try { Start-Process -FilePath $dstAuto -ArgumentList '--watch' -WindowStyle Hidden } catch {}
}

function Set-Fsr4Mode([ValidateSet('Navi12','Lite412','Full412','Stock')][string]$Mode = 'Navi12', [switch]$Quiet) {
  $bc = Find-Bc160Adapter
  if (-not $bc) { throw (T 'Видеокарта AMD BC-160 не найдена в реестре.' 'AMD BC-160 adapter not found in registry.') }

  # Always keep DriverStore 100% unmodified Microsoft WHQL signed!
  Restore-CleanWhqlDriverStore $bc

  $modeInt = switch ($Mode) { 'Navi12' { 3 }; 'Full412' { 2 }; 'Lite412' { 1 }; 'Stock' { 0 }; default { 3 } }
  foreach ($rk in @('HKLM:\SOFTWARE\BC160_FSR4', 'HKCU:\Software\BC160_FSR4')) {
    if (-not (Test-Path -LiteralPath $rk)) { New-Item -Path $rk -Force | Out-Null }
    Set-ItemProperty -LiteralPath $rk -Name 'Mode'      -Type DWord -Value $modeInt -ErrorAction SilentlyContinue
    Set-ItemProperty -LiteralPath $rk -Name 'Pass37Fix' -Type DWord -Value 1        -ErrorAction SilentlyContinue
  }

  if ($Mode -eq 'Stock') {
    Remove-ItemProperty -LiteralPath (Join-Path $bc.PSPath 'UMD') -Name 'FsrOverride' -ErrorAction SilentlyContinue
    Remove-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\AMD\CN' -Name 'MlsrSupportOverride' -ErrorAction SilentlyContinue
    Get-Process -Name 'BC160_FSR4_Auto','BC160_FSR4_Tray' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    $null = & cmd.exe /c 'schtasks.exe /delete /tn BC160_FSR4_Auto /f >nul 2>&1'
    $null = & cmd.exe /c 'schtasks.exe /delete /tn BC160_FSR4_Tray /f >nul 2>&1'
    foreach ($oldF in @((Join-Path $CustomRoot 'BC160_FSR4_Tray.exe'), $Fsr4AssetsDir)) {
      if (Test-Path -LiteralPath $oldF) { Remove-Item -LiteralPath $oldF -Recurse -Force -ErrorAction SilentlyContinue }
    }
    $proxyDstDir = Join-Path $CustomRoot 'FSR4_Proxy'
    New-Item -ItemType Directory -Path $CustomRoot, $proxyDstDir -Force | Out-Null
    foreach ($pair in @(
      @((Join-Path $Fsr4SrcDir 'BC160_FSR4_Auto.exe'), (Join-Path $CustomRoot 'BC160_FSR4_Auto.exe')),
      @((Join-Path $Fsr4SrcDir 'BC160_dxgi_proxy.dll'), (Join-Path $proxyDstDir 'BC160_dxgi_proxy.dll')),
      @((Join-Path $Fsr4SrcDir 'BC160_version_proxy.dll'), (Join-Path $proxyDstDir 'BC160_version_proxy.dll'))
    )) {
      if (Test-Path -LiteralPath $pair[0]) { Copy-Item -LiteralPath $pair[0] -Destination $pair[1] -Force -ErrorAction SilentlyContinue }
    }
    Invoke-Fsr4AutoTool '--remove-all' | Out-Null
    if (-not $Quiet) { Write-Host (T '  [OK] FSR 4 выключен.' '  [OK] FSR 4 disabled.') -ForegroundColor Green }
    return
  }

  Ensure-AdapterRegistryWritable $bc.PSPath
  $umdKey = Join-Path $bc.PSPath 'UMD'
  if (-not (Test-Path -LiteralPath $umdKey)) { New-Item -Path $umdKey -Force -ErrorAction SilentlyContinue | Out-Null }
  Ensure-RegistryKeyWritable $umdKey | Out-Null
  Set-ItemProperty -LiteralPath $umdKey -Name 'FsrOverride' -Type Binary -Value ([byte[]]@(0x31, 0x00)) -ErrorAction SilentlyContinue
  Set-ItemProperty -LiteralPath $bc.PSPath -Name 'MLSR1_0_NA' -Type String -Value 'false' -ErrorAction SilentlyContinue
  if (-not (Test-Path -LiteralPath 'HKLM:\SOFTWARE\AMD\CN')) { New-Item -Path 'HKLM:\SOFTWARE\AMD\CN' -Force | Out-Null }
  Set-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\AMD\CN' -Name 'MlsrSupportOverride'          -Type DWord  -Value 1       -ErrorAction SilentlyContinue
  Set-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\AMD\CN' -Name 'MLSR1_0_NA'                   -Type String -Value 'false' -ErrorAction SilentlyContinue
  Set-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\AMD\CN' -Name 'MLSR_HYPR_TUNE_UI_SUPPORT_NA' -Type String -Value 'false' -ErrorAction SilentlyContinue

  Install-Fsr4AutoProxy -RunScan
  if (-not $Quiet) {
    $lbl = switch ($Mode) { 'Navi12' { 'Navi 12 4.1.2' }; 'Full412' { 'Full 4.1.2' }; default { 'Lite 4.1.2' } }
    Write-Host (T "  [OK] FSR 4 ($lbl) активен через авто-прокси (DriverStore: WHQL Valid)." "  [OK] FSR 4 ($lbl) active via auto-proxy (DriverStore: WHQL Valid).") -ForegroundColor Green
  }
}

function Install-Fsr4TrayApp([switch]$ShowWindow) {
  # Legacy alias -> installs silent zero-tray auto-proxy watcher
  Install-Fsr4AutoProxy -RunScan
}

function Invoke-LiveFsr4Verify {
  Write-Host (T "`n=== Живая проверка нативного DX12 FSR 4 на BC-160 ===" "`n=== Live End-to-End Native DX12 FSR 4 Verification on BC-160 ===") -ForegroundColor Cyan
  if (-not ('Bc160Fsr4LiveProbe' -as [type])) {
    Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
using System.Text;
public static class Bc160Fsr4LiveProbe {
  [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(ref Guid riid, out IntPtr ppFactory);
  [DllImport("d3d12.dll")] static extern int D3D12CreateDevice(IntPtr pAdapter, int minLevel, ref Guid riid, out IntPtr ppDevice);
  [DllImport("kernel32.dll", CharSet=CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string name);
  [DllImport("kernel32.dll", CharSet=CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr hMod, string name);
  [DllImport("kernel32.dll", CharSet=CharSet.Unicode)] static extern uint GetModuleFileNameW(IntPtr hMod, StringBuilder buf, uint sz);
  [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int EnumAdapters1Del(IntPtr self, uint idx, out IntPtr ppAdapter);
  [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int GetDesc1Del(IntPtr self, out DXGI_ADAPTER_DESC1 desc);
  [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate uint ReleaseDel(IntPtr self);
  [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int AmdExtCreateDel(IntPtr pOuter, ref Guid riid, out IntPtr ppv);
  [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Slot3Del(IntPtr self, IntPtr pData, uint dataSize);
  [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate uint CreateCtxDel(IntPtr pCtx, IntPtr pDesc, IntPtr pAlloc);
  [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate uint DestroyCtxDel(IntPtr pCtx, IntPtr pAlloc);
  [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
  struct DXGI_ADAPTER_DESC1 {
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst=128)] public string Description;
    public uint VendorId, DeviceId, SubSysId, Revision;
    public UIntPtr DedicatedVideoMemory, DedicatedSystemMemory, SharedSystemMemory;
    public long AdapterLuid; public uint Flags;
  }
  static T Vt<T>(IntPtr p, int idx) where T : class {
    IntPtr vt = Marshal.ReadIntPtr(p);
    return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(vt, idx * IntPtr.Size), typeof(T)) as T;
  }
  public static int Run() {
    Guid gFac = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
    Guid gDev = new Guid("189819f1-1db6-4b57-be54-1821339b85f7");
    Guid gFfx = new Guid("b58d6601-7401-4234-8180-6febfc0e484c");
    IntPtr fac; CreateDXGIFactory1(ref gFac, out fac);
    var enumA = Vt<EnumAdapters1Del>(fac, 12);
    IntPtr ad = IntPtr.Zero;
    for (uint i = 0; i < 8; i++) {
      IntPtr cand; if (enumA(fac, i, out cand) != 0) break;
      DXGI_ADAPTER_DESC1 d; Vt<GetDesc1Del>(cand, 10)(cand, out d);
      if (d.VendorId == 0x1002 && d.DeviceId == 0x7360) {
        ad = cand;
        Console.WriteLine(string.Format("  GPU           : {0} (DEV={1:X4} REV={2:X2})", d.Description, d.DeviceId, d.Revision));
        break;
      }
      Vt<ReleaseDel>(cand, 2)(cand);
    }
    if (ad == IntPtr.Zero) { Console.WriteLine("  [FAIL] BC-160 not found in DXGI!"); return 1; }
    IntPtr dev; D3D12CreateDevice(ad, 0xC000, ref gDev, out dev);
    IntPtr hXc = GetModuleHandleW("amdxc64.dll");
    var sbXc = new StringBuilder(512); GetModuleFileNameW(hXc, sbXc, 512);
    Console.WriteLine("  amdxc64.dll   : " + sbXc.ToString());
    var createExt = (AmdExtCreateDel)Marshal.GetDelegateForFunctionPointer(GetProcAddress(hXc, "AmdExtD3DCreateInterface"), typeof(AmdExtCreateDel));
    IntPtr pFfx; int hr = createExt(dev, ref gFfx, out pFfx);
    Console.WriteLine("  IAmdExtFfxApi : hr=0x" + hr.ToString("X8"));
    int result = 2;
    if (hr == 0 && pFfx != IntPtr.Zero) {
      IntPtr hFfx = GetModuleHandleW("amdxcffx64.dll");
      var sbFfx = new StringBuilder(512); if (hFfx != IntPtr.Zero) GetModuleFileNameW(hFfx, sbFfx, 512);
      Console.WriteLine("  amdxcffx64    : " + sbFfx.ToString());
      IntPtr pExt = Marshal.AllocHGlobal(80);
      for (int i = 0; i < 80; i++) Marshal.WriteByte(pExt, i, 0);
      Marshal.WriteInt32(pExt, 0, 2); Marshal.WriteInt64(pExt, 8, 0x10000);
      int hr3 = Vt<Slot3Del>(pFfx, 3)(pFfx, pExt, 80);
      ulong verId = (ulong)Marshal.ReadInt64(pExt, 16);
      IntPtr namePtr = Marshal.ReadIntPtr(pExt, 24);
      string verName = namePtr != IntPtr.Zero ? Marshal.PtrToStringAnsi(namePtr) : "(none)";
      Console.WriteLine(string.Format("  UpdateProvider: hr=0x{0:X8} | verId=0x{1:X16} | Name='{2}'", hr3, verId, verName));
      if (hr3 == 0 && verId != 0 && Marshal.ReadIntPtr(pExt, 40) != IntPtr.Zero) {
        var pCrt = (CreateCtxDel)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(pExt, 40), typeof(CreateCtxDel));
        var pDst = (DestroyCtxDel)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(pExt, 48), typeof(DestroyCtxDel));
        IntPtr pBackend = Marshal.AllocHGlobal(32); for (int i=0;i<32;i++) Marshal.WriteByte(pBackend,i,0);
        Marshal.WriteInt64(pBackend, 0, 2); Marshal.WriteIntPtr(pBackend, 16, dev);
        IntPtr pUpDesc = Marshal.AllocHGlobal(64); for (int i=0;i<64;i++) Marshal.WriteByte(pUpDesc,i,0);
        Marshal.WriteInt64(pUpDesc, 0, 0x10000); Marshal.WriteIntPtr(pUpDesc, 8, pBackend);
        Marshal.WriteInt32(pUpDesc, 20, 1280); Marshal.WriteInt32(pUpDesc, 24, 720);
        Marshal.WriteInt32(pUpDesc, 28, 1920); Marshal.WriteInt32(pUpDesc, 32, 1080);
        IntPtr pCtx = Marshal.AllocHGlobal(8); Marshal.WriteIntPtr(pCtx, 0, IntPtr.Zero);
        uint rc = pCrt(pCtx, pUpDesc, IntPtr.Zero);
        Console.WriteLine("  Live FSR4 Ctx : CreateContext(720p->1080p) rc=" + rc + (rc == 0 ? " (OK!)" : " (FAIL)"));
        if (rc == 0) { pDst(pCtx, IntPtr.Zero); result = 0; }
        Marshal.FreeHGlobal(pCtx); Marshal.FreeHGlobal(pUpDesc); Marshal.FreeHGlobal(pBackend);
      }
      Marshal.FreeHGlobal(pExt);
      Vt<ReleaseDel>(pFfx, 2)(pFfx);
    }
    Vt<ReleaseDel>(dev, 2)(dev); Vt<ReleaseDel>(ad, 2)(ad); Vt<ReleaseDel>(fac, 2)(fac);
    return result;
  }
}
"@
  }
  $rc = [Bc160Fsr4LiveProbe]::Run()
  if ($rc -eq 0) { Write-Host (T "`n  [OK] НАТИВНЫЙ FSR 4.1.2 РАБОТАЕТ НА BC-160 БЕЗ OPTISCALER!" "`n  [OK] NATIVE DRIVER-LEVEL FSR 4.1.2 IS LIVE ON BC-160!") -ForegroundColor Green }
  else           { Write-Host (T "`n  [ИНФО] Нативный FSR 4 сейчас ВЫКЛ (активен Stock AMD)." "`n  [INFO] Native FSR 4 is currently OFF (Stock Signed AMD active).") -ForegroundColor Yellow }
}

function Show-Fsr4SwitcherMenu {
  while ($true) {
    Clear-Host
    $bc = Find-Bc160Adapter
    $mStr = Get-CurrentFsr4Mode $bc
    Write-Host '===============================================================================' -ForegroundColor Cyan
    Write-Host (T '  Переключатель AMD BC-160 FSR 4.1.2 Lite / Античит v3.0 (от @Ex1zeQuat)' '  AMD BC-160 Instant FSR 4.1.2 Lite / Anti-Cheat Switcher v3.0 (by @Ex1zeQuat)') -ForegroundColor Cyan
    Write-Host '===============================================================================' -ForegroundColor Cyan
    if ($bc) {
      Write-Host ("  GPU    : {0} [Key {1}] (WHQL {2})" -f $bc.Desc, $bc.Index, $bc.DriverVer) -ForegroundColor White
      Write-Host ("  FSR 4  : {0}" -f $mStr) -ForegroundColor $(if ($mStr -match 'FSR 4') {'Green'} else {'Yellow'})
    } else {
      Write-Host (T '  [WARN] Драйвер BC-160 ещё не установлен — сначала запустите пункт [1]!' '  [WARN] No BC-160 driver installed yet — run Option [1] first!') -ForegroundColor Red
    }
    Write-Host '-------------------------------------------------------------------------------'
    Write-Host (T '  [1] FSR 4.1.2 Navi 12 (оптимизирован под BC-160 — быстрее Lite) [Рекомендуется]' '  [1] FSR 4.1.2 Navi 12 (optimized for BC-160 — faster than Lite) [Recommended]') -ForegroundColor Green
    Write-Host (T '  [2] FSR 4.1.2 Lite (сток AMD INT8 Lite)' '  [2] FSR 4.1.2 Lite (Stock AMD INT8 Lite)') -ForegroundColor Cyan
    Write-Host (T '  [3] FSR 4.1.2 Full (полная модель Navi2 — тяжелее)' '  [3] FSR 4.1.2 Full (Stock Navi2 model — heavier)')
    Write-Host (T '  [4] Без FSR 4 (оригинал AMD)' '  [4] FSR 4 OFF (Stock AMD)') -ForegroundColor Yellow
    Write-Host (T '  [5] Живая проверка нативного DX12 FSR 4' '  [5] Live End-to-End DX12 FSR 4 Verification')
    Write-Host (T '  [0] Назад / Выход' '  [0] Back / Exit')
    Write-Host '===============================================================================' -ForegroundColor Cyan
    $s = (Read-Host (T 'Выберите [0-5]' 'Select [0-5]')).Trim()
    try {
      switch ($s) {
        '1' { Set-Fsr4Mode -Mode 'Navi12';  Pause-Key }
        '2' { Set-Fsr4Mode -Mode 'Lite412'; Pause-Key }
        '3' { Set-Fsr4Mode -Mode 'Full412'; Pause-Key }
        '4' { Set-Fsr4Mode -Mode 'Stock';   Pause-Key }
        '5' { Invoke-LiveFsr4Verify;        Pause-Key }
        '0' { return }
      }
    } catch {
      Write-Host ("`n[ERROR] " + $_.Exception.Message) -ForegroundColor Red
      Pause-Key
    }
  }
}

function Invoke-LiveVerifyAndEac {
  $issues = New-Object System.Collections.Generic.List[string]
  $warnings = New-Object System.Collections.Generic.List[string]
  $fsr4Active = $false

  Write-Host '===============================================================================' -ForegroundColor Cyan
  Write-Host (T '  ПРОВЕРКА ПОДПИСЕЙ, ДРАЙВЕРА И ГОТОВНОСТИ К АНТИЧИТАМ (EAC / BattlEye / Vanguard)' '  DRIVER, DIGITAL SIGNATURE & ANTI-CHEAT AUDIT (EAC / BattlEye / Vanguard)') -ForegroundColor Cyan
  Write-Host '===============================================================================' -ForegroundColor Cyan

  # 1. GPU & WHQL Kernel
  Write-Host (T "`n[1] ВИДЕОКАРТА И ЯДРО ДРАЙВЕРА" "`n[1] GPU & KERNEL DRIVER") -ForegroundColor Yellow
  $bc = Find-Bc160Adapter
  if ($bc) {
    $p = Get-ItemProperty -LiteralPath $bc.PSPath
    $fsrNow = Get-CurrentFsr4Mode $bc
    if ($fsrNow -match 'Legacy DriverStore|старый режим DriverStore') { $fsr4Active = $true }
    Write-Host (T ("  Видеокарта       : {0} (BC-160, ключ {1})" -f $bc.Desc, $bc.Index) ("  Adapter          : {0} (BC-160, key {1})" -f $bc.Desc, $bc.Index)) -ForegroundColor Green
    Write-Host (T ("  Ядро WHQL        : {0} (официальный драйвер, {1})" -f $bc.DriverVer, $bc.InfPath) ("  WHQL Kernel      : {0} (official driver, {1})" -f $bc.DriverVer, $bc.InfPath))
    Write-Host (T ("  Графика (UMD)    : {0}" -f (Get-CurrentUmdMode $bc)) ("  Graphics (UMD)   : {0}" -f (Get-CurrentUmdMode $bc))) -ForegroundColor Cyan
    Write-Host (T ("  Режим FSR 4      : {0}" -f $fsrNow) ("  FSR 4 Mode       : {0}" -f $fsrNow)) -ForegroundColor $(if ($fsr4Active){'Yellow'}else{'Green'})
    Write-Host (T ("  Панель Adrenalin : {0}" -f $p.RadeonSoftwareVersion) ("  Adrenalin UI     : {0}" -f $p.RadeonSoftwareVersion))
    Write-Host (T ("  Мост разгона     : {0}" -f (Get-Od8BridgeStatus)) ("  Tuning Bridge    : {0}" -f (Get-Od8BridgeStatus)))
    $spptLen = if ($p.PP_PhmSoftPowerPlayTable) { $p.PP_PhmSoftPowerPlayTable.Length } else { 0 }
    $spptTxt = if ($spptLen -ge 1000) { T 'Активен (ползунки разгона и тихий кулер открыты)' 'Active (tuning sliders & quiet fan unlocked)' } else { T 'Не задан (стоковый VBIOS)' 'Not set (stock VBIOS)' }
    Write-Host (T ("  Профиль частот   : {0}" -f $spptTxt) ("  Clock Profile    : {0}" -f $spptTxt))
    $dpFixTxt = if ($p.KMD_EnableDceVmSupport -eq 1) { T 'Включён (прямой Mini-DP)' 'Enabled (direct Mini-DP)' } else { T 'Выключен (режим слепой карты / без Mini-DP)' 'Off (headless / secondary GPU mode)' }
    Write-Host (T ("  Фикс Mini-DP     : {0} | Звук: {1}" -f $dpFixTxt, (Get-DpAudioStatus)) ("  Mini-DP Fix      : {0} | Audio: {1}" -f $dpFixTxt, (Get-DpAudioStatus)))
  } else {
    Write-Host (T '  [ОШИБКА] Драйвер для AMD BC-160 ещё не установлен!' '  [ERROR] AMD BC-160 driver is not installed yet!') -ForegroundColor Red
    $issues.Add((T 'Не установлен драйвер BC-160' 'BC-160 driver is not installed'))
  }

  # 2. Windows security & certificates
  Write-Host (T "`n[2] ЗАЩИТА WINDOWS И СЕРТИФИКАТЫ" "`n[2] WINDOWS SECURITY & CERTIFICATES") -ForegroundColor Yellow
  $sbState = T 'Не определено (Legacy BIOS или нет прав)' 'Unknown (Legacy BIOS or no access)'
  try {
    $sb = Confirm-SecureBootUEFI -ErrorAction Stop
    $sbState = if ($sb) { T 'Включён (отлично — подходит для Vanguard / Faceit / EAC)' 'Enabled (good — ready for Vanguard / Faceit / EAC)' } else { T 'Выключен (некоторые античиты требуют Secure Boot в BIOS)' 'Disabled (some anti-cheats require Secure Boot in BIOS)' }
  } catch {}
  Write-Host (T ("  Secure Boot      : {0}" -f $sbState) ("  Secure Boot      : {0}" -f $sbState))

  $tsOn = $false
  try {
    $bcd = (& bcdedit.exe /enum '{current}' 2>$null) -join "`n"
    if ($bcd -match 'testsigning\s+Yes') { $tsOn = $true }
  } catch {}
  if ($tsOn) {
    Write-Host (T '  Тестовый режим   : ВКЛЮЧЁН — античиты (EAC / BattlEye / Vanguard) могут блокировать вход!' '  Test Signing     : ENABLED — anti-cheats (EAC / BattlEye / Vanguard) may block launch!') -ForegroundColor Red
    $issues.Add((T 'Включён тестовый режим Windows (TestSigning)' 'Windows Test Signing mode is ON'))
  } else {
    Write-Host (T '  Тестовый режим   : Выключен (норма — стандартная защита Windows)' '  Test Signing     : Disabled (good — standard Windows protection)') -ForegroundColor Green
  }

  $ridCount = 0
  foreach ($rc in $RidCerts) {
    $hit = Get-ChildItem ("Cert:\LocalMachine\{0}" -f $rc.Store) -ErrorAction SilentlyContinue | Where-Object { $_.Thumbprint -eq $rc.Thumb }
    if ($hit) {
      $ridCount++
      Write-Host (T ("  [ПРОБЛЕМА] Найден самоподписанный сертификат Radeon.ID: {0}" -f $rc.Name) ("  [ISSUE] Found self-signed Radeon.ID certificate: {0}" -f $rc.Name)) -ForegroundColor Red
      $issues.Add((T "Остался сертификат Radeon.ID ($($rc.Name))" "Leftover Radeon.ID certificate ($($rc.Name))"))
    }
  }
  if ($ridCount -eq 0) {
    Write-Host (T '  Сертификаты R.ID : Чисто (сторонних самоподписанных сертификатов нет)' '  R.ID Certs       : Clean (zero third-party self-signed certificates)') -ForegroundColor Green
  }

  # 3. Core System32 DLLs
  Write-Host (T "`n[3] СИСТЕМНЫЕ БИБЛИОТЕКИ WINDOWS (System32)" "`n[3] CORE WINDOWS LIBRARIES (System32)") -ForegroundColor Yellow
  $sysFiles = @(
    @{ Path="$env:SystemRoot\System32\OpenCL.dll";   LabelRu='OpenCL.dll (нужен для Adrenalin и вычислений)'; LabelEn='OpenCL.dll (required by Adrenalin & compute)' },
    @{ Path="$env:SystemRoot\System32\vulkan-1.dll"; LabelRu='vulkan-1.dll (системный загрузчик Vulkan)';     LabelEn='vulkan-1.dll (Vulkan loader)' },
    @{ Path="$env:SystemRoot\System32\atiadlxx.dll"; LabelRu='atiadlxx.dll (управление картой / датчики)';    LabelEn='atiadlxx.dll (GPU sensors & control)' },
    @{ Path="$env:SystemRoot\System32\amdadlx64.dll";LabelRu='amdadlx64.dll (интерфейс Adrenalin ADLX)';      LabelEn='amdadlx64.dll (Adrenalin ADLX API)' }
  )
  foreach ($sf in $sysFiles) {
    $lbl = T $sf.LabelRu $sf.LabelEn
    if (Test-Path -LiteralPath $sf.Path) {
      $sg = Get-AuthenticodeSignature -LiteralPath $sf.Path
      $cn = if ($sg.SignerCertificate) { ($sg.SignerCertificate.Subject -replace '.*CN=([^,]+).*','$1') } else { 'НЕТ ПОДПИСИ' }
      if ($sg.Status -eq 'Valid') {
        Write-Host ("  [OK] {0,-44} -> {1}" -f $lbl, (T "Официальная подпись ($cn)" "Official signature ($cn)")) -ForegroundColor Green
      } else {
        Write-Host ("  [!!] {0,-44} -> {1}" -f $lbl, (T "НЕПОДПИСАН / повреждён ($($sg.Status))" "UNSIGNED / invalid ($($sg.Status))")) -ForegroundColor Red
        $issues.Add((T "Нет подписи у $(Split-Path $sf.Path -Leaf)" "Unsigned $(Split-Path $sf.Path -Leaf)"))
      }
    } else {
      Write-Host ("  [!!] {0,-44} -> {1}" -f $lbl, (T 'ФАЙЛ ОТСУТСТВУЕТ (нажмите «Починить Adrenalin»)' 'FILE MISSING (click Repair Adrenalin)')) -ForegroundColor Red
      if ($sf.Path -match 'OpenCL\.dll') { $issues.Add((T 'Отсутствует System32\OpenCL.dll (нажмите «Починить Adrenalin»)' 'Missing System32\OpenCL.dll (click Repair Adrenalin)')) }
    }
  }

  # 4. Graphics UMD 26.12.1 DLLs (check native DriverStore on 26.12.1, or TargetUmdDir if swapped/FSR4)
  $activeUmdCheckDir = if ($bc -and $bc.Dx12Path -and (Test-Path -LiteralPath $bc.Dx12Path)) { Split-Path $bc.Dx12Path -Parent } elseif (Test-Path -LiteralPath $TargetUmdDir) { $TargetUmdDir } else { $null }
  if ($activeUmdCheckDir -and (Test-Path -LiteralPath $activeUmdCheckDir)) {
    Write-Host (T "`n[4] ГРАФИЧЕСКИЕ БИБЛИОТЕКИ (UMD 26.12.1 — DX12 / Vulkan / OpenGL)" "`n[4] GRAPHICS LIBRARIES (UMD 26.12.1 — DX12 / Vulkan / OpenGL)") -ForegroundColor Yellow
    $umdFiles = @(
      @{ Name='amdkmdag.sys';   LabelRu='amdkmdag.sys (ядро драйвера WHQL)'; LabelEn='amdkmdag.sys (WHQL kernel driver)' },
      @{ Name='amdxc64.dll';    LabelRu='amdxc64.dll (DirectX 12 — 64 бит)'; LabelEn='amdxc64.dll (DirectX 12 64-bit)' },
      @{ Name='amdxcffx64.dll'; LabelRu='amdxcffx64.dll (модуль FSR 4)';     LabelEn='amdxcffx64.dll (FSR 4 module)' },
      @{ Name='amdxc32.dll';    LabelRu='amdxc32.dll (DirectX 12 — 32 бит)'; LabelEn='amdxc32.dll (DirectX 12 32-bit)' },
      @{ Name='amdvlk64.dll';   LabelRu='amdvlk64.dll (Vulkan драйвер)';     LabelEn='amdvlk64.dll (Vulkan driver)' },
      @{ Name='atio6axx.dll';   LabelRu='atio6axx.dll (OpenGL драйвер)';     LabelEn='atio6axx.dll (OpenGL driver)' }
    )
    foreach ($uf in $umdFiles) {
      $fp = Join-Path $activeUmdCheckDir $uf.Name
      if ($uf.Name -eq 'amdkmdag.sys' -and (-not (Test-Path -LiteralPath $fp))) {
        $dsF = Get-DriverStoreFfxPath $bc
        if ($dsF) { $fp = Join-Path (Split-Path $dsF -Parent) 'amdkmdag.sys' }
      }
      $lbl = T $uf.LabelRu $uf.LabelEn
      if ($fp -and (Test-Path -LiteralPath $fp)) {
        $sg = Get-AuthenticodeSignature -LiteralPath $fp
        if ($sg.Status -eq 'Valid') {
          Write-Host ("  [OK] {0,-38} -> {1}" -f $lbl, (T 'Официальная подпись Microsoft/AMD (чисто для античитов)' 'Official Microsoft/AMD signature (anti-cheat clean)')) -ForegroundColor Green
        } elseif ($uf.Name -in @('amdxc64.dll','amdxcffx64.dll') -and $fsr4Active) {
          Write-Host ("  [!!] {0,-38} -> {1}" -f $lbl, (T 'Патч FSR 4 (ТОЛЬКО одиночные игры! Перед онлайном включите Stock AMD)' 'FSR 4 patch (single-player ONLY! Switch to Stock AMD before online)')) -ForegroundColor Yellow
        } else {
          Write-Host ("  [!!] {0,-38} -> {1}" -f $lbl, (T "ИЗМЕНЁН / нет подписи ($($sg.Status))" "MODIFIED / unsigned ($($sg.Status))")) -ForegroundColor Yellow
          $warnings.Add((T "Библиотека $($uf.Name) без подписи AMD" "$($uf.Name) is not signed by AMD"))
        }
      }
    }
  }

  # 5. Plain-language Final Verdict
  Write-Host "`n===============================================================================" -ForegroundColor Cyan
  if ($issues.Count -eq 0 -and (-not $fsr4Active) -and $warnings.Count -eq 0) {
    Write-Host (T '  ИТОГ: ВСЁ ЧИСТО — ДРАЙВЕР И БИБЛИОТЕКИ С ОФИЦИАЛЬНЫМИ ПОДПИСЯМИ.' '  VERDICT: ALL CLEAR — DRIVER & LIBRARIES CARRY OFFICIAL SIGNATURES.') -ForegroundColor Green
    Write-Host (T '  Можно спокойно играть в онлайн-игры с античитами (EAC, BattlEye, Vanguard, Faceit).' '  Safe for online anti-cheat games (EAC, BattlEye, Vanguard, Faceit).') -ForegroundColor Green
  } elseif ($issues.Count -eq 0 -and $fsr4Active) {
    Write-Host (T '  ИТОГ: СЕЙЧАС АКТИВЕН ПАТЧ FSR 4 (ДЛЯ ОДИНОЧНЫХ ИГР).' '  VERDICT: FSR 4 PATCH IS CURRENTLY ACTIVE (FOR SINGLE-PLAYER GAMES).') -ForegroundColor Yellow
    Write-Host (T '  Перед запуском онлайн-игр с античитами (PUBG / Fortnite / CS2 / Valorant / EAC / BE)' '  Before launching online anti-cheat games (PUBG / Fortnite / CS2 / Valorant / EAC / BE)') -ForegroundColor Yellow
    Write-Host (T '  переключите режим на «Stock AMD (Античит)» в трее (горячая клавиша или клик)!' '  switch to "Stock AMD (Anti-Cheat)" via tray icon (hotkey or click)!') -ForegroundColor Yellow
  } elseif ($issues.Count -eq 0 -and $warnings.Count -gt 0) {
    Write-Host (T '  ИТОГ: КРИТИЧЕСКИХ ПРОБЛЕМ НЕТ, ЕСТЬ ПРЕДУПРЕЖДЕНИЯ:' '  VERDICT: NO CRITICAL ISSUES, WARNINGS FOUND:') -ForegroundColor Yellow
    foreach ($w in $warnings) { Write-Host ("   • $w") -ForegroundColor Yellow }
  } else {
    Write-Host (T '  ИТОГ: НАЙДЕНЫ ПРОБЛЕМЫ — РЕКОМЕНДУЕТСЯ ИСПРАВИТЬ:' '  VERDICT: ISSUES FOUND — RECOMMENDED TO FIX:') -ForegroundColor Red
    foreach ($i in $issues) { Write-Host ("   • $i") -ForegroundColor Red }
    foreach ($w in $warnings) { Write-Host ("   • $w") -ForegroundColor Yellow }
    if ($fsr4Active) { Write-Host (T '   • Активен FSR 4 — перед онлайн-играми переключите в Stock AMD (Античит).' '   • FSR 4 is active — switch to Stock AMD (Anti-Cheat) before online games.') -ForegroundColor Yellow }
  }
  Write-Host '===============================================================================' -ForegroundColor Cyan
}

if ($GuiAction) {
  if (-not $Lang) { $script:UiLang = 'ru' }
  switch ($GuiAction) {
    'Install'         { Invoke-FullInstall -ForceReinstallKmd:($ForceReinstallKmd -or $CleanInstall) -CleanInstall:$CleanInstall }
    'ApplyHotfix'     {
      Write-Host '[PROGRESS:20]'
      $disp = Get-DisplayTopology
      $apu  = Get-AmdApuInfo
      $bc   = Find-Bc160Adapter
      $hasAmd = ($apu.Kind -ne 'None')
      $userPinnedMiniDp = $false
      if ($bc -and (Test-Path -LiteralPath $bc.PSPath)) {
        $bcCurP = Get-ItemProperty -LiteralPath $bc.PSPath -ErrorAction SilentlyContinue
        if ($bcCurP -and $bcCurP.KMD_EnableDceVmSupport -eq 1 -and $bcCurP.KMD_HybridGraphicsSupport -ne 1) { $userPinnedMiniDp = $true }
      }
      $directDp = ($disp.OnBc160 -or $userPinnedMiniDp -or (-not $hasAmd -and -not $disp.OnNonAmd))
      $isAm5Now = ($apu.Kind -eq 'AM5' -or $disp.OnAm5)
      if ($bc -and $bc.DriverVer -like '32.0.21045.*') {
        Patch-DriverStoreAmdGcf -ReleaseVer $RelVersion | Out-Null
        try {
          $bcPnpNow = Get-PnpDevice -Class Display -PresentOnly -ErrorAction SilentlyContinue | Where-Object { $_.InstanceId -match 'VEN_1002&DEV_7360' } | Select-Object -First 1
          if ($bcPnpNow -and $bcPnpNow.Status -ne 'OK') {
            & $PnpExe /restart-device $bcPnpNow.InstanceId 2>&1 | Out-Null
          }
        } catch {}
      }
      # If upgrading from v4.1.2 (which forced OverlayTestMode=5 on Win11 Hybrid) and user did NOT manually disable MPO, restore stock MPO for full color/HDR
      try {
        $prevVf = Join-Path $CustomRoot 'installed_version.json'
        if (Test-Path -LiteralPath $prevVf) {
          $prevVo = Get-Content -LiteralPath $prevVf -Raw -Encoding UTF8 | ConvertFrom-Json
          $userMpo = (Get-ItemProperty -Path 'HKLM:\SOFTWARE\BC160_Software' -Name 'UserDisabledMpo' -ErrorAction SilentlyContinue).UserDisabledMpo
          if ($prevVo.version -eq '4.1.2' -and $userMpo -ne 1) {
            Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows\Dwm' -Name 'OverlayTestMode' -ErrorAction SilentlyContinue
            Write-Host (T '  [OK] Восстановлен стоковый Windows MPO (исправляет цветопередачу после v4.1.2).' '  [OK] Restored stock Windows MPO (restores v4.1.1 color/HDR quality after v4.1.2).') -ForegroundColor Green
          }
        }
      } catch {}
      Apply-PowerAndStabilityKnobs -IsAm5Kernel:$isAm5Now -DirectDpMode:$directDp -HasAmdIgpu:$hasAmd
      if (-not $directDp) {
        if ($isAm5Now) { Set-HybridMode -Enable:$false -IsAm5Kernel:$true }
        else { Set-HybridMode -Enable:$true -IsAm5Kernel:$false }
      }
      Write-Host '[PROGRESS:45]'
      Ensure-OpenClRuntime
      Ensure-VulkanRuntime
      Sync-SpptProfilesToCustomRoot
      Sync-SoftRtToCustomRoot
      # Safety guard: if BC-160 has no SPPT at all (stuck at raw mining VBIOS 300/600 MHz), apply Safe Stock SPPT
      if ($bc -and (Test-Path -LiteralPath $bc.PSPath)) {
        $hfSppt = (Get-ItemProperty -LiteralPath $bc.PSPath -Name 'PP_PhmSoftPowerPlayTable' -ErrorAction SilentlyContinue).PP_PhmSoftPowerPlayTable
        $safeSpptHf = Join-Path $Od8SrcDir 'bc160_safe_stock_sppt.bin'
        if ((-not $hfSppt -or $hfSppt.Length -lt 1000) -and (Test-Path -LiteralPath $safeSpptHf)) {
          Set-ItemProperty -LiteralPath $bc.PSPath -Name 'PP_PhmSoftPowerPlayTable' -Type Binary -Value ([IO.File]::ReadAllBytes($safeSpptHf)) -ErrorAction SilentlyContinue
          Write-Host (T '  [OK] Восстановлен профиль SPPT (Сток 1570 МГц).' '  [OK] Restored Safe Stock SPPT (1570 MHz).') -ForegroundColor Green
        }
      }
      Set-Bc160FriendlyName 'AMD BC-160'
      if (Test-Path -LiteralPath $PSCommandPath) {
        $dstPs1 = Join-Path $CustomRoot 'Install_BC160_WHQL_v3.0.ps1'
        if ($PSCommandPath -ne $dstPs1) { Copy-Item -LiteralPath $PSCommandPath -Destination $dstPs1 -Force -ErrorAction SilentlyContinue }
      }
      $diagSrc = $DiagScr
      if ($diagSrc -and (Test-Path -LiteralPath $diagSrc)) {
        $diagDst = Join-Path $CustomRoot 'Collect_BC160_Diagnostics.ps1'
        if ($diagSrc -ne $diagDst) { Copy-Item -LiteralPath $diagSrc -Destination $diagDst -Force -ErrorAction SilentlyContinue }
      }
      $audioSrcDir = if (Test-Path -LiteralPath (Join-Path $SelfPackRoot 'Tools\BC160-Audio-Unlocker')) { Join-Path $SelfPackRoot 'Tools\BC160-Audio-Unlocker' } else { Join-Path $PackRoot 'Tools\BC160-Audio-Unlocker' }
      if (Test-Path -LiteralPath $audioSrcDir) {
        $audioDstDir = Join-Path $CustomRoot 'Tools\BC160-Audio-Unlocker'
        New-Item -ItemType Directory -Path $audioDstDir -Force | Out-Null
        Copy-Item -Path (Join-Path $audioSrcDir '*') -Destination $audioDstDir -Recurse -Force -ErrorAction SilentlyContinue
      }
      foreach ($obsolete in @((Join-Path $CustomRoot 'Tools\GameFixes'), (Join-Path $PackRoot 'BC160_FSR4_Tray.exe'), (Join-Path $PackRoot 'Toggle_FSR4.bat'), (Join-Path $Fsr4SrcDir 'BC160_FSR4_Tray.exe'))) {
        if (Test-Path -LiteralPath $obsolete) { Remove-Item -LiteralPath $obsolete -Recurse -Force -ErrorAction SilentlyContinue }
      }
      Get-ChildItem -LiteralPath $CustomRoot -Filter '*.old_*' -Force -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
      $updSrcHf = if (Test-Path -LiteralPath $UpdaterSrc) { $UpdaterSrc } elseif (Test-Path -LiteralPath (Join-Path $SelfPackRoot 'BC160_Updater.exe')) { Join-Path $SelfPackRoot 'BC160_Updater.exe' } else { Join-Path $PackRoot 'BC160_Updater.exe' }
      $updDstHf = Join-Path $CustomRoot 'BC160_Updater.exe'
      if ((Test-Path -LiteralPath $updSrcHf) -and ($updSrcHf -ne $updDstHf)) {
        try { Copy-Item -LiteralPath $updSrcHf -Destination $updDstHf -Force -ErrorAction Stop } catch {}
      }
      Register-DesktopContextMenu -Enable:$true
      try {
        $enumRawHf = (& $PnpExe /enum-drivers 2>&1) -join "`n"
        foreach ($blk in ($enumRawHf -split "(\r?\n){2,}")) {
          if ($blk -match 'Original Name:\s*amdwddme\.inf' -and $blk -match 'Published Name:\s*(oem\d+\.inf)') {
            & $PnpExe /delete-driver $Matches[1] /uninstall /force 2>&1 | Out-Null
          }
        }
      } catch {}
      Clear-StaleNvidiaHighPerfAdapter
      if ($hasAmd -and $apu.InstanceId) {
        $secInfNow = ''
        try { $secInfNow = [string](Get-PnpDeviceProperty -InstanceId $apu.InstanceId -KeyName 'DEVPKEY_Device_DriverInfPath' -ErrorAction SilentlyContinue).Data } catch {}
        if ($secInfNow -match 'display\.inf') {
          if ($apu.IsNative26) {
            $inf26Now = Get-KernelInfPath $KernelDefs['26.12.1']
            if ($inf26Now) {
              Ensure-WhqlSetupApiType
              [bool]$nrFix = $false
              $rcFix = [Bc160WhqlBind]::InstallCompatibleWhqlByInstance($inf26Now, $apu.InstanceId, [ref]$nrFix)
              if ($rcFix -eq 0) { Write-Host ("  [OK] GPU 2: {0}." -f [Bc160WhqlBind]::LastBoundDesc) -ForegroundColor Green }
            }
          } else {
            Install-SecondaryAmdFromMsCatalog $apu | Out-Null
          }
        }
      }
      Apply-Re9Dx12Fix | Out-Null
      Write-Host '[PROGRESS:70]'
      # Migrate any legacy patched DriverStore to clean WHQL + zero-tray FSR 4 Auto-Proxy
      if ($bc -and $bc.DriverVer -like '32.0.21045.*') {
        $hadFsr4 = (Test-Path -LiteralPath (Join-Path $CustomRoot 'BC160_FSR4_Tray.exe')) `
                -or (Test-Path -LiteralPath (Join-Path $CustomRoot 'BC160_FSR4_Auto.exe')) `
                -or (Test-Path -LiteralPath $Fsr4AssetsDir) `
                -or (Test-Path -LiteralPath 'HKLM:\SOFTWARE\BC160_FSR4')
        if ($hadFsr4) {
          $curNow = Get-CurrentFsr4Mode $bc
          $hadNavi12 = Test-Path -LiteralPath (Join-Path $CustomRoot 'FSR4_Navi12\amd_fidelityfx_upscaler_dx12.dll')
          $wantMode = if ($curNow -match 'Full') { 'Full412' }
                      elseif ($curNow -match 'Выкл|Off|Stock|Чистый') { 'Stock' }
                      elseif ($curNow -match 'Lite' -and $hadNavi12) { 'Lite412' }
                      else { 'Navi12' }
          try { Set-Fsr4Mode -Mode $wantMode } catch { Write-Host ("  [WARN] FSR 4 sync: " + $_.Exception.Message) -ForegroundColor Yellow }
        } else {
          Restore-CleanWhqlDriverStore $bc
        }
      }
      $ed = if (Test-Path -LiteralPath (Join-Path $CustomRoot 'BC160_FSR4_Auto.exe')) { 'FSR4-Auto' } else { 'Clean' }
      $kv = if ($bc -and $bc.DriverVer) { $bc.DriverVer } else { '32.0.21045.35002' }
      $safeDir = ''
      if ((Test-Path -LiteralPath (Join-Path $PackRoot 'BC160_Installer.exe')) -and (Test-Path -LiteralPath (Join-Path $PackRoot 'Data\KMD_26.12.1')) -and ($PackRoot.TrimEnd('\') -ne [IO.Path]::GetPathRoot($PackRoot).TrimEnd('\'))) {
        $safeDir = $PackRoot
      } else {
        $oldVf = Join-Path $CustomRoot 'installed_version.json'
        if (Test-Path -LiteralPath $oldVf) {
          try {
            $oldVo = Get-Content -LiteralPath $oldVf -Raw -Encoding UTF8 | ConvertFrom-Json
            if ($oldVo.install_dir -and (Test-Path -LiteralPath (Join-Path $oldVo.install_dir 'BC160_Installer.exe')) -and (Test-Path -LiteralPath (Join-Path $oldVo.install_dir 'Data\KMD_26.12.1')) -and ($oldVo.install_dir.TrimEnd('\') -ne [IO.Path]::GetPathRoot($oldVo.install_dir).TrimEnd('\'))) {
              $safeDir = $oldVo.install_dir
            }
          } catch {}
        }
      }
      $verObj = [ordered]@{ version = '4.2.8'; edition = $ed; kernel = $kv; umd = $SwVersion; install_dir = $safeDir; installed_at = (Get-Date -Format 'yyyy-MM-dd HH:mm:ss') }
      [System.IO.File]::WriteAllText((Join-Path $CustomRoot 'installed_version.json'), ($verObj | ConvertTo-Json -Depth 3), (New-Object System.Text.UTF8Encoding($false)))
      Write-Host '[PROGRESS:100]'
    }
    'FixRe9'          { Apply-Re9Dx12Fix | Out-Null; Write-Host '[PROGRESS:100]' }
    'FixSecondAmd'    {
      $apu2 = Get-AmdApuInfo
      if ($apu2.Kind -eq 'None') { Write-Host (T '  [INFO] Вторая видеокарта AMD не обнаружена.' '  [INFO] No secondary AMD GPU detected.') -ForegroundColor Yellow }
      elseif ($apu2.IsNative26) {
        $inf26Now = Get-KernelInfPath $KernelDefs['26.12.1']
        if ($inf26Now) { Ensure-WhqlSetupApiType; [bool]$nr2 = $false; [void][Bc160WhqlBind]::InstallCompatibleWhqlByInstance($inf26Now, $apu2.InstanceId, [ref]$nr2) }
      } else { Install-SecondaryAmdFromMsCatalog $apu2 | Out-Null }
      Write-Host '[PROGRESS:100]'
    }
    'CleanAmdOnly'    { Write-Host '[PROGRESS:20]'; Invoke-CleanAmdDrivers; Write-Host '[PROGRESS:100]' }
    'RepairAdrenalin' { Write-Host '[PROGRESS:20]'; Install-Adrenalin26112AndTuning -EnableOd8Bridge:($EnableOd8Choice -notmatch '^(no|false|0|n)$'); Apply-Re9Dx12Fix | Out-Null; Write-Host '[PROGRESS:100]' }
    'ApplySppt'        { Apply-SpptSelection -ForcePrompt; Write-Host '[PROGRESS:100]' }
    'SetSpptSafe'      { Apply-SpptSelection -ForcePrompt -ExplicitChoice 'safe'; Write-Host '[PROGRESS:100]' }
    'SetSpptUndervolt' { Apply-SpptSelection -ForcePrompt -ExplicitChoice 'undervolt'; Write-Host '[PROGRESS:100]' }
    'SetSpptOc'        { Apply-SpptSelection -ForcePrompt -ExplicitChoice 'oc'; Write-Host '[PROGRESS:100]' }
    'SetSpptNone'      { Apply-SpptSelection -ForcePrompt -ExplicitChoice 'none'; Write-Host '[PROGRESS:100]' }
    'ToggleUmdOn'     { Enable-SignedUmd26112; Write-Host '[PROGRESS:100]' }
    'ToggleUmdOff'    { Restore-StockUmd; Write-Host '[PROGRESS:100]' }
    'ToggleOd8On'     { Sync-AdlAndTuningBridge -EnableBridge:$true; Write-Host '[PROGRESS:100]' }
    'ToggleOd8Off'    { Sync-AdlAndTuningBridge -EnableBridge:$false; Write-Host '[PROGRESS:100]' }
    'ToggleHybridOn'  { Set-HybridMode -Enable:$true; Write-Host '[PROGRESS:100]' }
    'ToggleHybridOff' { Set-HybridMode -Enable:$false; Write-Host '[PROGRESS:100]' }
    'ToggleMpoOff'    {
      if (-not (Test-Path 'HKLM:\SOFTWARE\BC160_Software')) { New-Item -Path 'HKLM:\SOFTWARE\BC160_Software' -Force | Out-Null }
      Set-ItemProperty -Path 'HKLM:\SOFTWARE\BC160_Software' -Name 'UserDisabledMpo' -Type DWord -Value 1 -Force -ErrorAction SilentlyContinue
      Set-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows\Dwm' -Name 'OverlayTestMode' -Type DWord -Value 5 -Force
      Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\GraphicsDrivers' -Name 'DisableOverlays' -Type DWord -Value 1 -Force -ErrorAction SilentlyContinue
      if ([Environment]::OSVersion.Version.Build -ge 22000) {
        Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\GraphicsDrivers' -Name 'HwSchMode' -Type DWord -Value 1 -Force -ErrorAction SilentlyContinue
        Set-Bc160DefaultHighPerfGpu
      }
      Write-Host '[OK] Windows MPO disabled (OverlayTestMode=5 + DisableOverlays=1, Win11 24H2 safe). Reboot to apply.'
      Write-Host '[PROGRESS:100]'
    }
    'ToggleMpoOn'     {
      Remove-ItemProperty -Path 'HKLM:\SOFTWARE\BC160_Software' -Name 'UserDisabledMpo' -ErrorAction SilentlyContinue
      Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows\Dwm' -Name 'OverlayTestMode' -ErrorAction SilentlyContinue
      Remove-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\GraphicsDrivers' -Name 'DisableOverlays' -ErrorAction SilentlyContinue
      Write-Host '[OK] Windows MPO restored to stock (OverlayTestMode & DisableOverlays removed). Reboot to apply.'
      Write-Host '[PROGRESS:100]'
    }
    'InstallBootWake' { Install-Am5BootWakeTask; Write-Host '[PROGRESS:100]' }
    'RemoveBootWake'  { Remove-Am5BootWakeTask; Write-Host '[PROGRESS:100]' }
    'VerifyEac'       { Invoke-LiveVerifyAndEac; Write-Host '[PROGRESS:100]' }
    'AudioUnlocker'   { Invoke-AudioUnlocker; Write-Host '[PROGRESS:100]' }
    'InstallMpt'      { Install-MorePowerTool; Write-Host '[PROGRESS:100]' }
    'LaunchMpt'       {
      $mptRun = if (Test-Path -LiteralPath (Join-Path $CustomRoot 'Tools\MorePowerTool\MorePowerTool_BC160.exe')) { Join-Path $CustomRoot 'Tools\MorePowerTool\MorePowerTool_BC160.exe' } else { $MptSrcExe }
      if (Test-Path -LiteralPath $mptRun) { Start-Process -FilePath $mptRun }
      Write-Host '[PROGRESS:100]'
    }
    'CollectDiag'     { if (Test-Path -LiteralPath $DiagScr) { & $DiagScr -Lang $script:UiLang -Silent }; Write-Host '[PROGRESS:100]' }
    'SetFsr4Navi12'        { Set-Fsr4Mode -Mode 'Navi12'; Write-Host '[PROGRESS:100]' }
    'SetFsr4Lite'          { Set-Fsr4Mode -Mode 'Lite412'; Write-Host '[PROGRESS:100]' }
    'SetFsr4Full'          { Set-Fsr4Mode -Mode 'Full412'; Write-Host '[PROGRESS:100]' }
    'SetFsr4Stock'         { Set-Fsr4Mode -Mode 'Stock'; Write-Host '[PROGRESS:100]' }
    'ScanFsr4Games'        { Install-Fsr4AutoProxy -RunScan; Write-Host '[PROGRESS:100]' }
    'LaunchTray'           { Install-Fsr4AutoProxy -RunScan; Write-Host '[PROGRESS:100]' }
    'RegisterDesktopMenu'  { Register-DesktopContextMenu -Enable:$true; Write-Host '[PROGRESS:100]' }
    'UnregisterDesktopMenu'{ Register-DesktopContextMenu -Enable:$false; Write-Host '[PROGRESS:100]' }
  }
  exit 0
}
Select-Language
if ($Fsr4Menu) {
  Show-Fsr4SwitcherMenu
  exit 0
}
while ($true) {
  Clear-Host
  $bc = Find-Bc160Adapter
  $umdState = Get-CurrentUmdMode $bc
  $fsrState = Get-CurrentFsr4Mode $bc
  Write-Host '===============================================================================' -ForegroundColor Cyan
  Write-Host '  AMD BC-160 Official Native WHQL 26.12.1 v4.1 + FSR 4.1.2 — by @Ex1zeQuat' -ForegroundColor Cyan
  Write-Host '  26.12.1 Native (Mini-DP / AM5 / Intel / NV) + MS Catalog (Vega / RX500 / R7-R9) + FSR 4' -ForegroundColor DarkGray
  Write-Host '===============================================================================' -ForegroundColor Cyan
  if ($bc) {
    Write-Host ("  GPU    : {0} | WHQL KMD: {1} ({2})" -f $bc.Desc, $bc.DriverVer, $bc.InfPath) -ForegroundColor Green
    Write-Host ("  UMD    : {0}" -f $umdState) -ForegroundColor Cyan
    Write-Host ("  FSR 4  : {0}" -f $fsrState) -ForegroundColor $(if ($fsrState -match 'FSR 4'){'Green'}else{'Yellow'})
    Write-Host ("  Tuning : {0}" -f (Get-Od8BridgeStatus)) -ForegroundColor White
    Write-Host ("  Audio  : {0}" -f (Get-DpAudioStatus)) -ForegroundColor $(if ((Get-DpAudioStatus) -match 'AB38'){'Green'}else{'Yellow'})
  } else {
    Write-Host (T '  GPU    : Драйвер AMD ещё не установлен' '  GPU    : No AMD driver installed yet') -ForegroundColor Yellow
  }
  Write-Host '-------------------------------------------------------------------------------'
  Write-Host (T '  [1] УМНАЯ установка в 1 клик (Нативный WHQL 26.12.1 + авто-MS Catalog GPU2 + FSR 4)' '  [1] SMART 1-Click Install (Native WHQL 26.12.1 + auto MS Catalog GPU2 + FSR 4)') -ForegroundColor Green
  Write-Host (T '  [2] Принудительная переустановка ядра WHQL 26.12.1 (+ повторный патч amdgcf.dat)' '  [2] Force-Reinstall Native WHQL 26.12.1 (+ re-apply amdgcf.dat)') -ForegroundColor Yellow
  Write-Host (T '  [3] Переустановить / починить Adrenalin 26.12.1 + ReLive + Настройки разгона' '  [3] Install / Repair Adrenalin 26.12.1 + ReLive + Tuning / OC Unlock') -ForegroundColor Cyan
  Write-Host (T '  [4] Настроить SPPT (Safe Stock 1570 МГц / OC 1800 МГц / Убрать SPPT)' '  [4] Configure SPPT (Safe Stock 1570 MHz / OC 1800 MHz / Remove SPPT)')
  Write-Host (T '  [5] Переключатели: UMD 26.12.1 <-> Сток | OD8 Bridge (EAC) | Hybrid Mode' '  [5] Toggles: UMD 26.12.1 <-> Stock | OD8 Bridge (EAC) | Hybrid Mode')
  Write-Host (T '  [6] Проверить подписи DLL, Mini-DP Fix и чистоту для Easy Anti-Cheat (EAC)' '  [6] Verify All DLL Signatures, Mini-DP Fix & Easy Anti-Cheat (EAC) Audit') -ForegroundColor Yellow
  Write-Host (T '  [7] Анлокер звука по Mini-DP / HDMI (PCI 1002:AB38, UEFI, Secure Boot ON!)' '  [7] Mini-DP / HDMI Audio Unlocker (PCI 1002:AB38, UEFI, Secure Boot ON!)') -ForegroundColor Green
  Write-Host (T '  [8] AM5 BootWake (авто-снятие Кода 43 при старте Windows)' '  [8] AM5 BootWake (auto-fix cold boot Code 43 on AM5)') -ForegroundColor Magenta
  Write-Host (T '  [9] Очистка хвостов R.ID + собрать диагностику в .txt' '  [9] Purge R.ID leftovers + Collect PC Diagnostics to .txt')
  Write-Host (T '  [F] Переключатель FSR 4 / Античит (FSR 4.1.2 Lite <-> Чистый AMD + Трей)' '  [F] FSR 4 / Anti-Cheat Switcher (FSR 4.1.2 Lite <-> Stock Signed AMD + Tray)') -ForegroundColor Green
  Write-Host (T '  [U] Центр обновлений и бэкапов (BC160_Updater.exe — откат в 1 клик)' '  [U] Updater & Backup Manager (BC160_Updater.exe — 1-click rollback)') -ForegroundColor Cyan
  Write-Host (T '  [0] Выход' '  [0] Exit')
  Write-Host '===============================================================================' -ForegroundColor Cyan
  $ch = (Read-Host (T 'Выберите [0-9 / F / U]' 'Select [0-9 / F / U]')).Trim().ToUpper()
  switch ($ch) {
    '1' { Invoke-FullInstall; Pause-Key }
    '2' { Invoke-FullInstall -ForceManualKernel -ForceReinstallKmd; Pause-Key }
    '3' { Install-Adrenalin26112AndTuning -EnableOd8Bridge:$true; Pause-Key }
    '4' { Apply-SpptSelection -ForcePrompt; Pause-Key }
    '5' {
      Write-Host (T "`n  [1] Включить подписанный UMD 26.12.1" "`n  [1] Enable Signed UMD 26.12.1") -ForegroundColor Green
      Write-Host (T "  [2] Откатить UMD на сток WHQL" "  [2] Rollback UMD to stock WHQL") -ForegroundColor Yellow
      Write-Host (T "  [3] Включить OD8 Tuning Bridge (все ползунки в Adrenalin)" "  [3] Enable OD8 Tuning Bridge (full Adrenalin OC sliders)") -ForegroundColor Cyan
      Write-Host (T "  [4] Выключить OD8 Tuning Bridge (строгий EAC режим — 0 неподписанных DLL)" "  [4] Disable OD8 Tuning Bridge (strict EAC mode — 0 unsigned DLLs)") -ForegroundColor Yellow
      Write-Host (T "  [5] Включить Hybrid Mode (для слепой карты)" "  [5] Enable Hybrid Mode (for headless BC-160)")
      Write-Host (T "  [6] Выключить Hybrid Mode (для Mini-DP)" "  [6] Disable Hybrid Mode (for Mini-DP BC-160)")
      $sub = (Read-Host (T '  Выбор [1-6]' '  Select [1-6]')).Trim()
      switch ($sub) {
        '1' { Enable-SignedUmd26112 }
        '2' { Restore-StockUmd }
        '3' { Sync-AdlAndTuningBridge -EnableBridge:$true }
        '4' { Sync-AdlAndTuningBridge -EnableBridge:$false }
        '5' { Set-HybridMode -Enable:$true }
        '6' { Set-HybridMode -Enable:$false }
      }
      Pause-Key
    }
    '6' { Invoke-LiveVerifyAndEac; Pause-Key }
    '7' { Invoke-AudioUnlocker; Pause-Key }
    '8' {
      $st = if (Get-ScheduledTask -TaskName 'BC160_AM5_BootWake' -ErrorAction SilentlyContinue) { 'ON' } else { 'OFF' }
      Write-Host ("`n  AM5 BootWake status: {0}" -f $st) -ForegroundColor Cyan
      Write-Host (T '  [1] Установить BootWake | [2] Удалить BootWake' '  [1] Install BootWake | [2] Remove BootWake')
      $bw = (Read-Host (T '  Выбор [1-2]' '  Select [1-2]')).Trim()
      if ($bw -eq '1') { Install-Am5BootWakeTask } elseif ($bw -eq '2') { Remove-Am5BootWakeTask }
      Pause-Key
    }
    '9' {
      Purge-EacLeftovers -KeepCustomUmd
      if (Test-Path -LiteralPath $DiagScr) { & $DiagScr -Lang $script:UiLang }
      Pause-Key
    }
    'F'  { Show-Fsr4SwitcherMenu }
    '10' { Show-Fsr4SwitcherMenu }
    'U'  {
      $uExe = if (Test-Path -LiteralPath (Join-Path $CustomRoot 'BC160_Updater.exe')) { Join-Path $CustomRoot 'BC160_Updater.exe' } elseif (Test-Path -LiteralPath $UpdaterSrc) { $UpdaterSrc } else { Join-Path $PackRoot 'BC160_Updater.exe' }
      if (Test-Path -LiteralPath $uExe) { Start-Process -FilePath $uExe }
      else { Write-Host '  [ERROR] BC160_Updater.exe not found.' -ForegroundColor Red; Pause-Key }
    }
    '0'  { exit 0 }
  }
}
