@echo off
chcp 65001 >nul
title AMD BC-160 - Hybrid SDMA A/B Test Tool (26.12.1)
set "BC160_SELF=%~f0"
set "BC160_DIR=%~dp0"
set "BC160_ARG=%~1"
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "$raw=[IO.File]::ReadAllText($env:BC160_SELF,[Text.Encoding]::UTF8); $m='#__PS_'+'PAYLOAD__'; $i=$raw.IndexOf($m); if($i -lt 0){throw 'Payload marker missing'}; Invoke-Expression $raw.Substring($i+$m.Length)"
exit /b %ERRORLEVEL%
#__PS_PAYLOAD__
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8

$ScriptVer = '1.0'
$ArgMode   = if ($env:BC160_ARG) { $env:BC160_ARG.Trim().ToLowerInvariant() } else { '' }
$WorkDir   = $env:BC160_DIR.TrimEnd('\')

# Auto-elevate to Administrator unless running read-only 'selftest'
if ($ArgMode -ne 'selftest') {
    $id = [Security.Principal.WindowsIdentity]::GetCurrent()
    $pr = New-Object Security.Principal.WindowsPrincipal($id)
    if (-not $pr.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        $argList = if ($ArgMode) { "`"$ArgMode`"" } else { $null }
        if ($argList) {
            Start-Process -FilePath $env:BC160_SELF -ArgumentList $argList -WorkingDirectory $WorkDir -Verb RunAs
        } else {
            Start-Process -FilePath $env:BC160_SELF -WorkingDirectory $WorkDir -Verb RunAs
        }
        exit 0
    }
}

$ClassRoot    = 'HKLM:\SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}'
$ServicesRoot = 'HKLM:\SYSTEM\CurrentControlSet\Services'
$BackupDir    = Join-Path $WorkDir 'BC160_Hybrid_SDMA_Backup'
$BackupFile   = Join-Path $BackupDir 'original_backup.json'
$StateFile    = Join-Path $BackupDir 'active_profile.txt'
$ReportFile   = Join-Path $WorkDir 'BC160_Hybrid_SDMA_Report.txt'

# All KMD/SDMA/Cross-Adapter DWORD keys managed by the A/B profiles (strictly verified in 26.12.1 amdkmdag.sys)
$ManagedKeys = @(
    'KMD_BackingStoreMgrEnabled',
    'KMD_EnableContextBasedPowerManagement',
    'DisableDrmdmaPowerGating',
    'DisableDrmdmaMGCG',
    'DisableSdmaMGCG',
    'DisableSdmaMGLS',
    'KMD_EnableSDMAPreemption',
    'KMD_EnableSdmaRefetchPageBugWA',
    'KMD_DisableSDMANode',
    'KMD_EnableCPDMACopy',
    'KMD_HybridGraphicsLocalDisplaySupport',
    'KMD_PollFence'
)

# Extra read-only diagnostic keys shown in status & report
$InfoKeys = @(
    'KMD_HybridGraphicsSupport',
    'KMD_EnableMultiadapter',
    'KMD_EnableDceVmSupport',
    'KMD_EnableDisplayableSupport',
    'KMD_MPOSupport',
    'KMD_FlipIndependent',
    'KmdEnableHwFlipQueue',
    'PP_GfxOffControl',
    'DisableGfxCGPowerGating',
    'DisableDynamicGfxMGPowerGating'
)

$FallbackSvcNames = @(
    'amduw23g-206915-0f6fb46c',
    'amduw23g-206089-9b4af6e9',
    'amduw23g',
    'amdwddmg',
    'amdkmdag',
    'amdkmdap'
)

# A/B Test Profiles (every profile starts from clean baseline of ManagedKeys so profiles never bleed into each other)
$Profiles = [ordered]@{
    'A' = [ordered]@{
        Title       = 'Profile A: SDMA Stability + BackingStore=0 (Начать с этого)'
        Description = 'Отключает SDMA/DRMDMA power & clock gating, контекстный PM и BackingStoreMgr (как в 24.Q4 Pro / R-ID 2210), не меняя LocalDisplaySupport.'
        Dwords      = [ordered]@{
            'KMD_BackingStoreMgrEnabled'            = 0
            'KMD_EnableContextBasedPowerManagement' = 0
            'DisableDrmdmaPowerGating'              = 1
            'DisableDrmdmaMGCG'                     = 1
            'DisableSdmaMGCG'                       = 1
            'DisableSdmaMGLS'                       = 1
            'KMD_EnableSDMAPreemption'              = 0
            'KMD_EnableSdmaRefetchPageBugWA'        = 1
        }
        DxvaCmPm    = '0'
    }
    'B' = [ordered]@{
        Title       = 'Profile B: Обход SDMA Copy-узла (Profile A + DisableSDMANode + CPDMACopy)'
        Description = 'Всё из Profile A + перевод копирования с проблемного NodeOrdinal=1 (SDMA) на CPDMA/GFX. Если будет Код 43 — сразу [6] Откат.'
        Dwords      = [ordered]@{
            'KMD_BackingStoreMgrEnabled'            = 0
            'KMD_EnableContextBasedPowerManagement' = 0
            'DisableDrmdmaPowerGating'              = 1
            'DisableDrmdmaMGCG'                     = 1
            'DisableSdmaMGCG'                       = 1
            'DisableSdmaMGLS'                       = 1
            'KMD_EnableSDMAPreemption'              = 0
            'KMD_EnableSdmaRefetchPageBugWA'        = 1
            'KMD_DisableSDMANode'                   = 1
            'KMD_EnableCPDMACopy'                   = 1
        }
        DxvaCmPm    = '0'
    }
    'C' = [ordered]@{
        Title       = 'Profile C: Изолированный тест LocalDisplaySupport=1 + BackingStore=0'
        Description = 'Чистая проверка гипотезы из BC160-Comparison-RID-2210.md (только BackingStore=0 и LocalDisplaySupport=1, без SDMA-твиков).'
        Dwords      = [ordered]@{
            'KMD_BackingStoreMgrEnabled'            = 0
            'KMD_HybridGraphicsLocalDisplaySupport' = 1
        }
        DxvaCmPm    = $null
    }
    'D' = [ordered]@{
        Title       = 'Profile D: Комбо (Profile A + LocalDisplaySupport=1 + PollFence=1)'
        Description = 'Стабилизация SDMA + BackingStore=0 + LocalDisplaySupport=1 + опрос fence (KMD_PollFence=1). Если A и C по отдельности не дотянули.'
        Dwords      = [ordered]@{
            'KMD_BackingStoreMgrEnabled'            = 0
            'KMD_EnableContextBasedPowerManagement' = 0
            'DisableDrmdmaPowerGating'              = 1
            'DisableDrmdmaMGCG'                     = 1
            'DisableSdmaMGCG'                       = 1
            'DisableSdmaMGLS'                       = 1
            'KMD_EnableSDMAPreemption'              = 0
            'KMD_EnableSdmaRefetchPageBugWA'        = 1
            'KMD_HybridGraphicsLocalDisplaySupport' = 1
            'KMD_PollFence'                         = 1
        }
        DxvaCmPm    = '0'
    }
}

function Get-RegState([string]$Path, [string]$Name) {
    if (-not (Test-Path -LiteralPath $Path)) { return @{ exists = $false; kind = $null; value = $null } }
    try {
        $k = Get-Item -LiteralPath $Path -ErrorAction Stop
        $raw = $k.GetValue($Name, $null, 'DoNotExpandEnvironmentNames')
        if ($null -eq $raw) { return @{ exists = $false; kind = $null; value = $null } }
        $kind = $k.GetValueKind($Name).ToString()
        $val  = if ($kind -eq 'Binary') { [Convert]::ToBase64String([byte[]]$raw) } else { $raw }
        return @{ exists = $true; kind = $kind; value = $val }
    } catch {
        return @{ exists = $false; kind = $null; value = $null }
    }
}

function Restore-RegState([string]$Path, [string]$Name, $State) {
    if (-not (Test-Path -LiteralPath $Path)) { return }
    if ($null -eq $State -or (-not $State.exists)) {
        Remove-ItemProperty -LiteralPath $Path -Name $Name -ErrorAction SilentlyContinue
        return
    }
    switch ([string]$State.kind) {
        'DWord'        { Set-ItemProperty -LiteralPath $Path -Name $Name -Type DWord        -Value ([int]$State.value) }
        'QWord'        { Set-ItemProperty -LiteralPath $Path -Name $Name -Type QWord        -Value ([long]$State.value) }
        'String'       { Set-ItemProperty -LiteralPath $Path -Name $Name -Type String       -Value ([string]$State.value) }
        'ExpandString' { Set-ItemProperty -LiteralPath $Path -Name $Name -Type ExpandString -Value ([string]$State.value) }
        'MultiString'  { Set-ItemProperty -LiteralPath $Path -Name $Name -Type MultiString  -Value ([string[]]@($State.value)) }
        'Binary'       { Set-ItemProperty -LiteralPath $Path -Name $Name -Type Binary       -Value ([Convert]::FromBase64String([string]$State.value)) }
        default        { Set-ItemProperty -LiteralPath $Path -Name $Name -Value $State.value }
    }
}

function Format-RegVal($State) {
    if ($null -eq $State -or (-not $State.exists)) { return '(нет)' }
    return "$($State.value)"
}

function Get-Bc160Discovery {
    $bcIndices = New-Object 'System.Collections.Generic.HashSet[string]'
    $pciSvcs   = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
    $pciIds    = New-Object 'System.Collections.Generic.List[string]'

    $pciRoot = 'HKLM:\SYSTEM\CurrentControlSet\Enum\PCI'
    if (Test-Path -LiteralPath $pciRoot) {
        Get-ChildItem -LiteralPath $pciRoot -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -match 'VEN_1002&DEV_7360' } | ForEach-Object {
            $devNode = $_.PSChildName
            Get-ChildItem -LiteralPath $_.PSPath -ErrorAction SilentlyContinue | ForEach-Object {
                $p = Get-ItemProperty -LiteralPath $_.PSPath -ErrorAction SilentlyContinue
                if (-not $p) { return }
                $drv = [string]$p.Driver
                $svc = [string]$p.Service
                $pciIds.Add("$devNode\$($_.PSChildName) [Driver=$drv | Service=$svc]")
                if ($drv -and $drv -match '\\(\d{4})$') { [void]$bcIndices.Add($Matches[1]) }
                if ($svc) { [void]$pciSvcs.Add($svc) }
            }
        }
    }

    $allAdapters = @()
    $bcAdapters  = @()
    if (Test-Path -LiteralPath $ClassRoot) {
        Get-ChildItem -LiteralPath $ClassRoot -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -match '^\d{4}$' } | ForEach-Object {
            $p = Get-ItemProperty -LiteralPath $_.PSPath -ErrorAction SilentlyContinue
            if (-not $p) { return }
            $idx  = $_.PSChildName
            $mid  = [string]$p.MatchingDeviceId
            $desc = [string]$p.DriverDesc
            $ver  = [string]$p.DriverVersion
            $inf  = [string]$p.InfPath
            # Strictly BC-160 (PCI 1002:7360) — never touch Intel (8086) or NVIDIA (10DE)
            $isNonAmd = ($mid -match 'ven_8086|ven_10de') -or ($desc -match 'Intel|NVIDIA')
            $isBc = (-not $isNonAmd) -and ($bcIndices.Contains($idx) -or ($mid -match 'ven_1002&dev_7360') -or ($desc -match 'BC-160|5600M'))
            $obj = [PSCustomObject]@{
                Index    = $idx
                PSPath   = $_.PSPath
                RegPath  = "HKLM\SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}\$idx"
                DxvaPath = (Join-Path $_.PSPath 'UMD\DXVA')
                Desc     = $desc
                MatchId  = $mid
                Ver      = $ver
                Inf      = $inf
                IsBc160  = $isBc
            }
            $allAdapters += $obj
            if ($isBc) { $bcAdapters += $obj }
        }
    }

    # Build target AMD KMD service list: active PCI service(s) first, then existing fallback services
    $svcList  = New-Object 'System.Collections.Generic.List[object]'
    $seenSvc  = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
    $candSvcs = New-Object 'System.Collections.Generic.List[string]'
    foreach ($x in $pciSvcs)          { $candSvcs.Add([string]$x) }
    foreach ($x in $FallbackSvcNames) { $candSvcs.Add([string]$x) }
    foreach ($sn in $candSvcs) {
        if ([string]::IsNullOrWhiteSpace($sn)) { continue }
        if ($seenSvc.Contains($sn)) { continue }
        $sp = Join-Path $ServicesRoot $sn
        if (Test-Path -LiteralPath $sp) {
            [void]$seenSvc.Add($sn)
            $svcList.Add([PSCustomObject]@{
                Name     = $sn
                PSPath   = $sp
                RegPath  = "HKLM\SYSTEM\CurrentControlSet\Services\$sn"
                IsActive = $pciSvcs.Contains($sn)
            })
        }
    }

    return [PSCustomObject]@{
        PciEntries  = $pciIds.ToArray()
        AllAdapters = $allAdapters
        BcAdapters  = $bcAdapters
        Services    = $svcList.ToArray()
    }
}

function Get-MonitorTopology {
    $items = @()
    try {
        foreach ($m in @(Get-PnpDevice -Class Monitor -Status OK -ErrorAction Stop)) {
            $par = ''
            try { $par = [string](Get-PnpDeviceProperty -InstanceId $m.InstanceId -KeyName 'DEVPKEY_Device_Parent' -ErrorAction SilentlyContinue).Data } catch {}
            $items += [PSCustomObject]@{
                Name      = $m.FriendlyName
                ParentGpu = $par
                OnBc160   = ($par -match 'VEN_1002&DEV_7360')
            }
        }
    } catch {}
    return $items
}

function Get-ActiveProfileTag {
    if (Test-Path -LiteralPath $StateFile) {
        try { return (Get-Content -LiteralPath $StateFile -Raw -Encoding UTF8).Trim() } catch {}
    }
    return 'Stock (до тестов)'
}

function Ensure-OriginalBackup($Disc) {
    New-Item -ItemType Directory -Force -Path $BackupDir | Out-Null
    if (Test-Path -LiteralPath $BackupFile) {
        Write-Host "[INFO] Используется исходный бэкап (не перезаписан): $BackupFile" -ForegroundColor Gray
        return
    }

    $bakAdapters = @()
    foreach ($a in $Disc.BcAdapters) {
        $vals = @{}
        foreach ($kn in $ManagedKeys) { $vals[$kn] = (Get-RegState $a.PSPath $kn) }
        $dxvaState = Get-RegState $a.DxvaPath 'Cm_EnableContextBasedPowerManagement'
        $bakAdapters += @{
            index    = $a.Index
            psPath   = $a.PSPath
            dxvaPath = $a.DxvaPath
            values   = $vals
            dxvaCmPm = $dxvaState
        }
        # Also save raw reg.exe export as extra safety net
        $regOut = Join-Path $BackupDir ("bc160_class_{0}_orig.reg" -f $a.Index)
        try { & reg.exe export $a.RegPath $regOut /y 2>$null | Out-Null } catch {}
    }

    $bakServices = @()
    foreach ($s in $Disc.Services) {
        $vals = @{}
        foreach ($kn in $ManagedKeys) { $vals[$kn] = (Get-RegState $s.PSPath $kn) }
        $bakServices += @{
            name     = $s.Name
            psPath   = $s.PSPath
            isActive = $s.IsActive
            values   = $vals
        }
        if ($s.IsActive) {
            $regOutS = Join-Path $BackupDir ("bc160_svc_{0}_orig.reg" -f $s.Name)
            try { & reg.exe export $s.RegPath $regOutS /y 2>$null | Out-Null } catch {}
        }
    }

    $bak = @{
        version  = $ScriptVer
        savedAt  = (Get-Date).ToString('yyyy-MM-dd HH:mm:ss')
        adapters = $bakAdapters
        services = $bakServices
    }
    $bak | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $BackupFile -Encoding UTF8
    Write-Host "[OK] Исходный бэкап сохранён: $BackupFile" -ForegroundColor Green
}

function Restore-ManagedKeysFromBackup([bool]$Silent = $false) {
    if (-not (Test-Path -LiteralPath $BackupFile)) {
        if (-not $Silent) {
            Write-Host "[!] Файл бэкапа не найден: $BackupFile" -ForegroundColor Red
        }
        return $false
    }
    $bak = Get-Content -LiteralPath $BackupFile -Raw -Encoding UTF8 | ConvertFrom-Json

    foreach ($a in @($bak.adapters)) {
        if (-not (Test-Path -LiteralPath $a.psPath)) { continue }
        foreach ($kn in $ManagedKeys) {
            $st = $a.values.$kn
            Restore-RegState $a.psPath $kn $st
        }
        if ($a.dxvaPath -and (Test-Path -LiteralPath $a.dxvaPath)) {
            Restore-RegState $a.dxvaPath 'Cm_EnableContextBasedPowerManagement' $a.dxvaCmPm
        }
        if (-not $Silent) {
            Write-Host ("[OK] Восстановлен ключ адаптера BC-160 [{0}]" -f $a.index) -ForegroundColor Green
        }
    }

    foreach ($s in @($bak.services)) {
        if (-not (Test-Path -LiteralPath $s.psPath)) { continue }
        foreach ($kn in $ManagedKeys) {
            $st = $s.values.$kn
            Restore-RegState $s.psPath $kn $st
        }
        if (-not $Silent) {
            Write-Host ("[OK] Восстановлен сервис {0}" -f $s.name) -ForegroundColor Green
        }
    }
    return $true
}

function Set-DwordChecked([string]$Path, [string]$Name, [int]$Value) {
    try {
        Set-ItemProperty -LiteralPath $Path -Name $Name -Type DWord -Value $Value -ErrorAction Stop
        $chk = Get-RegState $Path $Name
        if ($chk.exists -and ([int]$chk.value -eq $Value)) { return $true }
        return $false
    } catch {
        return $false
    }
}

function Apply-TestProfile([string]$ProfId) {
    $prof = $Profiles[$ProfId]
    if (-not $prof) { throw "Unknown profile: $ProfId" }

    $disc = Get-Bc160Discovery
    if ($disc.BcAdapters.Count -eq 0) {
        Write-Host '[!] Адаптер AMD BC-160 (PCI 1002:7360) не найден в реестре.' -ForegroundColor Red
        return
    }

    $mons = @(Get-MonitorTopology)
    $hasMonOnBc = (@($mons | Where-Object { $_.OnBc160 }).Count -gt 0)
    if ($hasMonOnBc) {
        Write-Host ''
        Write-Host '[ВНИМАНИЕ] Обнаружен монитор, подключённый напрямую в Mini-DP BC-160!' -ForegroundColor Yellow
        Write-Host 'Этот A/B тест предназначен для Hybrid Mode (монитор в Intel UHD / NVIDIA).' -ForegroundColor Yellow
        $ans = Read-Host 'Всё равно применить? Введите YES для продолжения'
        if ($ans -ne 'YES') {
            Write-Host '[ОТМЕНА] Никаких изменений не внесено.' -ForegroundColor Gray
            return
        }
    }

    Write-Host ''
    Write-Host ("=== Применение: {0} ===" -f $prof.Title) -ForegroundColor Cyan
    Write-Host ("    {0}" -f $prof.Description) -ForegroundColor Gray

    if ($ProfId -eq 'B') {
        Write-Host '  [!] Profile B отключает аппаратный SDMA-узел (KMD_DisableSDMANode=1).' -ForegroundColor Yellow
        Write-Host '      Монитор на Intel UHD продолжит работать. Если на BC-160 появится Код 43 — запустите этот скрипт и выберите [6] Откат.' -ForegroundColor Yellow
    }

    # 1) Create immutable original backup on very first run
    Ensure-OriginalBackup $disc

    # 2) Reset managed keys back to original baseline first (so switching B -> A or B -> C leaves ZERO leftovers!)
    $null = Restore-ManagedKeysFromBackup -Silent $true
    Write-Host '[OK] Базовое состояние управляемых ключей сброшено перед записью профиля.' -ForegroundColor Gray

    # 3) Write profile keys to BC-160 Class key(s) AND active KMD service key(s)
    $failCount = 0
    foreach ($a in $disc.BcAdapters) {
        Write-Host ("  -> Адаптер BC-160 [{0}] ({1} | {2}):" -f $a.Index, $a.Desc, $a.Ver) -ForegroundColor White
        foreach ($kv in $prof.Dwords.GetEnumerator()) {
            $ok = Set-DwordChecked $a.PSPath $kv.Key ([int]$kv.Value)
            if ($ok) {
                Write-Host ("     [OK]   {0,-40} = {1}" -f $kv.Key, $kv.Value) -ForegroundColor Green
            } else {
                Write-Host ("     [FAIL] {0,-40} = {1} (проверьте права ACL на ключ!)" -f $kv.Key, $kv.Value) -ForegroundColor Red
                $failCount++
            }
        }
        if ($null -ne $prof.DxvaCmPm -and (Test-Path -LiteralPath $a.DxvaPath)) {
            try {
                Set-ItemProperty -LiteralPath $a.DxvaPath -Name 'Cm_EnableContextBasedPowerManagement' -Type String -Value ([string]$prof.DxvaCmPm) -ErrorAction Stop
                Write-Host ("     [OK]   UMD\DXVA\Cm_EnableContextBasedPowerManagement = '{0}'" -f $prof.DxvaCmPm) -ForegroundColor Green
            } catch {
                Write-Host '     [WARN] Не удалось записать UMD\DXVA\Cm_EnableContextBasedPowerManagement' -ForegroundColor Yellow
            }
        }
    }

    # Apply to active AMD KMD service(s) (critical: installer writes KMD_BackingStoreMgrEnabled=1 into Services\amduw23g-206915-0f6fb46c!)
    $activeSvcs = @($disc.Services | Where-Object { $_.IsActive })
    if ($activeSvcs.Count -eq 0) { $activeSvcs = @($disc.Services | Select-Object -First 1) }
    foreach ($s in $activeSvcs) {
        Write-Host ("  -> Активная служба KMD [{0}]:" -f $s.Name) -ForegroundColor White
        foreach ($kv in $prof.Dwords.GetEnumerator()) {
            $ok = Set-DwordChecked $s.PSPath $kv.Key ([int]$kv.Value)
            if ($ok) {
                Write-Host ("     [OK]   {0,-40} = {1}" -f $kv.Key, $kv.Value) -ForegroundColor Green
            } else {
                Write-Host ("     [FAIL] {0,-40} = {1}" -f $kv.Key, $kv.Value) -ForegroundColor Red
                $failCount++
            }
        }
    }

    Set-Content -LiteralPath $StateFile -Value ("Profile $ProfId | " + (Get-Date).ToString('yyyy-MM-dd HH:mm:ss')) -Encoding UTF8

    Write-Host ''
    if ($failCount -eq 0) {
        Write-Host ("[ГОТОВО] Profile {0} успешно применён без ошибок." -f $ProfId) -ForegroundColor Green
    } else {
        Write-Host ("[ВНИМАНИЕ] Profile {0} применён с {1} ошибками записи." -f $ProfId, $failCount) -ForegroundColor Yellow
    }

    Write-Host ''
    Write-Host '=== Порядок проверки (ОБЯЗАТЕЛЬНО) ===' -ForegroundColor Cyan
    Write-Host '  1. Перезагрузите ПК (перезапуск адаптера pnputil на зависшем ядре НЕ делать!).'
    Write-Host '  2. Для чистого теста временно ВЫКЛЮЧИТЕ лимит FPS в RTSS (или закройте RTSS/Afterburner).'
    Write-Host '  3. Прогоните: Check-D3D12.ps1 (4-5 раз) -> PBZ (3-5 запусков подряд) -> ENDER LILIES.'
    Write-Host '  4. После теста выберите [5] Сохранить отчёт и отправьте результат разработчику.'
    Write-Host ''

    $rb = Read-Host 'Перезагрузить ПК сейчас? (Y/N)'
    if ($rb -match '^[YyДд]') {
        shutdown.exe /r /t 5
        exit 0
    }
}

function Build-StatusLines($Disc, [array]$Mons, [bool]$IncludeEvents = $false) {
    $sb = New-Object 'System.Text.StringBuilder'
    $os = Get-CimInstance -ClassName Win32_OperatingSystem -ErrorAction SilentlyContinue
    $osStr = if ($os) { "$($os.Caption) (Build $($os.BuildNumber))" } else { [Environment]::OSVersion.VersionString }

    [void]$sb.AppendLine("========================================================================")
    [void]$sb.AppendLine("  AMD BC-160 Hybrid SDMA A/B Test Tool v$ScriptVer")
    [void]$sb.AppendLine("  Время: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')  |  ОС: $osStr")
    [void]$sb.AppendLine("  Активный профиль : $(Get-ActiveProfileTag)")
    [void]$sb.AppendLine("  Исходный бэкап   : $(if (Test-Path -LiteralPath $BackupFile) { 'ЕСТЬ (' + $BackupFile + ')' } else { 'ещё не создан' })")
    [void]$sb.AppendLine("========================================================================")
    [void]$sb.AppendLine("")

    [void]$sb.AppendLine("--- Видеоадаптеры в реестре ---")
    foreach ($a in $Disc.AllAdapters) {
        $tag = if ($a.IsBc160) { '[BC-160]' } else { '[DISP]  ' }
        [void]$sb.AppendLine(("  {0} [{1}] {2} | ver={3} | inf={4} | id={5}" -f $tag, $a.Index, $a.Desc, $a.Ver, $a.Inf, $a.MatchId))
    }
    [void]$sb.AppendLine("")

    [void]$sb.AppendLine("--- Мониторы ---")
    if ($Mons.Count -eq 0) {
        [void]$sb.AppendLine("  (не определены)")
    } else {
        foreach ($m in $Mons) {
            $where = if ($m.OnBc160) { 'BC-160 Mini-DP' } else { 'Intel/NVIDIA/Other' }
            [void]$sb.AppendLine(("  * {0}  ->  {1} ({2})" -f $m.Name, $where, $m.ParentGpu))
        }
    }
    [void]$sb.AppendLine("")

    foreach ($a in $Disc.BcAdapters) {
        [void]$sb.AppendLine(("--- Ключи BC-160 [Class\{0}] ---" -f $a.Index))
        foreach ($kn in $ManagedKeys) {
            $st = Get-RegState $a.PSPath $kn
            [void]$sb.AppendLine(("  {0,-42} = {1}" -f $kn, (Format-RegVal $st)))
        }
        $dxSt = Get-RegState $a.DxvaPath 'Cm_EnableContextBasedPowerManagement'
        [void]$sb.AppendLine(("  {0,-42} = {1}" -f 'UMD\DXVA\Cm_EnableContextBasedPowerManagement', (Format-RegVal $dxSt)))
        [void]$sb.AppendLine("  [Доп. Hybrid/Power ключи:]")
        foreach ($kn in $InfoKeys) {
            $st = Get-RegState $a.PSPath $kn
            [void]$sb.AppendLine(("    {0,-40} = {1}" -f $kn, (Format-RegVal $st)))
        }
        [void]$sb.AppendLine("")
    }

    [void]$sb.AppendLine("--- Службы AMD KMD ---")
    foreach ($s in $Disc.Services) {
        $act = if ($s.IsActive) { ' [ACTIVE PCI SERVICE]' } else { '' }
        [void]$sb.AppendLine(("  * {0}{1}" -f $s.Name, $act))
        foreach ($kn in $ManagedKeys) {
            $st = Get-RegState $s.PSPath $kn
            if ($st.exists) {
                [void]$sb.AppendLine(("      {0,-38} = {1}" -f $kn, $st.value))
            }
        }
    }

    if ($IncludeEvents) {
        [void]$sb.AppendLine("")
        [void]$sb.AppendLine("--- Последние события Display 4101 / LiveKernelEvent / AppHang (24ч) ---")
        $since = (Get-Date).AddHours(-24)
        try {
            $sysEv = @(Get-WinEvent -FilterHashtable @{ LogName = 'System'; StartTime = $since } -ErrorAction SilentlyContinue |
                Where-Object { $_.ProviderName -match 'Display|amdkmd|amduw|dxgkrnl|WHEA' -or $_.Id -in @(4101, 4109) } |
                Select-Object -First 20)
            if ($sysEv.Count -eq 0) {
                [void]$sb.AppendLine("  System (Display/KMD/WHEA): событий нет.")
            } else {
                foreach ($e in $sysEv) {
                    $msg = (($e.Message -replace '\r?\n', ' ') -replace '\s+', ' ')
                    if ($msg.Length -gt 180) { $msg = $msg.Substring(0, 180) + '...' }
                    [void]$sb.AppendLine(("  [{0}] {1} ID={2}: {3}" -f $e.TimeCreated.ToString('MM-dd HH:mm:ss'), $e.ProviderName, $e.Id, $msg))
                }
            }
        } catch {
            [void]$sb.AppendLine("  (не удалось прочитать System EventLog)")
        }

        try {
            $appEv = @(Get-WinEvent -FilterHashtable @{ LogName = 'Application'; StartTime = $since } -ErrorAction SilentlyContinue |
                Where-Object { $_.Id -in @(1000, 1001, 1002) -and $_.Message -match 'PBZ|EnderLilies|LiveKernelEvent|141|193|amdxc|amdxx|d3d12|d3d11' } |
                Select-Object -First 20)
            if ($appEv.Count -eq 0) {
                [void]$sb.AppendLine("  Application (LiveKernelEvent/PBZ/EnderLilies): событий нет.")
            } else {
                foreach ($e in $appEv) {
                    $msg = (($e.Message -replace '\r?\n', ' ') -replace '\s+', ' ')
                    if ($msg.Length -gt 180) { $msg = $msg.Substring(0, 180) + '...' }
                    [void]$sb.AppendLine(("  [{0}] {1} ID={2}: {3}" -f $e.TimeCreated.ToString('MM-dd HH:mm:ss'), $e.ProviderName, $e.Id, $msg))
                }
            }
        } catch {
            [void]$sb.AppendLine("  (не удалось прочитать Application EventLog)")
        }

        $rtss = @(Get-Process -ErrorAction SilentlyContinue | Where-Object { $_.ProcessName -match '^(RTSS|MSIAfterburner|RTSSHooksLoader64|amdow|AMDRSServ)$' })
        [void]$sb.AppendLine("")
        [void]$sb.AppendLine("--- Активные оверлеи/лимитеры прямо сейчас ---")
        if ($rtss.Count -eq 0) {
            [void]$sb.AppendLine("  (нет)")
        } else {
            [void]$sb.AppendLine("  " + (($rtss | ForEach-Object { $_.ProcessName }) -join ', '))
        }
    }

    return $sb.ToString()
}

function Show-StatusScreen {
    $disc = Get-Bc160Discovery
    $mons = @(Get-MonitorTopology)
    Write-Host (Build-StatusLines $disc $mons $false)
}

function Export-Report {
    $disc = Get-Bc160Discovery
    $mons = @(Get-MonitorTopology)
    $txt = Build-StatusLines $disc $mons $true
    Set-Content -LiteralPath $ReportFile -Value $txt -Encoding UTF8
    Write-Host ''
    Write-Host "[OK] Отчёт сохранён: $ReportFile" -ForegroundColor Green
    Write-Host '     Отправьте этот файл разработчику вместе с результатом запуска игр.' -ForegroundColor Gray
    Write-Host ''
}

function Do-FullRestore {
    Write-Host ''
    Write-Host '=== ПОЛНЫЙ ОТКАТ ИЗ ИСХОДНОГО БЭКАПА ===' -ForegroundColor Yellow
    $ok = Restore-ManagedKeysFromBackup -Silent $false
    if ($ok) {
        Set-Content -LiteralPath $StateFile -Value ('Restored Stock | ' + (Get-Date).ToString('yyyy-MM-dd HH:mm:ss')) -Encoding UTF8
        Write-Host ''
        Write-Host '[ГОТОВО] Все изменённые ключи возвращены в исходное состояние 1-в-1.' -ForegroundColor Green
        Write-Host '         Перезагрузите ПК, чтобы ядро применило исходные параметры.' -ForegroundColor Cyan
        Write-Host ''
        $rb = Read-Host 'Перезагрузить ПК сейчас? (Y/N)'
        if ($rb -match '^[YyДд]') {
            shutdown.exe /r /t 5
            exit 0
        }
    }
}

# --- Non-interactive selftest mode (read-only verification) ---
if ($ArgMode -eq 'selftest') {
    Write-Host '[SELFTEST] Read-only check (no registry modifications)...' -ForegroundColor Cyan
    Show-StatusScreen
    Write-Host '[SELFTEST] PASSED.' -ForegroundColor Green
    exit 0
}

# --- Main interactive loop ---
while ($true) {
    Clear-Host
    Show-StatusScreen
    Write-Host '=== ВЫБЕРИТЕ ДЕЙСТВИЕ (A/B ТЕСТ SDMA / HYBRID 26.12.1) ===' -ForegroundColor Cyan
    Write-Host '  [1] Profile A : SDMA Stability + BackingStore=0         (НАЧАТЬ С ЭТОГО!)' -ForegroundColor Green
    Write-Host '  [2] Profile B : Обход SDMA (Profile A + DisableSDMANode + CPDMACopy)' -ForegroundColor Yellow
    Write-Host '  [3] Profile C : Изолированный тест LocalDisplaySupport=1 + BackingStore=0' -ForegroundColor White
    Write-Host '  [4] Profile D : Комбо (Profile A + LocalDisplaySupport=1 + PollFence=1)' -ForegroundColor White
    Write-Host '  [5] Сохранить отчёт состояния (BC160_Hybrid_SDMA_Report.txt)' -ForegroundColor Gray
    Write-Host '  [6] ПОЛНЫЙ ОТКАТ (восстановить исходные значения реестра из бэкапа)' -ForegroundColor Magenta
    Write-Host '  [0] Выход' -ForegroundColor DarkGray
    Write-Host ''
    $ch = (Read-Host 'Ваш выбор [0-6]').Trim()
    switch ($ch) {
        '1' { Apply-TestProfile 'A'; Pause }
        '2' { Apply-TestProfile 'B'; Pause }
        '3' { Apply-TestProfile 'C'; Pause }
        '4' { Apply-TestProfile 'D'; Pause }
        '5' { Export-Report; Pause }
        '6' { Do-FullRestore; Pause }
        '0' { exit 0 }
        default {
            Write-Host 'Неверный выбор. Введите цифру от 0 до 6.' -ForegroundColor Red
            Start-Sleep -Seconds 1
        }
    }
}
