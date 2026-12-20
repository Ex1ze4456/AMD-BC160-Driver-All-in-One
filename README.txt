AMD BC-160 Native WHQL 26.11.2 All-in-One v4.0.8 — by @Ex1zeQuat
===============================================================================

ЧТО ВНУТРИ:
  1. Нативное официальное ядро Microsoft WHQL 26.11.2 (32.0.21045.29003, WDDM 3.2):
     - Единый драйвер для BC-160 с распаянным Mini-DP (DP 1.4, до 4K@120 Гц / 8K@60 Гц DSC, KMD_EnableDceVmSupport=1),
       систем на AM5 (Ryzen 7000 164E / Ryzen 9000 13C0 / Rembrandt 1681 / Mendocino 1506) и связок с Intel / NVIDIA.
     - Изолированное имя службы (amduw23g-206089-9b4af6e9) — не конфликтует с другими
       драйверами AMD в системе!
     - Само ядро amdkmdag.sys не модифицируется (подпись Microsoft WHQL Valid, Secure Boot ON).
     - После установки в DriverStore автоматически обновляется таблица amdgcf.dat
       (все ревизии BC-160 7360:C0-C7 + живая REV_XX + пересчёт MetroHash64).
     - Встроен родной стек 26.11.2: DX12 SM 6.8, Vulkan 1.4, OpenGL 4.6, Adrenalin 26.11.2.
  2. Параллельная автодокачка WHQL для второй AMD GPU с Microsoft Update Catalog:
     - Проверяет точный Hardware ID видеокарты до загрузки .cab и выбирает только Display INF
       (без конфликта с Extension amdwddme.inf и ноутбучными OEM-пакетами).
     - Поддерживаются: AM4 Vega (2200G–5700G), RX Vega, RX 400/500 (Polaris),
       R7/R9/HD 7000/A10–A12, AM5 8000G (RDNA 3), RX 7000 и RX 9000 (RDNA 4).
  3. Фиксы современных игр и переключатель FSR 4.1.2 (Lite / Full / Stock AMD для античитов):
     - Встроен 6-байтовый фикс зависаний компилятора DX12 (отключение прохода 0x37 в amdxc64.dll)
       для Unreal Engine 5 / Phantom Blade Zero / CONTROL Resonant (в режиме Stock остаётся 100% WHQL-подпись).
     - Авто-фикс Resident Evil Requiem (RE9): настройка DX12-барьеров в config.ini и восстановление sl.interposer.dll.
     - В папке Tools\GameFixes\ лежат отдельные утилиты в 1 клик (DX12 Hang Fix, RE9 Fix, 2nd AMD GPU Fix).
  4. Анлокер звука по Mini-DP/HDMI (Tools\BC160-Audio-Unlocker, PCI 1002:AB38, Secure Boot ON).
  5. Пропатченный MorePowerTool для BC-160 (Tools\MorePowerTool\MorePowerTool_BC160.exe) —
     ставится автоматически с ярлыками на Рабочем столе и в меню Пуск.
  6. Центр управления и обновлений (BC160_Updater.exe) + вкладка «СОВМЕСТИМОСТЬ» + пункт ПКМ на Рабочем столе.

КАК УСТАНОВИТЬ:
  1. Запустите BC160_Installer.exe (или Install_BC160_WHQL_v4.0.bat) от имени администратора.
  2. Выберите параметры и нажмите «УСТАНОВИТЬ ДРАЙВЕР».
  3. Перезагрузите ПК.
