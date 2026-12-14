# AMD BC-160 Driver & UMD Swapper

Установщик драйверов для **AMD BC-160** (и Radeon Pro 5600M, Navi 12 `DEV_7360`) под Windows 10/11 и Linux.
Официальные WHQL-ядра `24.5.1` и `22.10.3` (WDDM 3.1), фикс белого экрана на Mini-DP (`KMD_EnableDceVmSupport=1`), UMD и Adrenalin `26.11.2`, OpenCL, анлокер звука по Mini-DP (Secure Boot ON), графический установщик + апдейтер с бэкапами и опциональный нативный FSR 4.1.2.

[![Telegram](https://img.shields.io/badge/Telegram-@Ex1zeQuat-2CA5E0?style=for-the-badge&logo=telegram&logoColor=white)](https://t.me/Ex1zeQuat)
[![Release](https://img.shields.io/github/v/release/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper?style=for-the-badge&color=red)](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/latest)
[![Donate](https://img.shields.io/badge/Donate-Donatty-FF6B00?style=for-the-badge&logo=ko-fi&logoColor=white)](https://donatty.com/ex1ze923)

[Русский](#русский) | [English](#english) | [Linux](#linux-видеовыход-dcn-кодеки-vcn-и-звук-mini-dp-1002ab38) | [Telegram (@Ex1zeQuat)](https://t.me/Ex1zeQuat) | [Поддержать проект (Donatty)](https://donatty.com/ex1ze923)

---

## Русский

### Скачать (`v3.1` — единый установщик)

1. **[BC160-WHQL-AllInOne-26.11.2-DualKMD-WDDM31-v3.1.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v3.1/BC160-WHQL-AllInOne-26.11.2-DualKMD-WDDM31-v3.1.7z)** *(~1.31 ГБ — всё в одном архиве)*
   - Графический установщик **`BC160_Installer.exe`** (RU / EN): автоопределение железа, встроенная полная очистка старых драйверов AMD (`Clean Install`), выбор режима **FSR 4** прямо перед установкой (**`FSR 4.1.2 Lite`**, **`Full`** или **`Не ставить FSR 4 (Чистый)`** для античитов), динамические тумблеры режимов и понятная проверка подписей/античитов.
   - Два официальных ядра Microsoft WHQL без правки `.sys` / `.inf` и без Radeon.ID:
     - **WHQL `24.5.1` (`31.0.24033.1003`, WDDM 3.1, `u0403196.inf`)** — основное ядро (Mini-DP 165 Гц, AM5 `Ryzen 7000 / 8000G`, `Ryzen 6000`, Intel, NVIDIA). Проходит проверку Unreal Engine (`>= 24.3.1`).
     - **WHQL `22.10.3` (`31.0.12029.4013`, WDDM 3.1, `U0385333.inf`)** — автовыбор для встроек AM4 Vega (`2200G–5700G`) и видеокарт вывода **RX 400 / RX 500 Polaris** в паре со слепой BC-160.
   - Подписанные UMD от **Adrenalin `26.11.2`** (DX12 SM 6.8, Vulkan 1.4, OpenGL 4.6) + OpenCL (`amdocl`), Adrenalin `26.11.2`, ReLive, Split-ADL и Tuning/SPPT. Карта отображается в системе, Диспетчере устройств и GPU-Z как **`AMD Radeon BC-160`**.
   - Встроенный UEFI-анлокер звука по Mini-DP/HDMI (`PCI 1002:AB38`, Secure Boot ON).
   - Опциональный нативный **FSR 4.1.2 INT8** (без OptiScaler) + обновлённый переключатель **`BC160_FSR4_Tray.exe`** с окном настроек, настраиваемой глобальной горячей клавишей (по умолчанию `Ctrl + Alt + F4`) и мгновенным переключением в `Stock AMD (Античит)` без перезагрузки:
     - `4L` (зелёная) — FSR 4.1.2 Lite (одиночные игры).
     - `4F` (синяя) — FSR 4.1.2 Full (одиночные игры).
     - `AC` (красная) — стоковые подписанные DLL AMD (для игр с античитами: PUBG, Fortnite, CS2, Valorant, EAC, BattlEye, Vanguard).
   - Центр обновлений **`BC160_Updater.exe`**: проверка обновлений с GitHub, резервное копирование и откат в 1 клик, отправка диагностического лога (работает без VPN).

2. **Отдельные утилиты:**
   - [MorePowerTool_BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v3.1/MorePowerTool_BC160.zip) — пропатченный **MorePowerTool (MPT)** с поддержкой BC-160 (Navi 12 `DEV_7360`) для ручной настройки SPPT.
   - [BC160-Audio-Unlocker-v1.1.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/BC160-Audio-Unlocker-v1.1.zip) — отдельный UEFI-анлокер звука *(уже встроен в установщик)*.
   - [AMD-UMD-Swapper-v1.2.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/AMD-UMD-Swapper-v1.2.zip) — отдельный скрипт для ручной замены UMD.
   - [OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip) — OptiScaler для игр без нативного FSR 3.1/4.
   - [BC160-Linux-Unlocker.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/BC160-Linux-Unlocker.7z) — скрипт разблокировки под Linux.

### Установка

> [!CAUTION]
> Отключите интернет (LAN / Wi-Fi) на время установки и до перезагрузки, чтобы Windows Update не перезаписал ядро в фоне.

1. Распакуйте архив в папку без русских символов (например, `C:\BC160_v3`).
2. Запустите **`BC160_Installer.exe`** (консольный `Install_BC160_WHQL_v3.0.bat` также оставлен в папке).
3. Выберите нужный профиль SPPT и режим FSR 4 (или **`Не ставить FSR 4 (Чистый)`** для постоянного онлайна) и нажмите **`УСТАНОВИТЬ ДРАЙВЕР`** — встроенный `Clean Install` сам удалит старые видеодрайверы AMD, MSI Adrenalin и кэш шейдеров (не трогая Intel, NVIDIA и чипсет AMD).
4. Перезагрузите ПК, после чего можно включать интернет.
5. На вкладке **`ИНСТРУМЕНТЫ`** доступны анлокер звука Mini-DP, динамические тумблеры (UMD, OD8, Hybrid Mode, MPO, AM5 BootWake) и переключатель FSR 4.

### Изменения в `v3.1`
- Объединены сборки Clean и FSR 4 в **один единый архив** — выбор `FSR 4.1.2 Lite / Full` или `Не ставить FSR 4 (Чистый)` теперь прямо в установщике.
- Добавлен графический установщик **`BC160_Installer.exe`** (RU / EN) с живым логом, динамическими тумблерами режимов, понятным аудитом подписей/античитов и встроенной полной очисткой старых драйверов AMD (`Clean Install`).
- Добавлен центр обновлений **`BC160_Updater.exe`** с уведомлениями, бэкапом/откатом в 1 клик и отправкой логов через Vercel-релей (без VPN).
- Обновлён переключатель **`BC160_FSR4_Tray.exe`** (дизайн Adrenalin, RU / EN, настраиваемая глобальная горячая клавиша).
- Добавлено автоопределение **AMD RX 400 / RX 500 Polaris** (`WHQL 22.10.3` в паре со слепой BC-160).
- Видеокарта отображается в системе, Диспетчере устройств и GPU-Z как **`AMD Radeon BC-160`** (через SetupAPI без правки INF).
- Исправлены 2D-полосы/TDR на встройке AM5, ошибка `OpenCL.dll` + регистрация OpenCL в GPU-Z и меню правой кнопки Adrenalin.

### Совместимость (Windows 10/11)

| Конфигурация / видеовыход | Ядро в `v3.1` | Примечание |
|---|---|---|
| **BC-160 с Mini-DP** | `WHQL 24.5.1` | 1920x1080 @ 165 Гц, фикс `KMD_EnableDceVmSupport=1`, звук через анлокер. |
| **Intel iGPU (Haswell+ / Skylake+ / Iris Xe)** | `WHQL 24.5.1` | Hybrid ON, без конфликтов драйверов. |
| **NVIDIA (Kepler / Maxwell / Pascal / Turing+)** | `WHQL 24.5.1` | `GT 1030`, `GTX 750/1050+`, `GT 710/730 (Kepler)` на драйвере 470+. |
| **AMD AM5 (`7000 / 8000G`) и `Ryzen 6000`** | `WHQL 24.5.1` | ID `164E / 15BF / 15C8 / 1681` в `u0403196.inf`, автоустановка BootWake. В BIOS: Above 4G=ON, CSM=OFF, ReBAR=OFF. |
| **AMD AM4 Vega (`2200G–5700G`)** | `WHQL 22.10.3` | Автовыбор (в `24.5.1-rdna` нет Vega). |
| **AMD RX 400 / RX 500 Polaris + слепая BC-160** | `WHQL 22.10.3` | Автовыбор (`24.5.1-rdna` не поддерживает Polaris). |
| **NVIDIA Fermi (391.35) / AMD HD 5000–6000** | Не подходит | Нет нормального DX12/Vulkan passthrough. |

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

### Download (`v3.1` — Unified Package)

1. **[BC160-WHQL-AllInOne-26.11.2-DualKMD-WDDM31-v3.1.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v3.1/BC160-WHQL-AllInOne-26.11.2-DualKMD-WDDM31-v3.1.7z)** *(~1.31 GB — single unified archive)*
   - Graphical installer **`BC160_Installer.exe`** (RU / EN): hardware auto-detection, built-in AMD driver clean wipe (`Clean Install`), choice of **FSR 4** mode right in the installer (**`FSR 4.1.2 Lite`**, **`Full`**, or **`Skip FSR 4 (Clean / EAC)`**), live mode toggles, and plain-language signature/anti-cheat audit.
   - Official unmodified Microsoft WHQL kernels (no Radeon.ID, no custom certificates):
     - **WHQL `24.5.1` (`31.0.24033.1003`, WDDM 3.1, `u0403196.inf`)** — primary kernel for Mini-DP (`165 Hz`), AM5 (`7000 / 8000G`), `Ryzen 6000`, Intel, and NVIDIA. Passes Unreal Engine `>= 24.3.1` checks.
     - **WHQL `22.10.3` (`31.0.12029.4013`, WDDM 3.1, `U0385333.inf`)** — auto-selected for AM4 Vega iGPUs (`2200G–5700G`) and **RX 400 / RX 500 Polaris** display GPUs paired with headless BC-160.
   - Signed **Adrenalin `26.11.2`** UMD (DX12 SM 6.8, Vulkan 1.4, OpenGL 4.6) + OpenCL (`amdocl`), Adrenalin `26.11.2`, ReLive, Split-ADL, and Tuning/SPPT. Displays adapter as **`AMD Radeon BC-160`** without modifying INF files.
   - Built-in UEFI Mini-DP/HDMI Audio Unlocker (`PCI 1002:AB38`, Secure Boot ON).
   - Optional native **FSR 4.1.2 INT8** (no OptiScaler) + redesigned **`BC160_FSR4_Tray.exe`** with Adrenalin UI, custom global hotkey (default `Ctrl + Alt + F4`), and zero-reboot switching (`4L` Lite / `4F` Full / `AC` Stock AMD for anti-cheat games).
   - **`BC160_Updater.exe`**: GitHub update notifier, 1-click backup/rollback, and diagnostic log uploader.

2. **Additional tools:**
   - [MorePowerTool_BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v3.1/MorePowerTool_BC160.zip) — patched **MorePowerTool (MPT)** with BC-160 (Navi 12 `DEV_7360`) support for custom SPPT tuning.
   - [BC160-Audio-Unlocker-v1.1.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/BC160-Audio-Unlocker-v1.1.zip) — standalone UEFI audio unlocker *(already included in the installer)*.
   - [AMD-UMD-Swapper-v1.2.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/AMD-UMD-Swapper-v1.2.zip) — standalone UMD swapper script.
   - [OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip) — OptiScaler for games without native FSR 3.1/4.
   - [BC160-Linux-Unlocker.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/BC160-Linux-Unlocker.7z) — Linux DCN/VCN/Audio unlocker.

### Installation

> [!CAUTION]
> Disconnect from the internet before installing and until reboot is finished, so Windows Update does not overwrite the driver.

1. Extract the archive to an ASCII path (e.g., `C:\BC160_v3`).
2. Run **`BC160_Installer.exe`** (switch language via `RU | EN` in the top bar; console `Install_BC160_WHQL_v3.0.bat` is also included).
3. Choose your SPPT and FSR 4 mode (or **`Skip FSR 4 (Clean / EAC)`**) and click **`INSTALL DRIVER`** — `Clean Install` removes previous AMD display drivers and shader caches automatically (Intel, NVIDIA, and AMD Chipset untouched).
4. Reboot once, then reconnect to the internet.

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
