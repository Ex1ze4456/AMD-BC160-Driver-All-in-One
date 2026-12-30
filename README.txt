AMD BC-160 Driver All-in-One v4.2.6 (WHQL 26.12.1) — by @Ex1zeQuat
====================================================================

УСТАНОВКА / INSTALL:
  1. Запустите BC160_Installer.exe от имени администратора.
  2. Нажмите «УСТАНОВИТЬ ДРАЙВЕР» (язык меняется во вкладке «НАСТРОЙКИ»).
  3. Перезагрузите ПК.

СОСТАВ / INCLUDED:
  - AMD Adrenalin 26.12.1 WHQL (32.0.21045.35002, WDDM 3.2) для AMD BC-160.
  - Встроенная вкладка «ПОДДЕРЖКА» в AMD BC-160 Software (BC160_Updater.exe): интерактивный ИИ-помощник с автоматической диагностикой ПК/логов/реестра, историей чатов, безопасными фиксами по подтверждению и авто-передачей подтверждённых багов драйвера разработчику в Telegram.
  - Фикс чёрного экрана в простое на Mini-DP (PP_GfxOffControl=0 для всех режимов) + фикс зависаний игр на Windows 11 Hybrid (CASO/Displayable/KMD_MPO/IFlip/HwFlipQueue + SwapEffectUpgradeEnable=0 + HAGS=OFF + MPO Win11 24H2/25H2).
  - Оптимизация производительности: MSI-Mode (MSISupported=1), кэш шейдеров Always On (UMD\ShaderCache=32 00), точная проверка ReBAR / Large Memory Range (8 ГБ BAR0) через cfgmgr32.dll и авто-разблокировка прав реестра (фикс белого экрана / SPPT).
  - Автодокачка WHQL-драйвера с Microsoft Catalog для второй GPU/встройки AMD.
  - Авто-FSR 4.1.2: быстрый режим Navi 12 + переключение на стоковые Lite / Full (без трея, пропускает античиты и OptiScaler, WHQL не трогается).
  - Нативные функции Adrenalin: переключатель/метрика FSR 4 и метрика задержки System Lag / Anti-Lag 2 (Alt+Shift+L).
  - Анлокер звука Mini-DP (Tools\BC160-Audio-Unlocker) и MorePowerTool (Tools\MorePowerTool).
  - AMD BC-160 Software (BC160_Updater.exe) — обновления, поддержка, бэкапы, аудит, 11 языков.
