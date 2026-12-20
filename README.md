# AMD BC-160 Driver Suite

Драйвер и установщик для **AMD BC-160** (и Radeon Pro 5600M) под Windows 10/11 и Linux.

[![Telegram](https://img.shields.io/badge/Telegram-@Ex1zeQuat-2CA5E0?style=for-the-badge&logo=telegram&logoColor=white)](https://t.me/Ex1zeQuat)
[![Release](https://img.shields.io/github/v/release/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper?style=for-the-badge&color=red)](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/latest)
[![Donate](https://img.shields.io/badge/Donate-Donatty-FF6B00?style=for-the-badge&logo=ko-fi&logoColor=white)](https://donatty.com/ex1ze923)

[Русский](#русский) | [English](#english) | [Linux](#linux) | [Технические подробности](#технические-подробности--technical-details) | [Telegram](https://t.me/Ex1zeQuat) | [Donatty](https://donatty.com/ex1ze923)

---

## Русский

### Скачать (`v4.0.8`)

**[BC160-WHQL-AllInOne-26.11.2-Native-v4.0.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v4.0/BC160-WHQL-AllInOne-26.11.2-Native-v4.0.7z)** *(~976 МБ — всё в одном архиве)*

Что внутри:
- **Драйвер AMD Adrenalin 26.11.2 (WHQL)** — без тестового режима, без Radeon.ID, с рабочей панелью Adrenalin и разгоном. Карта определяется в системе как **AMD Radeon BC-160**.
- **Поддержка второй карты или встройки AMD** — встройки AM5 (Ryzen 7000/9000, Rembrandt/Mendocino) и RDNA 1/2 работают сразу; для остальных карт AMD (AM4 Vega 2200G–5700G, RX Vega, RX 400/500, R7/R9/HD 7000, AM5 8000G, RX 7000/9000) установщик сам проверяет точный Hardware ID, скачивает подходящий официальный WHQL-драйвер из каталога Microsoft и ставит его параллельно.
- **Фиксы современных игр DX12 (`v4.0.8`)** — встроен фикс зависаний компилятора шейдеров DX12 (Phantom Blade Zero, CONTROL Resonant и др. UE5-игры), авто-фикс **Resident Evil Requiem (RE9)** и папка утилит `Tools\GameFixes\`.
- **Установщик `BC160_Installer.exe`** (RU / EN) — сам определяет железо, проверяет готовность платформы во вкладке «Совместимость», при необходимости подчистую сносит старые драйверы AMD и предлагает выбор режима FSR 4.
- **Центр управления `BC160_Updater.exe`** — обновления (хотфиксы и крупные релизы), бэкапы с выбором папки и лимитом, откат в 1 клик, проверка античитов, пункт в меню ПКМ на рабочем столе и отправка логов (без VPN).
- **Утилиты в комплекте** — пропатченный **MorePowerTool** (ставится вместе с драйвером), анлокер звука по Mini-DP (работает с Secure Boot) и опциональный переключатель **FSR 4.1.2** (`Ctrl + Alt + F4`, мгновенный возврат в 100% подписанный сток для античитов).

Отдельные утилиты:
- [MorePowerTool_BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v4.0/MorePowerTool_BC160.zip) — пропатченный MorePowerTool *(уже есть в установщике)*
- [BC160-Audio-Unlocker-v1.1.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v4.0/BC160-Audio-Unlocker-v1.1.zip) — анлокер звука по Mini-DP *(уже есть в установщике)*
- [OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v4.0/OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip) — OptiScaler для игр без нативного FSR 3.1/4
- [BC160-Linux-Unlocker.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v4.0/BC160-Linux-Unlocker.7z) — скрипт разблокировки под Linux

### Установка

1. Распакуйте архив в папку без русских букв (например, `C:\BC160_v4`).
2. Запустите `BC160_Installer.exe` (для автодокачки драйвера на вторую карту/встройку AMD нужен интернет).
3. Выберите нужные опции (профиль питания, FSR 4, MorePowerTool) и нажмите **УСТАНОВИТЬ ДРАЙВЕР**.
4. Перезагрузите ПК.

### Совместимость (Windows 10/11)

| Конфигурация | Поддержка |
|---|---|
| **BC-160 с Mini-DP** | Работает сразу (DP 1.4: до 4K 120/144 Гц, 2K/FHD 240+ Гц; звук через встроенный анлокер) |
| **Intel iGPU / NVIDIA (Kepler и новее)** | Работает сразу |
| **AMD AM5 Ryzen 7000 / 9000** | Работает сразу (в BIOS: Above 4G=ON, CSM=OFF, ReBAR=OFF) |
| **AMD AM4 Vega, RX Vega, RX 400/500, R7/R9, AM5 8000G, RX 7000/9000** | Автодокачка проверенного WHQL-драйвера из Microsoft Catalog и параллельная работа |

### Linux

Разблокировка видеовыхода, кодеков и звука Mini-DP:
```bash
curl -LO https://raw.githubusercontent.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/main/Linux/bc160_linux_unlock.py
sudo python3 bc160_linux_unlock.py
sudo reboot
```
Флаги: `--status` (статус), `--audio-only` (только звук), `--uninstall` (откат).

---

## English

### Download (`v4.0.8`)

**[BC160-WHQL-AllInOne-26.11.2-Native-v4.0.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v4.0/BC160-WHQL-AllInOne-26.11.2-Native-v4.0.7z)** *(~976 MB — all-in-one archive)*

Included:
- **Official AMD Adrenalin 26.11.2 (WHQL)** — no Test Signing, no Radeon.ID, working Adrenalin panel & tuning, displayed as **AMD Radeon BC-160**.
- **Secondary AMD GPU / iGPU support** — AM5 Ryzen 7000/9000 (plus Rembrandt/Mendocino & RDNA 1/2) works out of the box; for AM4 Vega (2200G–5700G), RX Vega, RX 400/500, R7/R9/HD 7000, AM5 8000G, and RX 7000/9000 the installer verifies the exact Hardware ID against Microsoft Update Catalog, downloads the matching WHQL Display driver, and installs it side-by-side.
- **Modern DX12 game stability fixes (`v4.0.8`)** — built-in 6-byte DX12 shader compiler hang fix (Unreal Engine 5 / Phantom Blade Zero / CONTROL Resonant), automatic **Resident Evil Requiem (RE9)** DX12 fix, and standalone 1-click scripts in `Tools\GameFixes\`.
- **GUI Installer (`BC160_Installer.exe`) & Updater (`BC160_Updater.exe`)** (RU / EN) — hardware auto-detect, Readiness check tab, Clean Install, backups with custom folder & limit, 1-click rollback, anti-cheat check, desktop right-click shortcut, and log upload.
- **Bundled tools** — patched **MorePowerTool** (installed automatically), UEFI Mini-DP Audio Unlocker (Secure Boot ON), and optional **FSR 4.1.2** tray switcher (`Ctrl + Alt + F4`, instant switch back to 100% signed stock DLLs for anti-cheat games).

Standalone tools:
- [MorePowerTool_BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v4.0/MorePowerTool_BC160.zip) *(already bundled in installer)*
- [BC160-Audio-Unlocker-v1.1.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v4.0/BC160-Audio-Unlocker-v1.1.zip) *(already bundled in installer)*
- [OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v4.0/OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip)
- [BC160-Linux-Unlocker.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v4.0/BC160-Linux-Unlocker.7z)

### Installation

1. Extract the archive to an ASCII path (e.g. `C:\BC160_v4`).
2. Run `BC160_Installer.exe` (switch `RU | EN` in the top bar; keep internet ON if you need automatic Microsoft Catalog download for a secondary AMD GPU).
3. Choose options and click **INSTALL DRIVER**.
4. Reboot once.

### Compatibility (Windows 10/11)

| Setup | Support |
|---|---|
| **BC-160 with Mini-DP** | Works out of the box (DP 1.4: up to 4K 120/144 Hz, 2K/FHD 240+ Hz; audio via built-in unlocker) |
| **Intel iGPU / NVIDIA (Kepler and newer)** | Works out of the box |
| **AMD AM5 Ryzen 7000 / 9000** | Works out of the box (BIOS: Above 4G=ON, CSM=OFF, ReBAR=OFF) |
| **AMD AM4 Vega, RX Vega, RX 400/500, R7/R9, AM5 8000G, RX 7000/9000** | HWID-verified official WHQL driver download from Microsoft Catalog, side-by-side install |

---

## Технические подробности / Technical Details

<details>
<summary>Развернуть технические детали v4.0.8 (RU)</summary>

### Архитектура драйвера `v4.0.8`
- **Драйвер:** официальный пакет **Adrenalin `26.11.2`** (`32.0.21045.29003`, `u0206089.inf`, `u0206089.cat`), единые KMD + UMD (DX12 SM 6.8, Vulkan 1.4, OpenGL 4.6, OpenCL) + Adrenalin + нативный `atiadlxx.dll` без неподписанного `OD8_Bridge`.
- **Обход Code 43 (`VerifyAmdGcf`) без патча `.sys`:** бинарник `amdkmdag.sys` остаётся нетронутым с оригинальной подписью Microsoft WHQL (`Status = Valid`). После установки пакета в DriverStore обновляется таблица `B026794\amdgcf.dat` — добавляются все ревизии BC-160 `(0x7360, 0xC0..0xC7)` плюс живая `REV_XX` из PnP с пересчётом 64-битного `MetroHash64` (big-endian, `seed = 0`, по `body || ReleaseVersion_ASCII`).
- **Изоляция сервисов (Side-by-Side Dual-AMD):** `26.11.2` использует изолированный сервис `amduw23g-206089-9b4af6e9`, поэтому не конфликтует с `amdkmdag` (`R7/R9 27.20.1034.6`), `amdwddmg` (`31.0.12027.9001` для AM4 Vega / RX Vega / Polaris) или `amduw23g` (`32.0.12033.1030` / `32.0.21030.2001` для RDNA 3/4).
  - В `u0206089.inf` нативно присутствуют AM5 Raphael (`DEV_164E`), Granite Ridge (`DEV_13C0`), Rembrandt (`DEV_1681`), Mendocino (`DEV_1506`) и линейка RDNA 1/2.
  - Для остальных адаптеров AMD скрипт `Install_BC160_WHQL_v3.0.ps1` проверяет точные PnP Hardware ID через `ScopedViewInline.aspx` до скачивания `.cab`, отсеивает несовместимые ноутбучные OEM-пакеты и `Class=Extension` (`amdwddme.inf`), выбирает только `Class=Display` INF и привязывает его через SetupAPI (`DiInstallDevice`) без перезаписи `ReleaseVersion` на второй карте.
  - В режиме `Clean Install` активный `oemXX.inf` второй карты AMD защищается от удаления, если её переустановка не выбрана.
- **Фикс зависания компилятора шейдеров DX12 (`amdxc64.dll 26.11.2`, pass `0x37`):**
  - В `amdxc64.dll` (`8.18.10.0500`, `82,423,096 B`) опциональный проход компилятора `0x37` мог зацикливаться в `PSOPrecompilePool` (120-секундный таймаут в Unreal Engine 5 — Phantom Blade Zero, CONTROL Resonant).
  - Хирургический 6-байтовый патч по `RVA 0x05B1D1B` (`FO 0x05B111B`: `0F 84 B6 00 00 00` -> `E9 B7 00 00 00 90` + пересчёт PE CheckSum) встроен в `amdxc64_fsr4.dll` (автоматически собирается установщиком и треем). В режиме `Stock AMD (Античит)` остаётся 100% оригинальный подписанный `amdxc64.dll`; для сток-режима также доступен скрипт `Tools\GameFixes\BC160_Fix_DX12_Hang_26112.bat`.
- **Фикс Resident Evil Requiem (`re9.exe` / RE Engine DX12):**
  - При наличии `re9.exe` автоматически восстанавливается `sl.interposer.dll` (если переименовывался ранее), создаётся бэкап `config.ini.bc160_bak`, применяются флаги стабильности DX12 (`AliasBarrierWorkaround=Enable`, `ForceAliasBarrier=Enable`, `UseComputeQueuePairing=Disable`, `UsingIndepentRenderWorker=Disable`, `TightFitShaderCache=Disable`, `EcoShaderCache=False`, `UpscalingAlgorithm=None`, `FrameGeneration=Off`, `RayTracingSetting=Off`, `StrandsEnable=False`, `TextureQuality=Normal`, `VolumetricFogQuality=Normal`, `HDRMode=Off`) и очищается `D3DSCache`. Доступен и отдельный скрипт `Tools\GameFixes\BC160_RE9_Fix.bat`.
- **Ключи реестра и стабильность:**
  - `KMD_EnableDceVmSupport = 1` (фикс белого экрана на Mini-DP; не применяется к встройке AMD на гибридных сборках).
  - `KMD_BackingStoreMgrEnabled = 0`, `PP_EnableBACOSupportFeature = 0`, `PP_UserBACOEnable = 0`, `HiberbootEnabled = 0` (защита от залипания SMC и турбины 100%).
  - `TdrDelay = 10`, `TdrDdiDelay = 10` в `HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers` (защита от ложных `0x887A0006` / `DXGI_ERROR_DEVICE_HUNG`).
  - Автоматическая очистка устаревших записей `HighPerfAdapter=10DE&...` от ранее удалённых карт NVIDIA.
  - Имя адаптера **`AMD Radeon BC-160`** задаётся через SetupAPI (`FriendlyName`) без модификации INF.
- **Звук Mini-DP:** UEFI-анлокер разблокирует скрытый аудиоконтроллер `PCI\VEN_1002&DEV_AB38` (работает при `Secure Boot ON`).
- **FSR 4.1.2 INT8:** `BC160_FSR4_Tray.exe` переключает режимы `4L` (Lite) / `4F` (Full) / `AC` (Stock). В режиме `AC` восстанавливаются оригинальные подписанные `amdxc64.dll`/`amdxcffx64.dll` из `26.11.2` и удаляется `UMD\FsrOverride` для полной совместимости с античитами (EAC, BattlEye, Vanguard, VAC).

</details>

<details>
<summary>Expand Technical Details v4.0.8 (EN)</summary>

### `v4.0.8` Driver Architecture
- **Driver stack:** official **Adrenalin `26.11.2`** (`32.0.21045.29003`, `u0206089.inf`, `u0206089.cat`) — matched KMD, UMD (DX12 SM 6.8, Vulkan 1.4, OpenGL 4.6, OpenCL), Adrenalin, and native `atiadlxx.dll` without unsigned `OD8_Bridge`.
- **Code 43 (`VerifyAmdGcf`) fix without patching `.sys`:** `amdkmdag.sys` stays 100% unmodified Microsoft WHQL signed (`Status = Valid`). Post-install, `B026794\amdgcf.dat` in DriverStore is updated with all BC-160 steppings `(0x7360, 0xC0..0xC7)` plus the live PnP `REV_XX` and recalculated 64-bit `MetroHash64` (big-endian, `seed = 0`, over `body || ReleaseVersion_ASCII`).
- **Side-by-side service isolation (Dual-AMD):** `26.11.2` runs under `amduw23g-206089-9b4af6e9`, avoiding conflicts with `amdkmdag` (`R7/R9 27.20.1034.6`), `amdwddmg` (`31.0.12027.9001` for AM4 Vega / RX Vega / Polaris), or `amduw23g` (`32.0.12033.1030` / `32.0.21030.2001` for RDNA 3/4).
  - AM5 Raphael (`DEV_164E`), Granite Ridge (`DEV_13C0`), Rembrandt (`DEV_1681`), Mendocino (`DEV_1506`), and RDNA 1/2 are natively included in `u0206089.inf`.
  - Other secondary AMD GPUs verify exact PnP Hardware IDs via `ScopedViewInline.aspx` before downloading `.cab`, filter out incompatible OEM laptop packages and `Class=Extension` (`amdwddme.inf`), select strictly `Class=Display` INFs, and bind via SetupAPI (`DiInstallDevice`) without touching the secondary GPU's `ReleaseVersion`.
- **DX12 shader compiler hang fix (`amdxc64.dll 26.11.2`, pass `0x37`):**
  - Optional SC compiler pass `0x37` in `amdxc64.dll` (`8.18.10.0500`, `82,423,096 B`) could deadlock `PSOPrecompilePool` (120s UE5 timeout in Phantom Blade Zero, CONTROL Resonant).
  - A surgical 6-byte patch at `RVA 0x05B1D1B` (`FO 0x05B111B`: `0F 84 B6 00 00 00` -> `E9 B7 00 00 00 90` + PE CheckSum update) is built into `amdxc64_fsr4.dll` automatically. `Stock AMD (Anti-Cheat)` keeps 100% unmodified Microsoft-signed DLLs; `Tools\GameFixes\BC160_Fix_DX12_Hang_26112.bat` is also bundled.
- **Resident Evil Requiem (`re9.exe` / RE Engine DX12) fix:**
  - Automatically detects `re9.exe`, restores `sl.interposer.dll` if previously renamed, backs up `config.ini` (`config.ini.bc160_bak`), sets RE Engine DX12 stability flags (`AliasBarrierWorkaround`, `ForceAliasBarrier`, `UseComputeQueuePairing=Disable`, etc.), and clears `D3DSCache`. Standalone script: `Tools\GameFixes\BC160_RE9_Fix.bat`.
- **Registry & stability:**
  - `KMD_EnableDceVmSupport = 1` (Mini-DP white screen fix; excluded from secondary AMD iGPUs).
  - `KMD_BackingStoreMgrEnabled = 0`, `PP_EnableBACOSupportFeature = 0`, `PP_UserBACOEnable = 0`, `HiberbootEnabled = 0` (SMC 100%-fan protection).
  - `TdrDelay = 10`, `TdrDdiDelay = 10`, automatic cleanup of stale removed-NVIDIA `HighPerfAdapter` registry entries.
  - Adapter name **`AMD Radeon BC-160`** applied via SetupAPI (`FriendlyName`) without editing INF files.
- **Mini-DP Audio:** UEFI unlocker exposes hidden `PCI\VEN_1002&DEV_AB38` with `Secure Boot ON`.
- **FSR 4.1.2 INT8:** `BC160_FSR4_Tray.exe` switches `4L` (Lite) / `4F` (Full) / `AC` (Stock), restoring 100% signed `26.11.2` DLLs and removing `UMD\FsrOverride` in `AC` mode.

</details>

---

### Поддержка / Links
- **Telegram:** [@Ex1zeQuat](https://t.me/Ex1zeQuat)
- **Поддержать проект / Donate:** [Donatty (https://donatty.com/ex1ze923)](https://donatty.com/ex1ze923)
- Use at your own risk. All AMD driver binaries belong to Advanced Micro Devices, Inc. [MIT License](LICENSE)