# AMD BC-160 Driver Suite

Установщик драйверов для **AMD BC-160** (и Radeon Pro 5600M, Navi 12 `DEV_7360`) под Windows 10/11 и Linux.
Нативный WHQL-драйвер **Adrenalin `26.11.2`** (`32.0.21045.29003`, `amdkmdag.sys` без изменений, сервис `amduw23g-206089-9b4af6e9`), автодокачка официального WHQL-драйвера из Microsoft Update Catalog для второй карты AMD, встроенный пропатченный **MorePowerTool**, анлокер звука по Mini-DP (Secure Boot ON), графический установщик + центр управления/обновлений с бэкапами и опциональный нативный FSR 4.1.2.

[![Telegram](https://img.shields.io/badge/Telegram-@Ex1zeQuat-2CA5E0?style=for-the-badge&logo=telegram&logoColor=white)](https://t.me/Ex1zeQuat)
[![Release](https://img.shields.io/github/v/release/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper?style=for-the-badge&color=red)](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/latest)
[![Donate](https://img.shields.io/badge/Donate-Donatty-FF6B00?style=for-the-badge&logo=ko-fi&logoColor=white)](https://donatty.com/ex1ze923)

[Русский](#русский) | [English](#english) | [Linux](#linux-видеовыход-dcn-кодеки-vcn-и-звук-mini-dp-1002ab38) | [Telegram (@Ex1zeQuat)](https://t.me/Ex1zeQuat) | [Поддержать проект (Donatty)](https://donatty.com/ex1ze923)

---

## Русский

### Скачать (`v4.0` — Нативный WHQL `26.11.2`)

1. **[BC160-WHQL-AllInOne-26.11.2-Native-v4.0.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v4.0/BC160-WHQL-AllInOne-26.11.2-Native-v4.0.7z)** *(~976 МБ — единый архив)*
   - **Нативный WHQL `26.11.2` (`32.0.21045.29003`, `u0206089.inf`, `amduw23g-206089-9b4af6e9`)** — и ядро (KMD), и UMD (DX12 SM 6.8, Vulkan 1.4, OpenGL 4.6, OpenCL), и Adrenalin, и нативный ADL/Tuning из одной официальной сборки `26.11.2`. Файл `amdkmdag.sys` остаётся нетронутым с оригинальной подписью Microsoft WHQL; поддержка `DEV_7360` добавляется после установки через таблицу `amdgcf.dat` с пересчётом MetroHash64. Без тестового режима, без Radeon.ID, без костыльного `OD8_Bridge` и без дублирования старых ядер.
   - **Параллельная работа со второй картой/встройкой AMD:** изолированный сервис `amduw23g-206089-9b4af6e9` не конфликтует с другими ветками драйверов AMD.
     - Встройки **AM5 Ryzen 7000 (`164E`) / 9000 (`13C0`)** поддерживаются нативно прямо в `26.11.2`.
     - Для **AM4 Vega (`2200G–5700G`), RX Vega, RX 400/500 Polaris, R7/R9/HD 7000, AM5 8000G и RX 7000/9000** установщик сам находит и скачивает подходящий подписанный WHQL `.cab` из **Microsoft Update Catalog** и ставит его параллельно на второй адаптер.
   - **Графический установщик `BC160_Installer.exe`** (RU / EN): автоопределение железа, чистая очистка старых драйверов AMD (`Clean Install` с защитой драйвера второй карты), выбор режима **FSR 4** (`Lite`, `Full` или `Не ставить FSR 4 (Чистый)`), установка **MorePowerTool** и аудит подписей/античитов.
   - **Встроенный пропатченный `MorePowerTool_BC160.exe`**: ставится автоматически (с ярлыками на Рабочем столе и в Пуске, есть переключатель в установщике).
   - **Видеовыход и звук Mini-DP:** `1920x1080 @ 165 Гц`, фикс белого экрана (`KMD_EnableDceVmSupport=1`), `TdrDelay = 10s` и встроенный UEFI-анлокер звука (`PCI 1002:AB38`, Secure Boot ON). Карта отображается в системе как **`AMD Radeon BC-160`**.
   - **Опциональный нативный FSR 4.1.2 INT8** + **`BC160_FSR4_Tray.exe`** (горячая клавиша `Ctrl + Alt + F4`):
     - `4L` (зелёная) — FSR 4.1.2 Lite (одиночные игры).
     - `4F` (синяя) — FSR 4.1.2 Full (одиночные игры).
     - `AC` (красная) — стоковый подписанный `amdxcffx64.dll` от AMD `26.11.2` (для игр с античитами: PUBG, Fortnite, CS2, Valorant, EAC, BattlEye, Vanguard).
   - **Центр управления и обновлений `BC160_Updater.exe`**: проверка обновлений с GitHub, бэкапы с выбором папки и лимитом копий, откат в 1 клик, вкладки «Инструменты» и «Проверка», пункт `AMD BC-160 Software` в меню ПКМ на Рабочем столе и отправка логов (работает без VPN).

2. **Отдельные утилиты:**
   - [MorePowerTool_BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v4.0/MorePowerTool_BC160.zip) — пропатченный **MorePowerTool (MPT)** под BC-160 (`DEV_7360`) *(уже встроен в установщик v4.0)*.
   - [BC160-Audio-Unlocker-v1.1.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/BC160-Audio-Unlocker-v1.1.zip) — отдельный UEFI-анлокер звука *(уже встроен в установщик)*.
   - [OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip) — OptiScaler для игр без нативного FSR 3.1/4.
   - [BC160-Linux-Unlocker.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/BC160-Linux-Unlocker.7z) — скрипт разблокировки под Linux.

### Установка

> [!NOTE]
> - Если BC-160 работает **одна (Mini-DP)**, либо в паре с **Intel / NVIDIA / AM5 Ryzen 7000–9000**, лучше отключить интернет на время установки и до перезагрузки, чтобы Windows Update не перезаписал драйвер в фоне.
> - Если стоит **вторая карта/встройка AMD (AM4 Vega, Polaris, R7/R9, AM5 8000G, RX 7000/9000)** и нужен автоподбор драйвера из Microsoft Update Catalog — оставьте интернет включённым на время установки.

1. Распакуйте архив в папку без русских символов (например, `C:\BC160_v4`).
2. Запустите **`BC160_Installer.exe`** (консольный `Install_BC160_WHQL_v4.0.bat` также в папке).
3. Выберите профиль SPPT, режим FSR 4 (или **`Не ставить FSR 4 (Чистый)`**), при необходимости оставьте включённой установку **MorePowerTool** и нажмите **`УСТАНОВИТЬ ДРАЙВЕР`**.
4. Перезагрузите ПК.

### Изменения в `v4.0`
- Переход на **нативный WHQL-драйвер `26.11.2` (`32.0.21045.29003`)** для BC-160 — убраны устаревшие ядра `24.5.1` и `22.10.3`, убрано дублирование UMD и неподписанный `OD8_Bridge`. Размер распакованного пакета уменьшился с `3.87 ГБ` до `2.19 ГБ`.
- `amdkmdag.sys` остаётся полностью нетронутым с подписью Microsoft WHQL; обход ошибки Code 43 (`VerifyAmdGcf`) выполняется добавлением `(0x7360, 0xC7)` и пересчётом `MetroHash64` в `amdgcf.dat`.
- Добавлена **автоматическая скачка и параллельная установка WHQL-драйвера из Microsoft Update Catalog** для второй карты/встройки AMD (`AM4 Vega`, `RX Vega`, `RX 400/500`, `R7/R9`, `AM5 8000G`, `RX 7000/9000`) без конфликта сервисов.
- В установщик встроен пропатченный **MorePowerTool (`MorePowerTool_BC160.exe`)** с автоустановкой и созданием ярлыков.
- В режиме `Stock AMD (Античит)` переключатель FSR 4 теперь восстанавливает оригинальный подписанный `amdxcffx64.dll` из `26.11.2`.
- Включает все функции `v3.1.3`: вкладки «Инструменты» и «Проверка» в `BC160_Updater.exe`, настраиваемая папка и лимит бэкапов, пункт `AMD BC-160 Software` в меню ПКМ на Рабочем столе, `TdrDelay = 10s`.

### Совместимость (Windows 10/11)

| Конфигурация / видеовыход | Драйвер в `v4.0` | Примечание |
|---|---|---|
| **BC-160 с Mini-DP** | `Native WHQL 26.11.2` | 1920x1080 @ 165 Гц, `KMD_EnableDceVmSupport=1`, звук через анлокер. |
| **Intel iGPU / NVIDIA (Kepler+)** | `Native WHQL 26.11.2` | Hybrid ON, без конфликтов драйверов. |
| **AMD AM5 Ryzen 7000 / 9000** | `Native WHQL 26.11.2` | `164E` / `13C0` встроены нативно в `u0206089.inf`. В BIOS: Above 4G=ON, CSM=OFF, ReBAR=OFF. |
| **AMD AM4 Vega (`2200G–5700G`), RX Vega** | `26.11.2` + MS Catalog WHQL | Автодокачка подписанного WHQL-драйвера для второй карты и параллельная установка. |
| **AMD RX 400 / RX 500 Polaris** | `26.11.2` + MS Catalog WHQL | Автодокачка `31.0.21910.*` и параллельная работа с BC-160. |
| **AMD R7 / R9 / HD 7000 (GCN)** | `26.11.2` + MS Catalog WHQL | Автодокачка `27.20.*` / `31.0.*`, сервис не конфликтует с `amduw23g-206089-9b4af6e9`. |
| **AMD AM5 8000G / RX 7000 / RX 9000** | `26.11.2` + MS Catalog WHQL | Автодокачка актуального WHQL-драйвера и параллельная работа. |

### Linux: видеовыход (DCN), кодеки (VCN) и звук Mini-DP (1002:AB38)
Скрипт **[`Linux/bc160_linux_unlock.py`](Linux/bc160_linux_unlock.py)** разблокирует DCN, VCN и аудиоконтроллер `1002:AB38`, обновляет `initramfs` и загрузчик:

```bash
curl -LO https://raw.githubusercontent.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/main/Linux/bc160_linux_unlock.py
sudo python3 bc160_linux_unlock.py
sudo reboot
```
Статус: `--status`. Только звук: `--audio-only`. Откат: `--uninstall`.

---

## English

### Download (`v4.0` — Native WHQL `26.11.2`)

1. **[BC160-WHQL-AllInOne-26.11.2-Native-v4.0.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v4.0/BC160-WHQL-AllInOne-26.11.2-Native-v4.0.7z)** *(~976 MB — single unified archive)*
   - **Native WHQL `26.11.2` (`32.0.21045.29003`, `u0206089.inf`, service `amduw23g-206089-9b4af6e9`)** — matching KMD, UMD (DX12 SM 6.8, Vulkan 1.4, OpenGL 4.6, OpenCL), Adrenalin, and native ADL/Tuning from one official `26.11.2` package. `amdkmdag.sys` stays unmodified Microsoft WHQL signed; `DEV_7360` support is enabled post-install by updating `amdgcf.dat` with a recalculated MetroHash64. No Test Signing, no Radeon.ID, no `OD8_Bridge`.
   - **Side-by-side secondary AMD GPU support:** isolated service `amduw23g-206089-9b4af6e9` avoids conflicts with other AMD driver branches.
     - **AM5 Ryzen 7000 (`164E`) / 9000 (`13C0`)** iGPUs are natively supported inside `26.11.2`.
     - **AM4 Vega, RX Vega, RX 400/500 Polaris, R7/R9/HD 7000, AM5 8000G, and RX 7000/9000** are detected automatically, with the matching official WHQL `.cab` downloaded from **Microsoft Update Catalog** and installed side-by-side.
   - **Graphical installer `BC160_Installer.exe`** (RU / EN): hardware auto-detection, Clean Install (preserving GPU2 driver when not reinstalling it), FSR 4 mode selector (`Lite` / `Full` / `Skip FSR 4 (Clean / EAC)`), optional **MorePowerTool** install, and signature/anti-cheat audit.
   - **Bundled patched `MorePowerTool_BC160.exe`** with Desktop and Start Menu shortcuts.
   - **Mini-DP display & audio:** `1920x1080 @ 165 Hz`, `KMD_EnableDceVmSupport=1`, `TdrDelay = 10s`, built-in UEFI Audio Unlocker (`PCI 1002:AB38`, Secure Boot ON), and **`AMD Radeon BC-160`** device naming via SetupAPI.
   - **Optional native FSR 4.1.2 INT8** + **`BC160_FSR4_Tray.exe`** (custom global hotkey `Ctrl + Alt + F4`; `AC` Stock mode restores the signed `26.11.2` `amdxcffx64.dll` for anti-cheat games).
   - **`BC160_Updater.exe`**: GitHub update checker, backups with custom folder & retention limit, 1-click rollback, Tools & Verify tabs, Desktop right-click menu entry, and diagnostic log uploader.

2. **Additional tools:**
   - [MorePowerTool_BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v4.0/MorePowerTool_BC160.zip) — patched **MorePowerTool (MPT)** for BC-160 (`DEV_7360`) *(already bundled in v4.0 installer)*.
   - [BC160-Audio-Unlocker-v1.1.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/BC160-Audio-Unlocker-v1.1.zip) — standalone UEFI audio unlocker *(already included in the installer)*.
   - [OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip) — OptiScaler for games without native FSR 3.1/4.
   - [BC160-Linux-Unlocker.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/BC160-Linux-Unlocker.7z) — Linux DCN/VCN/Audio unlocker.

### Installation

> [!NOTE]
> - For standalone BC-160 (Mini-DP) or Intel / NVIDIA / AM5 Ryzen 7000–9000 setups, disconnect from the internet until after reboot so Windows Update does not overwrite the driver.
> - If you have a secondary AMD GPU (`AM4 Vega`, `Polaris`, `R7/R9`, `AM5 8000G`, `RX 7000/9000`) and want automatic Microsoft Update Catalog download, keep internet enabled during installation.

1. Extract the archive to an ASCII path (e.g., `C:\BC160_v4`).
2. Run **`BC160_Installer.exe`** (switch language via `RU | EN`; console `Install_BC160_WHQL_v4.0.bat` is also included).
3. Select SPPT profile, FSR 4 mode (or **`Skip FSR 4 (Clean / EAC)`**), keep **MorePowerTool** checked if needed, and click **`INSTALL DRIVER`**.
4. Reboot once.

### Linux: Display (DCN), Video (VCN) & Mini-DP Audio (1002:AB38)
```bash
curl -LO https://raw.githubusercontent.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/main/Linux/bc160_linux_unlock.py
sudo python3 bc160_linux_unlock.py
sudo reboot
```
Status: `--status`. Audio only: `--audio-only`. Rollback: `--uninstall`.

### Links & Support / Ссылки и поддержка
- **Telegram:** [@Ex1zeQuat](https://t.me/Ex1zeQuat)
- **Donate:** [Donatty (https://donatty.com/ex1ze923)](https://donatty.com/ex1ze923)
- Use at your own risk. All AMD driver binaries belong to Advanced Micro Devices, Inc. [MIT License](LICENSE)
