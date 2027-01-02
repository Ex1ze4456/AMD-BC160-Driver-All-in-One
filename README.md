# AMD BC-160 Driver All-in-One

Драйвер и установщик для **AMD BC-160** (и Radeon Pro 5600M) под Windows 10/11 и Linux.

[![Telegram](https://img.shields.io/badge/Telegram-@Ex1zeQuat-2CA5E0?style=for-the-badge&logo=telegram&logoColor=white)](https://t.me/Ex1zeQuat)
[![Author Telegram](https://img.shields.io/badge/Author-@Ex1ze456-2CA5E0?style=for-the-badge&logo=telegram&logoColor=white)](https://t.me/Ex1ze456)
[![Release](https://img.shields.io/github/v/release/Ex1ze4456/AMD-BC160-Driver-All-in-One?style=for-the-badge&color=red)](https://github.com/Ex1ze4456/AMD-BC160-Driver-All-in-One/releases/latest)
[![Donate](https://img.shields.io/badge/Donate-Donatty-FF6B00?style=for-the-badge&logo=ko-fi&logoColor=white)](https://donatty.com/ex1ze923)

[Русский](#русский) | [Скриншоты](#интерфейс-и-функции) | [English](#english) | [Linux](#linux) | [Технические подробности](#технические-подробности--technical-details) | [Telegram](https://t.me/Ex1zeQuat) | [Автор (@Ex1ze456)](https://t.me/Ex1ze456) | [Donatty](https://donatty.com/ex1ze923)

---

## Русский

### Скачать (`v4.2.8`)

**[BC160-WHQL-AllInOne-26.12.1-Native-v4.2.8.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-All-in-One/releases/download/v4.2.8/BC160-WHQL-AllInOne-26.12.1-Native-v4.2.8.7z)** *(~986 МБ — всё в одном архиве)*

Что внутри:
- **AMD Adrenalin 26.12.1 (WHQL)** — без тестового режима и Radeon.ID, рабочая панель Adrenalin, разгон, полный **OpenCL / HIP / Vulkan**, стабильные частоты в нагрузке, фикс чёрного экрана в простое на Mini-DP (`PP_GfxOffControl=0`), **фикс зависаний Intel UHD / Hybrid SDMA (`KMD_BackingStoreMgrEnabled=0` + анти-дедлок движка копирования SDMA)**, **MSI-Mode** (минимум DPC-задержек), **Shader Cache Always On** (меньше статтеров), поддержка и проверка реального **ReBAR / SAM (BAR0)**, нативный статус **FSR 4 (`UPSCALE UPGRADE`)** и задержка **Anti-Lag 2** в оверлее, авто-разблокировка прав реестра (фикс белого экрана / SPPT). Карта отображается как **AMD BC-160**.
- **Обновлённый интерфейс `AMD BC-160 Software` (`BC160_Updater.exe`)** — разгруженная шапка из 5 вкладок (`Обновления`, `Инструменты` [с подвкладками `Утилиты`, `Проверка ПК`, `Бэкапы`, `Аудит`], `Система`, `Поддержка`, `Языки`), свободное изменение размера окна за края/углы и полноэкранный режим (`□` / двойной клик по шапке / `F11`) с адаптивной вёрсткой всех вкладок и 11 языками.
- **Экспериментальный SoftRT (`BC160-SoftRT v0.9.1` / Layer `v0.9.3`, `Инструменты → SOFTRT (БЕТА)`)** — программная эмуляция Ray Tracing на RDNA 1 / Navi 12 без RT-ядер. Автоматически находит и включает per-game эмуляцию для **DOOM: The Dark Ages** и **Indiana Jones and the Great Circle**; для остальных игр (Vulkan или DX12 через встроенный VKD3D-Proton + DXVK) — строго экспериментально по выбору пользователя. Игры с античитами всегда пропускаются, глобальный слой HKCU вынесен в отдельный переключатель с предупреждением.
- **Профиль андервольта SPPT (`1570 МГц / 850 мВ`)** — стабильный пресет `bc160_undervolt_sppt.bin` (сток-частота ядра при 850 мВ, 175 Вт): переключение **Stock / Undervolt / OC** прямо в установщике и **Stock / Undervolt / OC / VBIOS** в `AMD BC-160 Software` (`Инструменты → Утилиты`).
- **Встроенная ИИ-поддержка (вкладка «ПОДДЕРЖКА», все 11 языков)** — интерактивный помощник в `AMD BC-160 Software`: **бинарный парсер SPPT Navi 10/12** (видит реальный разгон/андервольт Core/HBM2/SoC, мВ и PPT/TDC), полная телеметрия ПК (CPU, RAM, матплата/BIOS, диски, pagefile, режим экрана), **прямой доступ к живому репозиторию GitHub** (релизы, коммиты, issues, manifest), безопасные фиксы в 1 клик (включая переключение SPPT-профилей), окно проверки приватности/открытого кода и авто-передача подтверждённых багов разработчику.
- **Вторая карта или встройка AMD** — AM5 (Ryzen 7000/9000) и RDNA 1/2 работают сразу; для AM4 Vega (2200G–5700G), RX Vega, RX 400/500, R7/R9/HD 7000, AM5 8000G и RX 7000/9000 установщик сам докачивает официальный WHQL-драйвер из Microsoft Catalog и ставит его параллельно.
- **Авто-FSR 4.1.2 (без трея)** — новый режим **FSR 4.1.2 Navi 12** (оптимизирован под BC-160, быстрее стокового Lite на ~0.4 мс в 1080p и ~1.3 мс в 4K без пропуска кадров) + переключение на стоковые **Lite / Full** в установщике и AMD BC-160 Software. Онлайн-игры с античитами пропускаются, системный WHQL-драйвер не меняется.
- **Установщик (`BC160_Installer.exe`) и AMD BC-160 Software (`BC160_Updater.exe`)** — 11 языков (RU, EN, UK, ZH, JA, KO, ES, PT-BR, TR, DE, FR), проверка ПК, обновления, встроенная поддержка, бэкапы с откатом в 1 клик и аудит подписей.
- **Утилиты** — пропатченный **MorePowerTool** и UEFI-анлокер звука Mini-DP (работает с Secure Boot).

Отдельные утилиты:
- [MorePowerTool_BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-All-in-One/releases/download/v4.0/MorePowerTool_BC160.zip) *(уже в установщике)*
- [BC160-Audio-Unlocker-v1.1.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-All-in-One/releases/download/v4.0/BC160-Audio-Unlocker-v1.1.zip) *(уже в установщике)*
- [OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-All-in-One/releases/download/v4.0/OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip) — OptiScaler для игр без нативного FSR 3.1/4
- [BC160-Linux-Unlocker.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-All-in-One/releases/download/v4.0/BC160-Linux-Unlocker.7z) — скрипт разблокировки под Linux

### Интерфейс и функции

#### Центр обновлений и статус драйвера
Мониторинг установленного ядра WHQL, UMD, режима FSR 4, профиля SPPT и вывода изображения, автопроверка и установка хотфиксов в 1 клик с автоматическим перезапуском приложения.

<p align="center">
  <img src="assets/screenshots/01_updates.png" alt="AMD BC-160 Software — Обновления и статус драйвера" width="840" />
</p>

#### Проверка готовности ПК (`Readiness`)
Автоматический аудит системы: реальный **Resizable BAR / SAM (BAR0 8 ГБ)**, **MSI-Mode**, **Shader Cache Always On**, подписи **WHQL**, **UEFI**, **ASPM**, профиль **SPPT** и автоисправление найденных проблем в 1 клик.

<p align="center">
  <img src="assets/screenshots/02_readiness.png" alt="AMD BC-160 Software — Проверка готовности ПК" width="840" />
</p>

#### Инструменты, режимы работы и Auto-FSR 4.1.2
Быстрое переключение **Hybrid Mode**, **Windows MPO**, **AM5 BootWake (Код 43)**, встроенный **UEFI-анлокер звука Mini-DP (`1002:AB38`)**, починка Adrenalin и управление **Zero-Tray Auto-FSR 4.1.2** (`Navi 12` / `Lite` / `Full` / `OFF`) с автосканированием одиночных игр.

<p align="center">
  <img src="assets/screenshots/03_tools_fsr4.png" alt="AMD BC-160 Software — Инструменты и Auto-FSR 4.1.2" width="840" />
</p>

#### Встроенная ИИ-техподдержка и проверка приватности (`Support`)
Интерактивный помощник с агентской диагностикой ПК (сам читает логи Windows, реестр, подписи и готовность), историей чатов, безопасными фиксами по подтверждению и кнопкой **«Приватность / Код»** (открытый код на GitHub + просмотр последнего отправленного JSON). Подтверждённые баги драйвера автоматически передаются разработчику с техническим разбором.

<p align="center">
  <img src="assets/screenshots/04_ai_support.png" alt="AMD BC-160 Software — Встроенная ИИ-поддержка" width="840" />
</p>

#### 11 языков интерфейса
Мгновенное переключение языка для установщика, `AMD BC-160 Software` и ответов встроенной ИИ-поддержки: Русский, English, Українська, 简体中文, 日本語, 한국어, Español, Português (BR), Türkçe, Deutsch, Français.

<p align="center">
  <img src="assets/screenshots/05_languages.png" alt="AMD BC-160 Software — 11 языков интерфейса" width="840" />
</p>

### Установка

1. Распакуйте архив в папку без кириллицы (например, `C:\BC160_v4`).
2. Запустите `BC160_Installer.exe` (язык переключается во вкладке **НАСТРОЙКИ**; для автодокачки драйвера на вторую карту AMD нужен интернет).
3. Нажмите **УСТАНОВИТЬ ДРАЙВЕР** и перезагрузите ПК.

### Совместимость (Windows 10/11)

| Конфигурация | Поддержка |
|---|---|
| **BC-160 с Mini-DP** | DP 1.4: до 4K 120/144 Гц, 2K/FHD 240+ Гц; звук через встроенный анлокер (для сна используйте гибернацию S4) |
| **Intel iGPU / NVIDIA** | Авто-настройка гибридного режима без фантомного монитора (если на Win11 не запускаются игры — отключите MPO в Инструментах) |
| **AMD AM5 Ryzen 7000 / 9000** | Работает сразу (в BIOS: Above 4G=ON, CSM=OFF, ReBAR=OFF) |
| **AMD AM4 Vega (5600G и др.), RX Vega, RX 400/500, R7/R9, AM5 8000G, RX 7000/9000** | Параллельная установка официального WHQL-драйвера из Microsoft Catalog + авто-приоритет BC-160 |

### Linux

Разблокировка видеовыхода, кодеков и звука Mini-DP:
```bash
curl -LO https://raw.githubusercontent.com/Ex1ze4456/AMD-BC160-Driver-All-in-One/main/Linux/bc160_linux_unlock.py
sudo python3 bc160_linux_unlock.py
sudo reboot
```
Флаги: `--status`, `--audio-only`, `--uninstall`.

---

## English

### Download (`v4.2.8`)

**[BC160-WHQL-AllInOne-26.12.1-Native-v4.2.8.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-All-in-One/releases/download/v4.2.8/BC160-WHQL-AllInOne-26.12.1-Native-v4.2.8.7z)** *(~986 MB — all-in-one archive)*

Included:
- **AMD Adrenalin 26.12.1 (WHQL)** — no Test Signing, no Radeon.ID, working Adrenalin panel, tuning, full **OpenCL / HIP / Vulkan**, stable clocks under load, Mini-DP idle black-screen fix (`PP_GfxOffControl=0`), **Intel UHD / Hybrid SDMA anti-deadlock fix (`KMD_BackingStoreMgrEnabled=0` + SDMA copy-engine stability)**, **MSI-Mode** (lower DPC latency), **Shader Cache Always On** (less stutter), **ReBAR / SAM (BAR0)** support & detection, native **FSR 4 (`UPSCALE UPGRADE`)** status and **Anti-Lag 2** latency in overlay, and automatic GPU registry ACL unlock (white-screen / SPPT fix). Adapter name: **AMD BC-160**.
- **Redesigned `AMD BC-160 Software` (`BC160_Updater.exe`)** — de-cluttered 5-tab top navigation (`Updates`, `Tools` [with `Utilities`, `Readiness`, `Backups`, `Audit` sub-tabs], `System`, `Support`, `Language`), full edge/corner window resizing, and Maximize / Full-Screen (`□` / header double-click / `F11`) with responsive layouts across all 11 languages.
- **Experimental SoftRT (`BC160-SoftRT v0.9.1` / Layer `v0.9.3`, `Tools → SOFTRT (BETA)`)** — software Ray Tracing emulation on RDNA 1 / Navi 12 without hardware RT cores. Auto-detects and enables per-game emulation for **DOOM: The Dark Ages** and **Indiana Jones and the Great Circle**; all other discovered or manually added games (Vulkan or DX12 via bundled VKD3D-Proton + DXVK) are strictly opt-in experimental. Anti-cheat titles are always blocked, and the global HKCU Vulkan layer stays behind an explicit warning toggle.
- **Undervolt SPPT Profile (`1570 MHz / 850 mV`)** — stable `bc160_undervolt_sppt.bin` preset (stock core clocks at 850 mV, 175 W): selectable directly inside the installer (**Stock / UV / OC**) and in `AMD BC-160 Software` (`Tools → Utilities`: **Stock / Undervolt / OC / VBIOS**).
- **Built-in AI Support (SUPPORT tab, all 11 languages)** — interactive diagnostics assistant inside `AMD BC-160 Software`: **binary Navi 10/12 SPPT parser** (reads actual Core/HBM2/SoC clocks, voltages, PPT/TDC & OC/UV status), full PC telemetry (CPU, RAM, motherboard/BIOS, drives, pagefile, display mode), **live GitHub repository access** (releases, commits, issues, manifest), 1-click confirmed fixes (including SPPT profile switching), Privacy & Open-Source Inspector, and automatic escalation of confirmed driver bugs.
- **Secondary AMD GPU / iGPU** — AM5 Ryzen 7000/9000 and RDNA 1/2 work out of the box; for AM4 Vega (2200G–5700G), RX Vega, RX 400/500, R7/R9/HD 7000, AM5 8000G, and RX 7000/9000 the installer fetches the matching official WHQL driver from Microsoft Update Catalog side-by-side.
- **Zero-Tray Auto-FSR 4.1.2** — new **FSR 4.1.2 Navi 12** mode (optimized for BC-160, ~0.4 ms faster at 1080p and ~1.3 ms faster at 4K with zero frame-skip) plus instant switching to stock **Lite / Full** in the installer and AMD BC-160 Software. Online anti-cheat titles are skipped and system WHQL DriverStore files stay unmodified.
- **Installer (`BC160_Installer.exe`) & AMD BC-160 Software (`BC160_Updater.exe`)** — 11 languages (RU, EN, UK, ZH, JA, KO, ES, PT-BR, TR, DE, FR), system readiness check, built-in support chat, updates, 1-click backups, and signature audit.
- **Tools** — patched **MorePowerTool** and UEFI Mini-DP Audio Unlocker (Secure Boot compatible).

Standalone tools:
- [MorePowerTool_BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-All-in-One/releases/download/v4.0/MorePowerTool_BC160.zip) *(bundled in installer)*
- [BC160-Audio-Unlocker-v1.1.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-All-in-One/releases/download/v4.0/BC160-Audio-Unlocker-v1.1.zip) *(bundled in installer)*
- [OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-All-in-One/releases/download/v4.0/OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip) — OptiScaler for games without native FSR 3.1/4
- [BC160-Linux-Unlocker.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-All-in-One/releases/download/v4.0/BC160-Linux-Unlocker.7z)

### Interface & Features

#### Updates & Driver Status
Live overview of installed WHQL kernel, UMD, FSR 4 mode, SPPT profile, and display topology, plus 1-click delta hotfix updates with automatic app self-restart.

<p align="center">
  <img src="assets/screenshots/01_updates.png" alt="AMD BC-160 Software — Updates & Driver Overview" width="840" />
</p>

#### System Readiness Check
Automated platform audit covering real hardware **Resizable BAR / SAM (8 GB BAR0)**, **MSI-Mode**, **Shader Cache Always On**, **WHQL signatures**, **UEFI**, **ASPM**, and **SPPT** profiles with 1-click auto-fix.

<p align="center">
  <img src="assets/screenshots/02_readiness.png" alt="AMD BC-160 Software — System Readiness Check" width="840" />
</p>

#### Tools, Live Modes & Zero-Tray Auto-FSR 4.1.2
Instant toggles for **Hybrid Mode**, **Windows MPO**, and **AM5 BootWake (Code 43)**, bundled **Mini-DP UEFI Audio Unlocker (`1002:AB38`)**, Adrenalin repair, and **Auto-FSR 4.1.2** (`Navi 12` / `Lite` / `Full` / `OFF`) with automatic single-player game scanning.

<p align="center">
  <img src="assets/screenshots/03_tools_fsr4.png" alt="AMD BC-160 Software — Tools & Auto-FSR 4.1.2" width="840" />
</p>

#### Built-in AI Support & Privacy Inspector
Interactive diagnostics assistant that checks Windows Event Logs, registry, signatures, and readiness automatically, keeps multi-chat history, proposes safe 1-click confirmed fixes, and includes a **Privacy / Source** inspector (open-source GitHub links + live JSON payload viewer). Confirmed driver bugs are escalated to the developer automatically.

<p align="center">
  <img src="assets/screenshots/04_ai_support.png" alt="AMD BC-160 Software — Built-in AI Support" width="840" />
</p>

#### 11 Interface Languages
Instant language switching across Installer, `AMD BC-160 Software`, and AI Support replies: Russian, English, Ukrainian, Simplified Chinese, Japanese, Korean, Spanish, Brazilian Portuguese, Turkish, German, and French.

<p align="center">
  <img src="assets/screenshots/05_languages.png" alt="AMD BC-160 Software — 11 Interface Languages" width="840" />
</p>

### Installation

1. Extract to an ASCII path (e.g. `C:\BC160_v4`).
2. Run `BC160_Installer.exe` (change language in the **SETTINGS** tab; keep internet enabled if a secondary AMD GPU driver needs Microsoft Catalog download).
3. Click **INSTALL DRIVER** and reboot.

### Compatibility (Windows 10/11)

| Setup | Support |
|---|---|
| **BC-160 with Mini-DP** | DP 1.4: up to 4K 120/144 Hz, 2K/FHD 240+ Hz; audio via built-in unlocker (use S4 Hibernate instead of S3 Sleep) |
| **Intel iGPU / NVIDIA** | Automatic render-only hybrid setup without phantom displays (if games fail to launch on Win11, toggle MPO off in Tools) |
| **AMD AM5 Ryzen 7000 / 9000** | Works out of the box (BIOS: Above 4G=ON, CSM=OFF, ReBAR=OFF) |
| **AMD AM4 Vega (5600G, etc.), RX Vega, RX 400/500, R7/R9, AM5 8000G, RX 7000/9000** | Side-by-side official WHQL install from Microsoft Catalog + automatic BC-160 default GPU priority |

---

## Технические подробности / Technical Details

<details>
<summary>Развернуть технические детали v4.2.8 (RU)</summary>

- **Встроенная агентская техподдержка и SPPT-инспектор (v4.2.8):**
  - Бинарный разбор таблицы `smu_11_0_powerplay_table` (`fmt=14`, Navi 10/12) + сверка по SHA-256 встроенных профилей (`Safe Stock` `1570 / 1000 mV`, `Undervolt` `1570 / 850 mV`, `OC Unlock` `1800 / 1100 mV`, `Custom OC/UV`, `VBIOS`). Исключены ложные ответы «карта в стоке» при кастомных MPT-таблицах.
  - Инструменты `read_sppt_and_tuning` и `set_sppt_profile` (`safe` / `undervolt` / `oc` / `none`), расширенная аппаратная сводка (CPU, DIMM/MHz, плата/BIOS, диски, commit, разрешение/Hz), адаптивная ширина ключей в карточке `SPPT`.
  - Серверный бэкенд `/api/ai-support` подтягивает живой кэшированный (TTL 5 мин) контекст репозитория (`update_manifest.json`, 5 последних релизов, 5 коммитов `main`) и умеет вызывать `github_get_releases`, `github_list_issues` и `github_read_file` строго в пределах `Ex1ze4456/AMD-BC160-Driver-All-in-One`.

- **Встроенная агентская техподдержка (вкладка «ПОДДЕРЖКА» в `BC160_Updater.exe`):**
  - Современный анимированный чат с поддержкой Markdown (заголовки, жирный текст, код-плашки, списки), потоковым выводом текста, историей нескольких чатов (`SupportChats\chats.json`) и всплывающими pop-up уведомлениями.
  - Автоматический локальный тулбокс чтения (с маскировкой имени пользователя `<USER>`): быстрая диагностика BC-160, `BC160_Readiness`, журнал событий Windows (TDR / WHEA / краши), лог установки, реестр GPU/MPO/HAGS, аудит подписей EAC и проверка папок игр.
  - Безопасные системные фиксы (`ApplyHotfix`, MPO, Hybrid, AM5 BootWake, `RepairAdrenalin`, `FixSecondAmd`, `FixRe9`, переключение FSR 4, очистка кэшей шейдеров, перезапуск BC-160, приоритет GPU) применяются только после подтверждения пользователем кнопкой в чате.
  - Умная фильтрация обращений: не-драйверные проблемы (BIOS, БП, кабель, разгон, игры/моды) разбираются локально без спама; подтверждённые подозрения на баг драйвера автоматически отправляются разработчику в Telegram с полным `.txt` логом и техническим комментарием («В чём дело» + «Подозрение»).
  - Серверная часть на Vercel (`/api/ai-support`, `thinkingLevel: HIGH`, автопереключение по 4 API-ключам) — ключи хранятся только на сервере и работают без VPN.

- **Драйвер:** официальный пакет **Adrenalin `26.12.1`** (`32.0.21045.35002`, `u0206915.inf`, `u0206915.cat`). `amdkmdag.sys` и все DLL в `DriverStore` остаются оригинальными с подписью Microsoft WHQL (`Status = Valid`). Перед `DiInstallDevice` восстанавливается стоковый `amdgcf.dat` (убирает предупреждение Windows «драйвер не подписан»), а патч `B026884\amdgcf.dat` (`0x7360`, ревизии `0xC0..0xC7`, `MetroHash64` BE `seed = 0`) применяется строго после `DiInstallDevice`.
- **Чистая установка, OpenCL/Vulkan, производительность (MSI / ShaderCache / ReBAR) и права реестра:**
  - Флаг `DI_NEEDREBOOT` в `DiInstallDevice` откладывает запуск `amdkmdag.sys` до записи SPPT и флагов стабильности — исключает чёрный экран и 100% кулер на Mini-DP при Clean Install.
  - Автоматическая разблокировка ACL реестра (`SeTakeOwnershipPrivilege` + `Administrators FullControl` по SID `S-1-5-32-544`) на залоченных ключах `Class\{4d36e968-...}\000X` и `UMD` — устраняет белый экран, `Failed to write SPPT` и `Access Denied` (Issue #4).
  - Полное развёртывание подписанных компонентов `[OCL.System32]` / `[OCL.Syswow64]` (`amd_comgr_2.dll`, `amd_comgr32.dll`, `amdhip64_6.dll`, `amdmmcl*.dll`, `hiprt*`, `clinfo.exe`), привязка `OpenCLDriverName(Wow)` и страховочная проверка `vulkan-1.dll` / `VulkanDriverName` для чистых установок после DDU.
  - `PP_SclkDeepSleepDisable=1`, `PP_DisableVoltageIsland=1`, `PP_DisableULV=1`, `PP_DisableGfxOffPerWorkload=1` (стабильные частоты и MCLK под нагрузкой без перегрева в простое), **MSI-Mode** (`MSISupported=1` на PCIe-устройстве BC-160), **Shader Cache Always On** (`UMD\ShaderCache=32 00`), `KMD_RebarControlSupport=1` + `KMD_EnableReBarForLegacyASIC=1` и проверка реального аппаратного `BAR0` (8 ГБ vs 256 МБ) в Readiness.
  - Автоматическая очистка `PP_EnableAllPMLogSensors` на BC-160 — возвращает реальное энергопотребление ГП (`ASIC_POWER`) в Adrenalin вместо `0 Вт` и убирает пустые строки `UVD/VCE` в GPU-Z.
  - Включён нативный статус **FSR 4 (`UPSCALE UPGRADE`)** и флаг задержки **Anti-Lag 2** (`MlsrSupportOverride=1`, `forceDelagNextSupport=1`).
- **Авто-FSR 4.1.2 без трея (`BC160_FSR4_Auto.exe` + `BC160_dxgi_proxy.dll` / `BC160_version_proxy.dll` + `FSR4_Navi12`):**
  - **Режим `FSR 4.1.2 Navi 12` (по умолчанию):** оптимизированный INT8-конвейер под RDNA 1 / `gfx1011` (`Skip=0`, сетка `Grid=3.0` кратная 128, FP16 pre-tonemap, `GatherRed` depth dilation, VGPR-streamed heads) — `~0.87 мс` @ 1080p (−29%) и `~3.20 мс` @ 4K (−30%) против стокового Lite, без пропуска кадров. Подключается в памяти через перехват `UpdateFfxApiProviderEx`; в любой момент переключается обратно на стоковые **Lite** или **Full**.
  - Фоновый мониторинг NTFS MFT/USN Journal определяет одиночные игры с `amd_fidelityfx_*.dll` и размещает рядом прокси (`~26 КБ`, резервный `version.dll` если `dxgi.dll` занят OptiScaler/ReShade, с защитой от двойного хука с OptiScaler).
  - Онлайн-игры с античитами (EAC, BattlEye, Vanguard, Faceit, ACE, nProtect, XIGNCODE, HoYoKProtect и др.) пропускаются.
  - Внутри процесса игры через `LdrRegisterDllNotification` патчатся `amdxc64.dll` (gate FSR 4 под `26.12.1`/`26.11.2` + фикс зависания компилятора `pass 0x37` в UE5) и `amdxcffx64.dll` (`Navi 12` / `Lite` / `Full`), файлы в Windows `DriverStore` остаются нетронутыми.
- **Гибридные системы (Intel / AMD / NVIDIA) и Windows 11 Anti-Freeze / MPO:**
  - Для слепой BC-160 на WDDM 3.0+ (Intel UHD/Arc, AMD 5600G, AM5, NVIDIA): `KMD_HybridGraphicsLocalDisplaySupport=0`, `KMD_BackingStoreMgrEnabled=0` (как в `24.Q4 Pro` / `R-ID 2210`, устраняет блокировку `NtGdiDdDDIDestroyAllocation2` и утечку VRAM), без `KMD_EnableDceVmSupport` и с `HighPerfAdapter=1002&7360&A341002;`.
  - **Фикс дедлока SDMA (`NodeOrdinal=1`) в Hybrid Mode (v4.2.7):** для BC-160 (на ключе класса и в службе `amduw23g-206915-0f6fb46c`) отключаются SDMA/DRMDMA power/clock gating и preemption (`DisableDrmdmaPowerGating=1`, `DisableDrmdmaMGCG=1`, `DisableSdmaMGCG=1`, `DisableSdmaMGLS=1`, `KMD_EnableContextBasedPowerManagement=0`, `KMD_EnableSDMAPreemption=0`, `KMD_EnableSdmaRefetchPageBugWA=1`), что устраняет зависания межадаптерного копирования BC-160 → Intel UHD в DX11/DX12 на Win11 26H2+. В `Tools\BC160_Hybrid_SDMA_AB_Test.bat` также вложен расширенный A/B тестер.
  - **На Windows 11 (`Build >= 22000`) в Hybrid-режиме** автоматически применяются per-adapter фиксы только на BC-160 (`KMD_EnableDisplayableSupport=0` — отключает WDDM 3.x CASO, `KMD_MPOSupport=0`, `KMD_FlipIndependent=0`, `KmdEnableHwFlipQueue=0`), плюс `SwapEffectUpgradeEnable=0` и `HwSchMode=1` (HAGS OFF) — устраняет зависание картинки при идущем звуке без ухудшения цветопередачи / 10-бит / HDR (на Mini-DP эти флаги не ставятся).
  - Стоковый глобальный Windows MPO сохраняется по умолчанию; ручное отключение MPO в Инструментах ставит сразу оба ключа `Dwm\OverlayTestMode=5` + `GraphicsDrivers\DisableOverlays=1` (для Win11 24H2/25H2) и сохраняется между обновлениями.
  - Для старых NVIDIA `<470` (Win10 GT 610 и др.) сохраняются `KMD_EnableDceVmSupport=1` и `KMD_BackingStoreMgrEnabled=0`.
  - Переключение Hybrid OFF в `BC160_Updater` / `BC160_Installer` корректно восстанавливает `KMD_EnableDceVmSupport=1`, `KMD_BackingStoreMgrEnabled=0`, снимает headless Win11-флаги и восстанавливает DAL-флаги для Mini-DP; последующие хотфиксы сохраняют выбранный режим.
  - Для второй карты AMD драйвер ставится параллельно (`amduw23g-206915-0f6fb46c` не конфликтует с `amdwddmg` / `amdkmdag` / `amduw23g`).
- **Mini-DP, звук `1002:AB38` и сон:**
  - Для прямого Mini-DP применяются `KMD_EnableDceVmSupport=1`, `KMD_BackingStoreMgrEnabled=0`, `KMD_EnableSeamlessBoot=0`, `DalDisableBootOptimizations=1`, `DalEnableHblankBorrow=1`.
  - Включается гибернация S4 (`powercfg /hibernate on`, `HiberbootEnabled=0`, `ShowHibernateOption=1`) и задача `BC160_AudioEndpoint_Recover` для восстановления аудио-эндпоинта после перезагрузки.
- **Диагностика, Resident Evil Requiem (`re9.exe`) и UI:** изолированные пробы DX12/Vulkan/OpenGL/ADL/VR с жёсткими таймаутами (устранён `exit=-2`), UTF-8 Event Log, распознавание `FSR 4.1.2 Navi 12` в проверке готовности, автоматическая настройка `config.ini` для `re9.exe` и защита от отката при запуске из папки хотфикса.
- **Локализация:** 11 языков, общая настройка в `HKCU\Software\BC160_Software\UiLang` для установщика и `AMD BC-160 Software`.

</details>

<details>
<summary>Expand Technical Details v4.2.8 (EN)</summary>

- **Built-in Agentic Support & SPPT Inspector (v4.2.8):**
  - Binary `smu_11_0_powerplay_table` parser (`fmt=14`, Navi 10/12) + SHA-256 classification (`Safe Stock` `1570 / 1000 mV`, `Undervolt` `1570 / 850 mV`, `OC Unlock` `1800 / 1100 mV`, `Custom OC/UV`, `VBIOS`), eliminating false "stock clocks" answers on custom MPT tables.
  - Added `read_sppt_and_tuning` and `set_sppt_profile` (`safe` / `undervolt` / `oc` / `none`) tools, full hardware telemetry (CPU, DIMM/MHz, board/BIOS, drives, commit, display mode), and auto-measured KV label width in the `SPPT` status row.
  - Server-side `/api/ai-support` injects live cached (5 min TTL) GitHub context (`update_manifest.json`, last 5 releases, last 5 commits on `main`) and supports `github_get_releases`, `github_list_issues`, and `github_read_file` locked strictly to `Ex1ze4456/AMD-BC160-Driver-All-in-One`.

- **Built-in Agentic Support (SUPPORT tab in `BC160_Updater.exe`):**
  - Modern animated chat UI with rich Markdown rendering (headings, bold, inline code chips, lists), progressive text streaming, persistent multi-chat history (`SupportChats\chats.json`), and sliding pop-up toast notifications.
  - Automatic read-only local diagnostic toolbox (auto-masking Windows username as `<USER>`): fast BC-160 diagnostics, `BC160_Readiness`, Windows Event Log (TDR / WHEA / crashes), install log tail, GPU/MPO/HAGS registry inspection, EAC signature audit, and game folder inspection.
  - Safe whitelisted fixes (`ApplyHotfix`, MPO, Hybrid, AM5 BootWake, `RepairAdrenalin`, `FixSecondAmd`, `FixRe9`, FSR 4 switching, shader cache cleanup, BC-160 device restart, per-game GPU preference) always require explicit 1-click user confirmation.
  - Smart triage: non-driver issues (BIOS, PSU, cable, manual OC, game mods) are explained locally without spamming reports; confirmed suspected driver bugs are escalated automatically to Telegram with the full `.txt` log and technical triage commentary.
  - Server-side Vercel backend (`/api/ai-support`, `thinkingLevel: HIGH`, 4-key automatic failover) — keys stay strictly server-side with zero secrets in `.exe`.

- **Driver stack:** official **Adrenalin `26.12.1`** (`32.0.21045.35002`, `u0206915.inf`, `u0206915.cat`). `amdkmdag.sys` and all DriverStore DLLs stay unmodified Microsoft WHQL signed (`Status = Valid`). Stock `amdgcf.dat` is ensured before `DiInstallDevice` so catalog verification passes with zero unsigned driver warnings; BC-160 revisions `(0x7360, 0xC0..0xC7)` with recalculated `MetroHash64` (BE, `seed = 0`) are applied strictly after `DiInstallDevice`.
- **Clean Install, OpenCL/Vulkan, Performance (MSI / ShaderCache / ReBAR) & Registry ACLs:**
  - `DI_NEEDREBOOT` in `DiInstallDevice` defers `amdkmdag.sys` start until SPPT and stability flags are written — eliminates Clean Install black-screen / 100% fan lockups on direct Mini-DP.
  - Automatic GPU registry ACL unlock (`SeTakeOwnershipPrivilege` + `Administrators FullControl` via locale-independent SID `S-1-5-32-544`) on locked `Class\{4d36e968-...}\000X` & `UMD` keys — eliminates white screen, `Failed to write SPPT`, and registry access denied errors (Issue #4).
  - Full deployment of signed `[OCL.System32]` / `[OCL.Syswow64]` components (`amd_comgr_2.dll`, `amd_comgr32.dll`, `amdhip64_6.dll`, `amdmmcl*.dll`, `hiprt*`, `clinfo.exe`), `OpenCLDriverName(Wow)` registration, and fail-safe `vulkan-1.dll` / `VulkanDriverName` verification for clean DDU installs.
  - `PP_SclkDeepSleepDisable=1`, `PP_DisableVoltageIsland=1`, `PP_DisableULV=1`, `PP_DisableGfxOffPerWorkload=1` for stable clocks/MCLK under load without raising idle temps, **MSI-Mode** (`MSISupported=1` on BC-160 PCIe device), **Shader Cache Always On** (`UMD\ShaderCache=32 00`), `KMD_RebarControlSupport=1` + `KMD_EnableReBarForLegacyASIC=1`, and real hardware `BAR0` (8 GB vs 256 MB) Readiness detection.
  - Automatic cleanup of `PP_EnableAllPMLogSensors` on BC-160 — restores real GPU power telemetry (`ASIC_POWER`) in Adrenalin instead of `0 W` and removes phantom `UVD/VCE` entries in GPU-Z.
  - Native **FSR 4 (`UPSCALE UPGRADE`)** overlay status and **Anti-Lag 2** latency flag enabled (`MlsrSupportOverride=1`, `forceDelagNextSupport=1`).
- **Zero-Tray Auto-FSR 4.1.2 (`BC160_FSR4_Auto.exe` + `BC160_dxgi_proxy.dll` / `BC160_version_proxy.dll` + `FSR4_Navi12`):**
  - **`FSR 4.1.2 Navi 12` mode (default):** INT8 pipeline tuned specifically for RDNA 1 / `gfx1011` (`Skip=0`, 128-aligned `Grid=3.0`, FP16 pre-tonemap, `GatherRed` depth dilation, VGPR-streamed heads) — `~0.87 ms` @ 1080p (−29%) and `~3.20 ms` @ 4K (−30%) vs stock Lite, zero frame-skip. Routed in memory via `UpdateFfxApiProviderEx`; switchable back to stock **Lite** or **Full** at any time.
  - Low-overhead NTFS MFT/USN scanner detects single-player titles using `amd_fidelityfx_*.dll` and deploys a ~26 KB proxy (`version.dll` fallback when `dxgi.dll` is occupied by OptiScaler/ReShade, with OptiScaler conflict guard).
  - Online titles with anti-cheat (EAC, BattlEye, Vanguard, Faceit, ACE, nProtect, XIGNCODE, HoYoKProtect, etc.) are skipped.
  - Inside the game process, `LdrRegisterDllNotification` patches `amdxc64.dll` (FSR 4 gate for `26.12.1`/`26.11.2` + UE5 compiler `pass 0x37` hang fix) and `amdxcffx64.dll` (`Lite` / `Full`) in RAM only, keeping Windows `DriverStore` untouched.
- **Hybrid setups (Intel / AMD / NVIDIA) & Windows 11 Anti-Freeze / MPO:**
  - Headless BC-160 on WDDM 3.0+ (Intel UHD/Arc, AMD 5600G, AM5, NVIDIA): `KMD_HybridGraphicsLocalDisplaySupport=0`, `KMD_BackingStoreMgrEnabled=0` (matching official `24.Q4 Pro` / `R-ID 2210`, fixing `NtGdiDdDDIDestroyAllocation2` hangs and stuck VRAM), `KMD_EnableDceVmSupport` removed, `HighPerfAdapter=1002&7360&A341002;`.
  - **Hybrid Mode SDMA (`NodeOrdinal=1`) Anti-Deadlock Fix (v4.2.7):** applies SDMA/DRMDMA power/clock-gating & preemption stability flags (`DisableDrmdmaPowerGating=1`, `DisableDrmdmaMGCG=1`, `DisableSdmaMGCG=1`, `DisableSdmaMGLS=1`, `KMD_EnableContextBasedPowerManagement=0`, `KMD_EnableSDMAPreemption=0`, `KMD_EnableSdmaRefetchPageBugWA=1`) across both BC-160 adapter Class and `amduw23g-206915-0f6fb46c` service to prevent cross-adapter copy stalls on Intel UHD + Win11 26H2+ in DX11/DX12. An extended A/B tester is also bundled at `Tools\BC160_Hybrid_SDMA_AB_Test.bat`.
  - **On Windows 11 (`Build >= 22000`) Hybrid**, per-adapter BC-160 anti-freeze flags (`KMD_EnableDisplayableSupport=0` disabling WDDM 3.x CASO, `KMD_MPOSupport=0`, `KMD_FlipIndependent=0`, `KmdEnableHwFlipQueue=0`) plus `SwapEffectUpgradeEnable=0` and `HwSchMode=1` (HAGS OFF) are applied automatically — fixes video freezes while audio keeps playing with zero 10-bit/HDR color regression (Mini-DP stays untouched).
  - Global Windows MPO stays stock by default; manual MPO disable in Tools sets both `Dwm\OverlayTestMode=5` + `GraphicsDrivers\DisableOverlays=1` (for Win11 24H2/25H2) and persists across updates.
  - Legacy NVIDIA `<470` (Win10 GT 610, etc.) keeps `KMD_EnableDceVmSupport=1` and `KMD_BackingStoreMgrEnabled=0`.
  - Disabling Hybrid Mode restores `KMD_EnableDceVmSupport=1`, `KMD_BackingStoreMgrEnabled=0`, and Mini-DP DAL flags cleanly and preserves user-pinned Mini-DP across hotfixes.
  - Secondary AMD GPUs install side-by-side (`amduw23g-206915-0f6fb46c` isolated from `amdwddmg` / `amdkmdag` / `amduw23g`).
- **Mini-DP, `1002:AB38` Audio & Sleep:**
  - Direct Mini-DP sets `KMD_EnableDceVmSupport=1`, `KMD_BackingStoreMgrEnabled=0`, `KMD_EnableSeamlessBoot=0`, `DalDisableBootOptimizations=1`, `DalEnableHblankBorrow=1`.
  - Enables S4 Hibernate (`powercfg /hibernate on`, `HiberbootEnabled=0`, `ShowHibernateOption=1`) and `BC160_AudioEndpoint_Recover` task for ultrawide audio endpoint recovery on logon.
- **Diagnostics, Resident Evil Requiem (`re9.exe`) & UI:** timeout-isolated DX12/Vulkan/OpenGL/ADL/VR probes (fixes `exit=-2`), UTF-8 Event Log, `FSR 4.1.2 Navi 12` Readiness detection, hotfix folder safety, and automatic `re9.exe` `config.ini` tuning.
- **Localization:** 11 languages, shared setting in `HKCU\Software\BC160_Software\UiLang` for both Installer and `AMD BC-160 Software`.

</details>

---

### Поддержка / Links
- **Telegram:** [@Ex1zeQuat](https://t.me/Ex1zeQuat)
- **Telegram автора / Author:** [@Ex1ze456](https://t.me/Ex1ze456)
- **Поддержать проект / Donate:** [Donatty (https://donatty.com/ex1ze923)](https://donatty.com/ex1ze923)
- Use at your own risk. All AMD driver binaries belong to Advanced Micro Devices, Inc. [MIT License](LICENSE)
