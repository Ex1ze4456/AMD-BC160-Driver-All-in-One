# AMD BC-160 Driver Suite

Драйвер и установщик для **AMD BC-160** (и Radeon Pro 5600M) под Windows 10/11 и Linux.

[![Telegram](https://img.shields.io/badge/Telegram-@Ex1zeQuat-2CA5E0?style=for-the-badge&logo=telegram&logoColor=white)](https://t.me/Ex1zeQuat)
[![Release](https://img.shields.io/github/v/release/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper?style=for-the-badge&color=red)](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/latest)
[![Donate](https://img.shields.io/badge/Donate-Donatty-FF6B00?style=for-the-badge&logo=ko-fi&logoColor=white)](https://donatty.com/ex1ze923)

[Русский](#русский) | [English](#english) | [Linux](#linux) | [Технические подробности](#технические-подробности--technical-details) | [Telegram](https://t.me/Ex1zeQuat) | [Donatty](https://donatty.com/ex1ze923)

---

## Русский

### Скачать (`v4.0`)

**[BC160-WHQL-AllInOne-26.11.2-Native-v4.0.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v4.0/BC160-WHQL-AllInOne-26.11.2-Native-v4.0.7z)** *(~976 МБ — всё в одном архиве)*

Что внутри:
- **Драйвер AMD Adrenalin 26.11.2 (WHQL)** — без тестового режима, без Radeon.ID, с рабочей панелью Adrenalin и разгоном. Карта определяется в системе как **AMD Radeon BC-160**.
- **Поддержка второй карты или встройки AMD** — встройки AM5 (Ryzen 7000/9000) работают сразу; для остальных карт AMD (AM4 Vega, RX 400/500, R7/R9, AM5 8000G, RX 7000/9000) установщик сам скачает подходящий официальный драйвер из каталога Microsoft и поставит его параллельно.
- **Установщик `BC160_Installer.exe`** (RU / EN) — сам определяет железо, при необходимости подчистую сносит старые драйверы AMD и предлагает выбор режима FSR 4 (можно вообще не ставить для онлайна).
- **Центр управления `BC160_Updater.exe`** — обновления, бэкапы с выбором папки и лимитом, откат в 1 клик, проверка античитов, пункт в меню ПКМ на рабочем столе и отправка логов (без VPN).
- **Утилиты в комплекте** — пропатченный **MorePowerTool** (ставится вместе с драйвером), анлокер звука по Mini-DP (работает с Secure Boot) и опциональный переключатель **FSR 4.1.2** (`Ctrl + Alt + F4`, мгновенный возврат в сток для античитов).

Отдельные утилиты:
- [MorePowerTool_BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v4.0/MorePowerTool_BC160.zip) — пропатченный MorePowerTool *(уже есть в установщике)*
- [BC160-Audio-Unlocker-v1.1.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/BC160-Audio-Unlocker-v1.1.zip) — анлокер звука по Mini-DP *(уже есть в установщике)*
- [OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip) — OptiScaler для игр без нативного FSR 3.1/4
- [BC160-Linux-Unlocker.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/BC160-Linux-Unlocker.7z) — скрипт разблокировки под Linux

### Установка

> [!NOTE]
> - Если BC-160 стоит одна (Mini-DP) или в паре с Intel / NVIDIA / AM5 Ryzen 7000–9000 — лучше отключить интернет до перезагрузки, чтобы Windows Update не подменил драйвер.
> - Если стоит вторая карта или встройка AMD (AM4 Vega, RX 400/500, R7/R9, AM5 8000G, RX 7000/9000) — оставьте интернет включённым, чтобы установщик скачал для неё официальный драйвер.

1. Распакуйте архив в папку без русских букв (например, `C:\BC160_v4`).
2. Запустите `BC160_Installer.exe`.
3. Выберите нужные опции (профиль питания, FSR 4, MorePowerTool) и нажмите **УСТАНОВИТЬ ДРАЙВЕР**.
4. Перезагрузите ПК.

### Совместимость (Windows 10/11)

| Конфигурация | Поддержка |
|---|---|
| **BC-160 с Mini-DP** | Работает сразу (DP 1.4: до 4K 120/144 Гц, 2K/FHD 240+ Гц; звук через встроенный анлокер) |
| **Intel iGPU / NVIDIA (Kepler и новее)** | Работает сразу |
| **AMD AM5 Ryzen 7000 / 9000** | Работает сразу (в BIOS: Above 4G=ON, CSM=OFF, ReBAR=OFF) |
| **AMD AM4 Vega, RX Vega, RX 400/500, R7/R9, AM5 8000G, RX 7000/9000** | Автодокачка официального драйвера из Microsoft Catalog и параллельная работа |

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

### Download (`v4.0`)

**[BC160-WHQL-AllInOne-26.11.2-Native-v4.0.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v4.0/BC160-WHQL-AllInOne-26.11.2-Native-v4.0.7z)** *(~976 MB — all-in-one archive)*

Included:
- **Official AMD Adrenalin 26.11.2 (WHQL)** — no Test Signing, no Radeon.ID, working Adrenalin panel & tuning, displayed as **AMD Radeon BC-160**.
- **Secondary AMD GPU / iGPU support** — AM5 Ryzen 7000/9000 works out of the box; for AM4 Vega, RX Vega, RX 400/500, R7/R9, AM5 8000G, and RX 7000/9000 the installer automatically downloads a matching official WHQL driver from Microsoft Update Catalog and installs it side-by-side.
- **GUI Installer (`BC160_Installer.exe`) & Updater (`BC160_Updater.exe`)** (RU / EN) — hardware auto-detect, Clean Install, backups with custom folder & limit, 1-click rollback, anti-cheat check, desktop right-click shortcut, and log upload.
- **Bundled tools** — patched **MorePowerTool** (installed automatically), UEFI Mini-DP Audio Unlocker (Secure Boot ON), and optional **FSR 4.1.2** tray switcher (`Ctrl + Alt + F4`, instant switch back to signed stock DLLs for anti-cheat games).

Standalone tools:
- [MorePowerTool_BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v4.0/MorePowerTool_BC160.zip) *(already bundled in installer)*
- [BC160-Audio-Unlocker-v1.1.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/BC160-Audio-Unlocker-v1.1.zip) *(already bundled in installer)*
- [OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip)
- [BC160-Linux-Unlocker.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/BC160-Linux-Unlocker.7z)

### Installation

1. Extract the archive to an ASCII path (e.g. `C:\BC160_v4`).
2. Run `BC160_Installer.exe` (switch `RU | EN` in the top bar). Disconnect internet for standalone / Intel / NVIDIA / AM5 7000–9000 setups; keep internet ON if you need automatic Microsoft Catalog download for a secondary AMD GPU.
3. Choose options and click **INSTALL DRIVER**.
4. Reboot once.

### Compatibility (Windows 10/11)

| Setup | Support |
|---|---|
| **BC-160 with Mini-DP** | Works out of the box (DP 1.4: up to 4K 120/144 Hz, 2K/FHD 240+ Hz; audio via built-in unlocker) |
| **Intel iGPU / NVIDIA (Kepler and newer)** | Works out of the box |
| **AMD AM5 Ryzen 7000 / 9000** | Works out of the box (BIOS: Above 4G=ON, CSM=OFF, ReBAR=OFF) |
| **AMD AM4 Vega, RX Vega, RX 400/500, R7/R9, AM5 8000G, RX 7000/9000** | Automatic official WHQL driver download from Microsoft Catalog, side-by-side install |

---

## Технические подробности / Technical Details

<details>
<summary>Развернуть технические детали v4.0 (RU)</summary>

### Архитектура драйвера `v4.0`
- **Драйвер:** официальный пакет **Adrenalin `26.11.2`** (`32.0.21045.29003`, `u0206089.inf`, `u0206089.cat`), единые KMD + UMD (DX12 SM 6.8, Vulkan 1.4, OpenGL 4.6, OpenCL) + Adrenalin + нативный `atiadlxx.dll` без неподписанного `OD8_Bridge`.
- **Обход Code 43 (`VerifyAmdGcf`) без патча `.sys`:** бинарник `amdkmdag.sys` остаётся нетронутым с оригинальной подписью Microsoft WHQL (`Status = Valid`). После установки пакета в DriverStore обновляется таблица `B026794\amdgcf.dat` — добавляется запись `(0x7360, 0xC7)` с пересчётом 64-битного `MetroHash64` (big-endian, `seed = 0`, по `body || ReleaseVersion_ASCII`).
- **Изоляция сервисов (Side-by-Side Dual-AMD):** `26.11.2` использует изолированный сервис `amduw23g-206089-9b4af6e9`, поэтому не конфликтует с `amdkmdag` (`R7/R9 22.6.1`), `amdwddmg` (`22.10.3`), `amduw23g` (`Vega/Polaris`) или другими ветками RDNA 3/4.
  - В `u0206089.inf` нативно присутствуют AM5 Raphael (`DEV_164E`) и Granite Ridge (`DEV_13C0`).
  - Для остальных адаптеров AMD (`AM4 Vega`, `RX Vega`, `RX 400/500 Polaris`, `R7/R9/HD 7000`, `AM5 8000G`, `RX 7000/9000`) скрипт `Install_BC160_WHQL_v3.0.ps1` запрашивает подходящий подписанный `.cab` в Microsoft Update Catalog (`catalog.update.microsoft.com`), распаковывает его и привязывает строго по Hardware ID второго адаптера через SetupAPI (`DiInstallDevice`).
  - В режиме `Clean Install` активный `oemXX.inf` второй карты AMD защищается от удаления, если её переустановка не выбрана.
- **Ключи реестра и стабильность:**
  - `KMD_EnableDceVmSupport = 1` (фикс белого экрана на Mini-DP; не применяется к встройке AM5 на слепых сборках).
  - `KMD_BackingStoreMgrEnabled = 0` (совместимость со стеком `26.11.2` на Navi 12).
  - `TdrDelay = 10`, `TdrDdiDelay = 10` в `HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers` (защита от ложных `0x887A0006` / `DXGI_ERROR_DEVICE_HUNG`).
  - Имя адаптера **`AMD Radeon BC-160`** задаётся через SetupAPI (`FriendlyName`) без модификации INF.
- **Звук Mini-DP:** UEFI-анлокер разблокирует скрытый аудиоконтроллер `PCI\VEN_1002&DEV_AB38` (работает при `Secure Boot ON`).
- **FSR 4.1.2 INT8:** `BC160_FSR4_Tray.exe` переключает режимы `4L` (Lite) / `4F` (Full) / `AC` (Stock). В режиме `AC` восстанавливается оригинальный подписанный `B026794\amdxcffx64.dll` из `26.11.2` для полной совместимости с античитами (EAC, BattlEye, Vanguard, VAC).
- **Оптимизация размера:** убраны устаревшие ядра `24.5.1` и `22.10.3` и дублирующиеся UMD — распакованный пакет уменьшился с `3.87 ГБ` до `2.19 ГБ`, архив `.7z` — `976.05 МБ`.

</details>

<details>
<summary>Expand Technical Details v4.0 (EN)</summary>

### `v4.0` Driver Architecture
- **Driver stack:** official **Adrenalin `26.11.2`** (`32.0.21045.29003`, `u0206089.inf`, `u0206089.cat`) — matched KMD, UMD (DX12 SM 6.8, Vulkan 1.4, OpenGL 4.6, OpenCL), Adrenalin, and native `atiadlxx.dll` without unsigned `OD8_Bridge`.
- **Code 43 (`VerifyAmdGcf`) fix without patching `.sys`:** `amdkmdag.sys` stays 100% unmodified Microsoft WHQL signed (`Status = Valid`). Post-install, `B026794\amdgcf.dat` in DriverStore is updated with `(0x7360, 0xC7)` and a recalculated 64-bit `MetroHash64` (big-endian, `seed = 0`, over `body || ReleaseVersion_ASCII`).
- **Side-by-side service isolation (Dual-AMD):** `26.11.2` runs under `amduw23g-206089-9b4af6e9`, avoiding conflicts with `amdkmdag` (`R7/R9 22.6.1`), `amdwddmg` (`22.10.3`), `amduw23g` (`Vega/Polaris`), or RDNA 3/4 branches.
  - AM5 Raphael (`DEV_164E`) and Granite Ridge (`DEV_13C0`) are natively included in `u0206089.inf`.
  - Other secondary AMD GPUs (`AM4 Vega`, `RX Vega`, `RX 400/500 Polaris`, `R7/R9/HD 7000`, `AM5 8000G`, `RX 7000/9000`) automatically fetch a signed `.cab` from Microsoft Update Catalog and bind strictly by Hardware ID via SetupAPI (`DiInstallDevice`).
  - `Clean Install` preserves the secondary GPU's active `oemXX.inf` unless reinstalling GPU2 is selected.
- **Registry & stability:**
  - `KMD_EnableDceVmSupport = 1` (Mini-DP white screen fix; skipped on AM5 iGPU in headless setups).
  - `KMD_BackingStoreMgrEnabled = 0` (`26.11.2` Navi 12 compatibility).
  - `TdrDelay = 10`, `TdrDdiDelay = 10` under `HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers`.
  - Adapter name **`AMD Radeon BC-160`** is applied via SetupAPI (`FriendlyName`) without editing INF files.
- **Mini-DP Audio:** UEFI unlocker exposes hidden `PCI\VEN_1002&DEV_AB38` with `Secure Boot ON`.
- **FSR 4.1.2 INT8:** `BC160_FSR4_Tray.exe` switches `4L` (Lite) / `4F` (Full) / `AC` (Stock). `AC` mode restores the original signed `26.11.2` `B026794\amdxcffx64.dll` for anti-cheat compatibility (EAC, BattlEye, Vanguard, VAC).
- **Package size:** dropped legacy `24.5.1` / `22.10.3` kernels and duplicate UMD — unpacked size reduced from `3.87 GB` to `2.19 GB` (`976.05 MB` `.7z`).

</details>

---

### Поддержка / Links
- **Telegram:** [@Ex1zeQuat](https://t.me/Ex1zeQuat)
- **Поддержать проект / Donate:** [Donatty (https://donatty.com/ex1ze923)](https://donatty.com/ex1ze923)
- Use at your own risk. All AMD driver binaries belong to Advanced Micro Devices, Inc. [MIT License](LICENSE)
