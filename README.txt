AMD BC-160 Driver All-in-One v4.2.8 (WHQL 26.12.1) — by @Ex1zeQuat
====================================================================

УСТАНОВКА / INSTALL:
  1. Запустите BC160_Installer.exe от имени администратора.
  2. Нажмите «УСТАНОВИТЬ ДРАЙВЕР» (язык меняется во вкладке «НАСТРОЙКИ»).
  3. Перезагрузите ПК.

СОСТАВ / INCLUDED:
  - AMD Adrenalin 26.12.1 WHQL (32.0.21045.35002, WDDM 3.2) для AMD BC-160.
  - Обновлённый интерфейс AMD BC-160 Software (BC160_Updater.exe): разгруженная шапка (5 вкладок — Проверка ПК, Бэкапы и Аудит перенесены внутрь «ИНСТРУМЕНТЫ»), свободное изменение размера окна за любые края/углы и разворачивание на весь экран (кнопка в шапке / двойной клик / F11) с полностью адаптивной вёрсткой всех вкладок.
  - Фикс зависаний Intel UHD / Hybrid Mode (Win11 26H2+ / DX11 & DX12): KMD_BackingStoreMgrEnabled=0 на ключе адаптера и службе amduw23g-206915-0f6fb46c + отключение power/clock gating и preemption движка копирования SDMA (DisableDrmdmaPowerGating, DisableDrmdmaMGCG, DisableSdmaMGCG, DisableSdmaMGLS, KMD_EnableContextBasedPowerManagement=0, KMD_EnableSDMAPreemption=0, KMD_EnableSdmaRefetchPageBugWA=1) против дедлоков NodeOrdinal=1 и NtGdiDdDDIDestroyAllocation2.
  - Экспериментальный BC160-SoftRT v0.9.1 (Layer v0.9.3 — эмуляция трассировки лучей на RDNA 1 / Navi 12): встроенная подвкладка «ИНСТРУМЕНТЫ → SOFTRT (БЕТА)» с авто-определением и авто-включением для DOOM: The Dark Ages и Indiana Jones and the Great Circle (per-game, античиты блокируются); для остальных игр — экспериментально по выбору пользователя (Vulkan / DX12 через VKD3D-Proton, прекомпиляция шейдеров, тест Cornell Box).
  - Профиль андервольта SPPT 1570 МГц / 850 мВ (bc160_undervolt_sppt.bin): добавлен в установщик (Stock / UV / OC) и в AMD BC-160 Software («Инструменты → Утилиты» — переключение Stock / Undervolt / OC / VBIOS в 1 клик с сохранением в C:\AMD_UMD_Custom\SPPT\).
  - Улучшенная ИИ-техподдержка («ПОДДЕРЖКА»): точный бинарный парсер таблицы SPPT Navi 10/12 (показывает реальные частоты Core/HBM2/SoC, напряжения, PPT/TDC и статус OC/UV/Custom), расширенная телеметрия ПК (CPU, RAM, матплата/BIOS, диски, pagefile, разрешение/Hz) и прямой доступ к живому репозиторию GitHub (update_manifest.json, релизы, коммиты, открытые issues).
  - Встроенная вкладка «ПОДДЕРЖКА» (все 11 языков): интерактивный ИИ-помощник с диагностикой ПК/логов/реестра, окном «Приватность / Код», безопасными фиксами по подтверждению и авто-передачей багов драйвера разработчику.
  - Фикс чёрного экрана в простое на Mini-DP (PP_GfxOffControl=0) + Win11 Hybrid Anti-Freeze (CASO/Displayable/KMD_MPO/IFlip/HwFlipQueue + SwapEffectUpgradeEnable=0 + HAGS=OFF + MPO Win11 24H2/25H2/26H2).
  - Производительность: MSI-Mode (MSISupported=1), Shader Cache Always On (UMD\ShaderCache=32 00), проверка ReBAR / Large Memory Range (8 ГБ BAR0) и авто-разблокировка прав реестра.
  - Автодокачка WHQL-драйвера с Microsoft Catalog для второй GPU/встройки AMD.
  - Авто-FSR 4.1.2: быстрый режим Navi 12 + переключение на стоковые Lite / Full (без трея, пропускает античиты и OptiScaler, WHQL не трогается).
  - Нативные функции Adrenalin: статус FSR 4 и метрика задержки System Lag / Anti-Lag 2 (Alt+Shift+L).
  - Утилиты: анлокер звука Mini-DP (Tools\BC160-Audio-Unlocker), MorePowerTool (Tools\MorePowerTool) и A/B тестер Hybrid SDMA (Tools\BC160_Hybrid_SDMA_AB_Test.bat).
