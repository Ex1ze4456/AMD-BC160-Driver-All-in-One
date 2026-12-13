# AMD BC-160 Driver & UMD Swapper

Установщик драйверов для **AMD BC-160** (и Radeon Pro 5600M, Navi 12 `DEV_7360`) под Windows 10/11 и Linux.
Официальные WHQL-ядра `24.5.1` и `22.10.3` (WDDM 3.1), фикс белого экрана на Mini-DP (`KMD_EnableDceVmSupport=1`), UMD и Adrenalin `26.11.2`, OpenCL, анлокер звука по Mini-DP (Secure Boot ON), графический установщик + апдейтер с бэкапами и сборка с нативным FSR 4.1.2 Lite.

[![Telegram](https://img.shields.io/badge/Telegram-@Ex1zeQuat-2CA5E0?style=for-the-badge&logo=telegram&logoColor=white)](https://t.me/Ex1zeQuat)
[![Release](https://img.shields.io/github/v/release/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper?style=for-the-badge&color=red)](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/latest)
[![Donate](https://img.shields.io/badge/Donate-Donatty-FF6B00?style=for-the-badge&logo=ko-fi&logoColor=white)](https://donatty.com/ex1ze923)

[Русский](#русский) | [English](#english) | [Linux](#linux-видеовыход-dcn-кодеки-vcn-и-звук-mini-dp-1002ab38) | [Telegram (@Ex1zeQuat)](https://t.me/Ex1zeQuat) | [Поддержать проект (Donatty)](https://donatty.com/ex1ze923)

---

## Русский

### Что скачать (`v3.1`)

1. **[BC160-WHQL-AllInOne-26.11.2-DualKMD-WDDM31-FSR4-Lite-v3.1.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v3.1/BC160-WHQL-AllInOne-26.11.2-DualKMD-WDDM31-FSR4-Lite-v3.1.7z)** — **версия с FSR 4.1.2 Lite**
   - Графический установщик **`BC160_Installer.exe`** (RU / EN) с автоопределением конфигурации, встроенной чистой очисткой старых драйверов AMD (`Clean Install`), динамическими тумблерами режимов и проверкой подписей/античитов.
   - Два официальных ядра Microsoft WHQL без правки `.sys` / `.inf` и без Radeon.ID:
     - **WHQL `24.5.1` (`31.0.24033.1003`, WDDM 3.1, `u0403196.inf`)** — основное ядро (Mini-DP 165 Гц, AM5 `Ryzen 7000 / 8000G`, `Ryzen 6000`, Intel, NVIDIA). Проходит проверку Unreal Engine (`>= 24.3.1`).
     - **WHQL `22.10.3` (`31.0.12029.4013`, WDDM 3.1, `U0385333.inf`)** — автовыбор для встроек AM4 Vega (`2200G–5700G`) и видеокарт вывода **RX 400 / RX 500 Polaris** в паре со слепой BC-160.
   - Подписанные UMD от **Adrenalin `26.11.2`** (DX12 SM 6.8, Vulkan 1.4, OpenGL 4.6) + OpenCL (`amdocl`), Adrenalin `26.11.2`, ReLive, Split-ADL и Tuning/SPPT. Карта отображается в системе как **`AMD Radeon BC-160`**.
   - Встроенный UEFI-анлокер звука по Mini-DP/HDMI (`PCI 1002:AB38`, Secure Boot ON).
   - Нативный **FSR 4.1.2 INT8 Lite** (без OptiScaler) + обновлённый переключатель **`BC160_FSR4_Tray.exe`** с окном настроек, настраиваемой глобальной горячей клавишей (по умолчанию `Ctrl + Alt + F4`) и мгновенным переключением без перезагрузки:
     - `4L` (зелёная) — FSR 4.1.2 Lite (одиночные игры).
     - `4F` (синяя) — FSR 4.1.2 Full (одиночные игры).
     - `AC` (красная) — стоковые подписанные DLL AMD (для игр с античитами: PUBG, Fortnite, CS2, Valorant, EAC, BattlEye, Vanguard).
   - Центр обновлений **`BC160_Updater.exe`**: проверка обновлений с GitHub, резервное копирование и откат в 1 клик, отправка диагностического лога.

2. **[BC160-WHQL-AllInOne-26.11.2-DualKMD-WDDM31-v3.1.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v3.1/BC160-WHQL-AllInOne-26.11.2-DualKMD-WDDM31-v3.1.7z)** — **обычная версия (без FSR 4)**
   - Тот же состав (`BC160_Installer.exe`, `BC160_Updater.exe`, ядра `24.5.1` + `22.10.3`, UMD/Adrenalin `26.11.2`, OpenCL, Tuning/SPPT, анлокер звука, AM5 BootWake), без патчей FSR 4. Подходит для постоянного онлайна с античитами.

3. **Отдельные утилиты (в релизе `v1.4.0`):**
   - [BC160-Audio-Unlocker-v1.1.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/BC160-Audio-Unlocker-v1.1.zip) — отдельный UEFI-анлокер звука *(уже встроен в установщик)*.
   - [AMD-UMD-Swapper-v1.2.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/AMD-UMD-Swapper-v1.2.zip) — отдельный скрипт для ручной замены UMD.
   - [OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip) — OptiScaler для игр без нативного FSR 3.1/4.
   - [BC160-Linux-Unlocker.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/BC160-Linux-Unlocker.7z) — скрипт разблокировки под Linux.

### Установка

> [!CAUTION]
> Отключите интернет (LAN / Wi-Fi) на время установки и до перезагрузки, чтобы Windows Update не перезаписал ядро в фоне.

1. Распакуйте архив в папку без русских символов (например, `C:\BC160_v3`).
2. Запустите **`BC160_Installer.exe`** (консольный `Install_BC160_WHQL_v3.0.bat` также оставлен в папке).
3. Проверьте выбранное ядро и нажмите **`УСТАНОВИТЬ ДРАЙВЕР`** — встроенный `Clean Install` сам удалит старые видеодрайверы AMD, MSI Adrenalin и кэш шейдеров (не трогая Intel, NVIDIA и чипсет AMD), затем поставит ядро WHQL, UMD `26.11.2`, OpenCL, Adrenalin и Tuning/SPPT.
4. Перезагрузите ПК, после чего можно включать интернет.
5. При необходимости откройте вкладку **`ИНСТРУМЕНТЫ`** для анлокера звука Mini-DP, управления MPO / Hybrid Mode / AM5 BootWake или переключения FSR 4.

### Изменения в `v3.1`
- Добавлен графический установщик **`BC160_Installer.exe`** (RU / EN) с живым логом, динамическими тумблерами режимов, понятным аудитом подписей/античитов и встроенной полной очисткой старых драйверов AMD (`Clean Install`).
- Добавлен центр обновлений **`BC160_Updater.exe`** с уведомлениями, резервным копированием/откатом в 1 клик и отправкой логов через Vercel-релей (работает без VPN).
- Обновлён переключатель **`BC160_FSR4_Tray.exe`** (интерфейс в стиле Adrenalin, RU / EN, настраиваемая глобальная горячая клавиша).
- Добавлено автоопределение **AMD RX 400 / RX 500 Polaris** (выбирает `WHQL 22.10.3` при работе в паре со слепой BC-160).
- Видеокарта теперь отображается в системе, Диспетчере устройств и GPU-Z как **`AMD Radeon BC-160`** (через SetupAPI без правки INF).
- Исправлено: `KMD_EnableDceVmSupport=1` больше не применяется к встройке AM5 на слепых сборках (убирает 2D-полосы/TDR); добавлена установка `amdocl.inf` + `OpenCL.dll` и регистрация Khronos OpenCL; корректная переустановка MSI Adrenalin с возвратом пункта в меню правой кнопки мыши.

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

### Downloads (`v3.1`)

1. **[BC160-WHQL-AllInOne-26.11.2-DualKMD-WDDM31-FSR4-Lite-v3.1.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v3.1/BC160-WHQL-AllInOne-26.11.2-DualKMD-WDDM31-FSR4-Lite-v3.1.7z)** — **FSR 4.1.2 Lite edition**
   - Graphical installer **`BC160_Installer.exe`** (RU / EN) with hardware auto-detection, built-in AMD driver clean wipe (`Clean Install`), dynamic live mode toggles, and plain-language signature/anti-cheat audit.
   - Official unmodified Microsoft WHQL kernels (no Radeon.ID, no custom certificates):
     - **WHQL `24.5.1` (`31.0.24033.1003`, WDDM 3.1, `u0403196.inf`)** — primary kernel for Mini-DP (`165 Hz`), AM5 (`7000 / 8000G`), `Ryzen 6000`, Intel, and NVIDIA. Passes Unreal Engine `>= 24.3.1` checks.
     - **WHQL `22.10.3` (`31.0.12029.4013`, WDDM 3.1, `U0385333.inf`)** — auto-selected for AM4 Vega iGPUs (`2200G–5700G`) and **RX 400 / RX 500 Polaris** display GPUs paired with headless BC-160.
   - Signed **Adrenalin `26.11.2`** UMD (DX12 SM 6.8, Vulkan 1.4, OpenGL 4.6) + OpenCL (`amdocl`), Adrenalin `26.11.2`, ReLive, Split-ADL, and Tuning/SPPT. Displays adapter as **`AMD Radeon BC-160`** without modifying INF files.
   - Built-in UEFI Mini-DP/HDMI Audio Unlocker (`PCI 1002:AB38`, Secure Boot ON).
   - Native **FSR 4.1.2 INT8 Lite** (no OptiScaler) + redesigned **`BC160_FSR4_Tray.exe`** with Adrenalin UI, custom global hotkey (default `Ctrl + Alt + F4`), and zero-reboot switching (`4L` Lite / `4F` Full / `AC` Stock AMD for anti-cheat games).
   - **`BC160_Updater.exe`**: GitHub update notifier, 1-click backup/rollback, and diagnostic log uploader.

2. **[BC160-WHQL-AllInOne-26.11.2-DualKMD-WDDM31-v3.1.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v3.1/BC160-WHQL-AllInOne-26.11.2-DualKMD-WDDM31-v3.1.7z)** — **Standard edition (no FSR 4)**
   - Same driver stack, GUI installer, and tools without FSR 4 patches. Best suited for EAC / BattlEye / Vanguard multiplayer.

3. **Additional tools (`v1.4.0`):**
   - [BC160-Audio-Unlocker-v1.1.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/BC160-Audio-Unlocker-v1.1.zip) — standalone UEFI audio unlocker *(already included in the installer)*.
   - [AMD-UMD-Swapper-v1.2.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/AMD-UMD-Swapper-v1.2.zip) — standalone UMD swapper script.
   - [OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/OptiScaler-0.9.5-FSR4-RDNA1-BC160.zip) — OptiScaler for games without native FSR 3.1/4.
   - [BC160-Linux-Unlocker.7z](https://github.com/Ex1ze4456/AMD-BC160-Driver-and-UMD-Swapper/releases/download/v1.4.0/BC160-Linux-Unlocker.7z) — Linux DCN/VCN/Audio unlocker.

### Installation

> [!CAUTION]
> Disconnect from the internet before installing and until reboot is finished, so Windows Update does not overwrite the driver.

1. Extract the archive to an ASCII path (e.g., `C:\BC160_v3`).
2. Run **`BC160_Installer.exe`** (switch language via `RU | EN` in the top bar; console `Install_BC160_WHQL_v3.0.bat` is also included).
3. Click **`INSTALL DRIVER`** — `Clean Install` removes previous AMD display drivers and shader caches automatically (Intel, NVIDIA, and AMD Chipset untouched), then installs WHQL kernel, UMD `26.11.2`, OpenCL, Adrenalin, and Tuning/SPPT.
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
