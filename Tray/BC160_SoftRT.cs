// BC160_SoftRT.cs — Experimental Software Ray Tracing (BC160-SoftRT v0.9.1 / Layer v0.9.3)
// Auto-detects mandatory-RT titles (DOOM: The Dark Ages, Indiana Jones and the Great Circle)
// and enables SoftRT per-game automatically (skipping anti-cheat titles).
// All other discovered or user-added games remain strictly opt-in experimental.
// C# 5 compatible (.NET Framework 4.0+ csc.exe).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace BC160Updater
{
    internal enum SoftRtApiMode
    {
        Auto = 0,
        VulkanOnly = 1,
        Dx12ViaVkd3d = 2
    }

    internal sealed class SoftRtAutoProfile
    {
        public string Id;
        public string DisplayName;
        public string[] ExeNames;
        public string[] SteamAppIds;
        public string[] FolderKeywords;
        public SoftRtApiMode PreferredApi;
    }

    internal sealed class SoftRtGameEntry
    {
        public string Name = "";
        public string RootDir = "";
        public string ExePath = "";
        public string ExeDir = "";
        public string Source = "";       // Steam, Epic, GOG, Xbox, Folder, Manual
        public string ProfileId = "";    // non-empty for mandatory-RT auto-enabled games
        public bool IsMandatoryRt = false;
        public bool IsAntiCheat = false;
        public string AntiCheatName = "";
        public SoftRtApiMode ApiMode = SoftRtApiMode.VulkanOnly;
        public string ApiReason = "";
        public bool IsInstalled = false;
        public string Status = "Off";    // AutoOn | Enabled | Off | SkippedAC | DisabledByUser
        public string InstalledMode = ""; // VULKAN | DX12
        public bool IsManual = false;
    }

    internal sealed class SoftRtState
    {
        public int QualityMode = 1;       // 0=UltraFast, 1=Balanced, 2=Exact
        public int MaxSteps = 48;
        public double CoarseDistance = 12.0;
        public bool EnableCache = true;
        public bool EnableLog = true;
        public List<string> ManualExePaths = new List<string>();
        public List<string> DisabledAutoDirs = new List<string>();
    }

    internal static class SoftRtLoc
    {
        public static string T(string key)
        {
            string l = (BC160I18n.Loc.Current ?? "en").ToLowerInvariant();
            bool ru = (l == "ru" || l == "uk");
            switch (key)
            {
                case "subtab":
                    if (l == "ru") return "SOFTRT (БЕТА)";
                    if (l == "uk") return "SOFTRT (БЕТА)";
                    if (l == "zh") return "SOFTRT (测试)";
                    if (l == "ja") return "SOFTRT (BETA)";
                    if (l == "ko") return "SOFTRT (베타)";
                    return "SOFTRT (BETA)";
                case "title":
                    return ru ? "SoftRT — Эмуляция трассировки лучей (RDNA 1 / Navi 12)"
                              : "SoftRT — Software Ray Tracing Emulation (RDNA 1 / Navi 12)";
                case "badge":
                    return ru ? "ЭКСПЕРИМЕНТАЛЬНО" : "EXPERIMENTAL";
                case "desc":
                    return ru
                        ? "DOOM: The Dark Ages и Indiana Jones and the Great Circle определяются и включаются автоматически (per-game). Остальные игры — экспериментально по вашему выбору. Игры с античитами всегда пропускаются."
                        : "DOOM: The Dark Ages and Indiana Jones and the Great Circle are auto-detected and enabled per-game. All other games are strictly experimental opt-in. Anti-cheat titles are always skipped.";
                case "quality":
                    return ru ? "Качество:" : "Quality:";
                case "global_layer":
                    return ru ? "Глобальный слой Vulkan (HKCU)" : "Global Vulkan Layer (HKCU)";
                case "global_warn":
                    return ru
                        ? "Включайте глобальный слой только для прямого запуска из Steam/Xbox. Отключайте перед онлайн-играми с античитами! Без него запускайте через «Запустить с SoftRT»."
                        : "Enable the global layer only for direct Steam/Xbox launch. Turn OFF before online anti-cheat games! Otherwise use 'Launch w/ SoftRT'.";
                case "btn_scan":
                    return ru ? "СКАНИРОВАТЬ И АВТО-ВКЛ" : "SCAN & AUTO-ENABLE";
                case "btn_add":
                    return ru ? "ДОБАВИТЬ ИГРУ..." : "ADD GAME...";
                case "btn_toggle":
                    return ru ? "ВКЛ / ВЫКЛ" : "ENABLE / DISABLE";
                case "btn_launch":
                    return ru ? "ЗАПУСТИТЬ С SOFTRT" : "LAUNCH W/ SOFTRT";
                case "btn_precompile":
                    return ru ? "ПРЕКОМПИЛЯЦИЯ" : "PRECOMPILE";
                case "btn_test":
                    return ru ? "ТЕСТ CORNELL BOX" : "CORNELL BOX TEST";
                case "col_name":
                    return ru ? "Игра" : "Game";
                case "col_type":
                    return ru ? "Тип" : "Type";
                case "col_api":
                    return "API";
                case "col_status":
                    return ru ? "Статус" : "Status";
                case "col_path":
                    return ru ? "Путь" : "Path";
                case "type_auto":
                    return ru ? "АВТО (обяз. RT)" : "AUTO (req. RT)";
                case "type_exp":
                    return ru ? "Эксперим. (выбор)" : "Exp. (opt-in)";
                case "type_ac":
                    return ru ? "Античит (блок)" : "Anti-Cheat";
                case "st_auto_on":
                    return ru ? "АВТО-ВКЛ" : "AUTO ON";
                case "st_on":
                    return ru ? "ВКЛ" : "ON";
                case "st_off":
                    return ru ? "ВЫКЛ" : "OFF";
                case "st_disabled_user":
                    return ru ? "Откл. вручную" : "Disabled";
                case "st_ac":
                    return ru ? "Пропущено" : "Skipped";
                case "toast_auto_title":
                    return ru ? "SoftRT (Экспериментально)" : "SoftRT (Experimental)";
                case "toast_auto_msg":
                    return ru
                        ? "Автоматически включена эмуляция RT для: "
                        : "Auto-enabled SoftRT emulation for: ";
                case "missing_payload":
                    return ru
                        ? "Файлы Data\\SoftRT не найдены в пакете драйвера."
                        : "Data\\SoftRT payload not found in driver package.";
                case "no_selection":
                    return ru ? "Выберите игру в списке." : "Select a game from the list.";
                case "ac_blocked":
                    return ru ? "Игра защищена античитом — SoftRT заблокирован для безопасности аккаунта." : "Game has anti-cheat — SoftRT is blocked for account safety.";
                default:
                    return key;
            }
        }
    }

    internal static class SoftRtManager
    {
        private const string ImplicitLayersKey = @"SOFTWARE\Khronos\Vulkan\ImplicitLayers";
        private const string ManifestFileName = "bc160_softrt_installed.txt";
        private const string BackupSuffix = ".bc160_softrt_bak";

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessageTimeout(
            IntPtr hWnd, uint msg, UIntPtr wParam, string lParam,
            uint fuFlags, uint uTimeout, out UIntPtr lpdwResult);

        private static readonly string[] AntiCheatMarkers = {
            "easyanticheat", "easyanticheat_eos", "start_protected_game.exe", "eac_launcher",
            "battleye", "beclient", "beservice",
            "eaanticheat", "vgk.sys", "vgc.exe", "riotclient", "valorant",
            "anticheatexpert", "ace-base", "ace-guard", "sguard",
            "gameguard", "nprotect", "xigncode", "wellbia", "blackcipher",
            "nexongamesecurity", "equ8", "denuvoanticheat", "faceit", "hoyokprotect"
        };

        private static readonly string[] AntiCheatFolderNames = {
            "easyanticheat", "easyanticheat_eos", "battleye", "eaanticheat",
            "vanguard", "anticheatexpert", "gameguard", "xigncode", "nprotect", "faceit"
        };

        public static readonly SoftRtAutoProfile[] MandatoryProfiles = new[]
        {
            new SoftRtAutoProfile
            {
                Id = "doom_dark_ages",
                DisplayName = "DOOM: The Dark Ages",
                ExeNames = new[] { "DOOMTheDarkAges.exe", "doom_the_dark_ages.exe" },
                SteamAppIds = new[] { "3017860" },
                FolderKeywords = new[] { "doomthedarkages", "doom the dark ages", "doom - the dark ages", "doom_the_dark_ages" },
                PreferredApi = SoftRtApiMode.VulkanOnly
            },
            new SoftRtAutoProfile
            {
                Id = "indiana_jones_tgc",
                DisplayName = "Indiana Jones and the Great Circle",
                ExeNames = new[] { "TheGreatCircle.exe", "IndianaJonesAndTheGreatCircle.exe" },
                SteamAppIds = new[] { "2677660" },
                FolderKeywords = new[] { "thegreatcircle", "indiana jones", "the great circle", "indianajones" },
                PreferredApi = SoftRtApiMode.VulkanOnly
            }
        };

        private static string StateFilePath
        {
            get
            {
                if (Directory.Exists(Engine.CustomRoot))
                    return Path.Combine(Engine.CustomRoot, "softrt_state.json");
                string local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BC160_SoftRT");
                return Path.Combine(local, "softrt_state.json");
            }
        }

        public static string LocalRuntimeDir
        {
            get
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return Path.Combine(local, @"BC160_SoftRT\runtime");
            }
        }

        public static string ResolveSoftRtDir(string installDir)
        {
            string[] candidates = {
                string.IsNullOrEmpty(installDir) ? "" : Path.Combine(installDir, @"Data\SoftRT"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"Data\SoftRT"),
                Path.Combine(Engine.CustomRoot, "SoftRT")
            };
            foreach (string c in candidates)
            {
                if (!string.IsNullOrEmpty(c)
                    && File.Exists(Path.Combine(c, "VkLayer_BC160_SoftRT.dll"))
                    && File.Exists(Path.Combine(c, "VkLayer_BC160_SoftRT.json")))
                    return c;
            }
            return null;
        }

        public static string ResolveVkd3dDir(string installDir)
        {
            string[] candidates = {
                string.IsNullOrEmpty(installDir) ? "" : Path.Combine(installDir, @"Data\VKD3D"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"Data\VKD3D"),
                Path.Combine(Engine.CustomRoot, "VKD3D")
            };
            foreach (string c in candidates)
            {
                if (!string.IsNullOrEmpty(c)
                    && File.Exists(Path.Combine(c, "d3d12.dll"))
                    && File.Exists(Path.Combine(c, "d3d12core.dll"))
                    && File.Exists(Path.Combine(c, "dxgi.dll")))
                    return c;
            }
            return null;
        }

        public static bool HasPayload(string installDir)
        {
            return ResolveSoftRtDir(installDir) != null;
        }

        public static SoftRtState LoadState()
        {
            try
            {
                string p = StateFilePath;
                if (!File.Exists(p))
                {
                    string alt = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"BC160_SoftRT\softrt_state.json");
                    if (File.Exists(alt)) p = alt;
                }
                if (File.Exists(p))
                {
                    var js = new JavaScriptSerializer();
                    var st = js.Deserialize<SoftRtState>(File.ReadAllText(p, Encoding.UTF8));
                    if (st != null)
                    {
                        if (st.ManualExePaths == null) st.ManualExePaths = new List<string>();
                        if (st.DisabledAutoDirs == null) st.DisabledAutoDirs = new List<string>();
                        st.QualityMode = Math.Max(0, Math.Min(2, st.QualityMode));
                        st.MaxSteps = Math.Max(8, Math.Min(256, st.MaxSteps));
                        if (st.CoarseDistance < 0.5) st.CoarseDistance = 12.0;
                        return st;
                    }
                }
            }
            catch { }
            return new SoftRtState();
        }

        public static void SaveState(SoftRtState st)
        {
            try
            {
                string p = StateFilePath;
                Directory.CreateDirectory(Path.GetDirectoryName(p));
                var js = new JavaScriptSerializer();
                File.WriteAllText(p, js.Serialize(st), new UTF8Encoding(false));
            }
            catch { }
        }

        public static bool IsGlobalLayerEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(ImplicitLayersKey, false))
                {
                    if (key == null) return false;
                    foreach (string name in key.GetValueNames())
                    {
                        if (name.IndexOf("VkLayer_BC160_SoftRT.json", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            object v = key.GetValue(name);
                            if (v is int && (int)v == 0 && File.Exists(name)) return true;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        public static void SetGlobalLayerEnabled(bool enable, string installDir, SoftRtState cfg, Action<string> log)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(ImplicitLayersKey))
            {
                if (key == null) throw new InvalidOperationException("Cannot open HKCU\\" + ImplicitLayersKey);
                foreach (string name in key.GetValueNames().ToList())
                {
                    if (name.IndexOf("VkLayer_BC160_SoftRT.json", StringComparison.OrdinalIgnoreCase) >= 0)
                        key.DeleteValue(name, false);
                }
                if (enable)
                {
                    string jsonPath = SyncLocalRuntime(installDir, cfg, log);
                    key.SetValue(jsonPath, 0, RegistryValueKind.DWord);
                    if (log != null) log("[OK] Global Vulkan ImplicitLayer enabled (HKCU): " + jsonPath);
                }
                else
                {
                    if (log != null) log("[OK] Global Vulkan ImplicitLayer disabled (HKCU).");
                }
            }
        }

        public static string SyncLocalRuntime(string installDir, SoftRtState cfg, Action<string> log)
        {
            string srcDir = ResolveSoftRtDir(installDir);
            if (srcDir == null) throw new FileNotFoundException(SoftRtLoc.T("missing_payload"));

            Directory.CreateDirectory(LocalRuntimeDir);
            CopyChecked(Path.Combine(srcDir, "VkLayer_BC160_SoftRT.dll"), Path.Combine(LocalRuntimeDir, "VkLayer_BC160_SoftRT.dll"));
            string jsonDst = Path.Combine(LocalRuntimeDir, "VkLayer_BC160_SoftRT.json");
            CopyChecked(Path.Combine(srcDir, "VkLayer_BC160_SoftRT.json"), jsonDst);

            string pre = Path.Combine(srcDir, "SoftRT_Precompile.exe");
            if (File.Exists(pre))
                CopyChecked(pre, Path.Combine(LocalRuntimeDir, "SoftRT_Precompile.exe"));

            WriteSoftRtIni(Path.Combine(LocalRuntimeDir, "softrt.ini"), cfg ?? LoadState());
            if (log != null) log("[OK] Runtime synced: " + LocalRuntimeDir);
            return jsonDst;
        }

        public static void WriteSoftRtIni(string iniPath, SoftRtState cfg)
        {
            if (cfg == null) cfg = new SoftRtState();
            var sb = new StringBuilder();
            sb.AppendLine("; BC160-SoftRT v0.9.1 (Layer v0.9.3) — managed by AMD BC-160 Software");
            sb.AppendLine("[SoftRT]");
            sb.AppendLine("QualityMode=" + cfg.QualityMode);
            sb.AppendLine("MaxSteps=" + cfg.MaxSteps);
            sb.AppendLine("CoarseDistance=" + cfg.CoarseDistance.ToString("0.0", CultureInfo.InvariantCulture));
            sb.AppendLine("EnableCache=" + (cfg.EnableCache ? "1" : "0"));
            sb.AppendLine("EnableLog=" + (cfg.EnableLog ? "1" : "0"));
            sb.AppendLine("EnableRtPipeline=1");
            File.WriteAllText(iniPath, sb.ToString(), new UTF8Encoding(false));
        }

        // =====================================================================
        // Game Library Discovery & Mandatory-RT Auto-Enable
        // =====================================================================
        private sealed class DiscoveredRoot
        {
            public string Name;
            public string RootDir;
            public string Source;
            public string AppId;
        }

        public static List<SoftRtGameEntry> ScanGamesAndAutoEnable(
            string installDir,
            bool autoEnableMandatory,
            Action<string> log,
            out List<string> newlyAutoEnabled)
        {
            newlyAutoEnabled = new List<string>();
            SoftRtState st = LoadState();
            bool hasPayload = HasPayload(installDir);

            var roots = new List<DiscoveredRoot>();
            var seenDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            Action<string, string, string, string> addRoot = (name, dir, source, appId) =>
            {
                if (string.IsNullOrWhiteSpace(dir)) return;
                string norm;
                try { norm = Path.GetFullPath(dir).TrimEnd('\\'); } catch { return; }
                if (!Directory.Exists(norm)) return;
                if (seenDirs.Contains(norm)) return;
                seenDirs.Add(norm);
                roots.Add(new DiscoveredRoot
                {
                    Name = string.IsNullOrWhiteSpace(name) ? Path.GetFileName(norm) : name.Trim(),
                    RootDir = norm,
                    Source = source,
                    AppId = appId ?? ""
                });
            };

            DiscoverSteamGames(addRoot);
            DiscoverEpicGames(addRoot);
            DiscoverGogGames(addRoot);
            DiscoverCommonGameDirs(addRoot);

            var entries = new List<SoftRtGameEntry>();
            var seenExes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var r in roots)
            {
                SoftRtAutoProfile profile = MatchMandatoryProfile(r.Name, r.RootDir, r.AppId);
                string exe = FindBestExe(r.RootDir, profile);
                if (string.IsNullOrEmpty(exe)) continue;
                if (seenExes.Contains(exe)) continue;
                seenExes.Add(exe);

                if (profile == null)
                    profile = MatchMandatoryProfile(Path.GetFileNameWithoutExtension(exe), exe, r.AppId);

                entries.Add(BuildEntryFromExe(r.Name, r.RootDir, exe, r.Source, profile, false, st));
            }

            foreach (string manualExe in st.ManualExePaths.ToList())
            {
                if (string.IsNullOrWhiteSpace(manualExe) || !File.Exists(manualExe)) continue;
                string full;
                try { full = Path.GetFullPath(manualExe); } catch { continue; }
                if (seenExes.Contains(full)) continue;
                seenExes.Add(full);
                string dir = Path.GetDirectoryName(full);
                SoftRtAutoProfile prof = MatchMandatoryProfile(Path.GetFileNameWithoutExtension(full), full, "");
                entries.Add(BuildEntryFromExe(Path.GetFileNameWithoutExtension(full), dir, full, "Manual", prof, true, st));
            }

            // Auto-enable mandatory-RT games (DOOM: The Dark Ages, Indiana Jones and the Great Circle)
            if (autoEnableMandatory && hasPayload)
            {
                foreach (var g in entries)
                {
                    if (!g.IsMandatoryRt || g.IsAntiCheat || g.IsInstalled) continue;
                    bool disabledByUser = st.DisabledAutoDirs.Any(d => string.Equals(d, g.ExeDir, StringComparison.OrdinalIgnoreCase));
                    if (disabledByUser) continue;

                    try
                    {
                        InstallToGame(g, installDir, st, log);
                        g.IsInstalled = true;
                        g.Status = "AutoOn";
                        g.InstalledMode = (g.ApiMode == SoftRtApiMode.Dx12ViaVkd3d) ? "DX12" : "VULKAN";
                        newlyAutoEnabled.Add(g.Name);
                        if (log != null) log("[AUTO-ON] SoftRT enabled for mandatory-RT title: " + g.Name);
                    }
                    catch (Exception ex)
                    {
                        if (log != null) log("[WARN] Auto-enable failed for " + g.Name + ": " + ex.Message);
                    }
                }
            }

            // Sort: Mandatory RT first, then Installed, then Anti-Cheat last, then Name
            entries.Sort((a, b) =>
            {
                int c = b.IsMandatoryRt.CompareTo(a.IsMandatoryRt);
                if (c != 0) return c;
                c = b.IsInstalled.CompareTo(a.IsInstalled);
                if (c != 0) return c;
                c = a.IsAntiCheat.CompareTo(b.IsAntiCheat);
                if (c != 0) return c;
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });

            if (log != null)
            {
                int autoCnt = entries.Count(e => e.IsMandatoryRt);
                int onCnt = entries.Count(e => e.IsInstalled);
                int acCnt = entries.Count(e => e.IsAntiCheat);
                log(string.Format("[SCAN] Found {0} games | Mandatory RT={1} | SoftRT Active={2} | Anti-Cheat Skipped={3}",
                    entries.Count, autoCnt, onCnt, acCnt));
            }
            return entries;
        }

        public static List<string> QuickAutoEnableMandatoryOnly(string installDir, Action<string> log)
        {
            var newly = new List<string>();
            if (!HasPayload(installDir)) return newly;

            SoftRtState st = LoadState();
            var roots = new List<DiscoveredRoot>();
            var seenDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Action<string, string, string, string> addRoot = (name, dir, source, appId) =>
            {
                if (string.IsNullOrWhiteSpace(dir)) return;
                string norm;
                try { norm = Path.GetFullPath(dir).TrimEnd('\\'); } catch { return; }
                if (!Directory.Exists(norm) || seenDirs.Contains(norm)) return;
                seenDirs.Add(norm);
                roots.Add(new DiscoveredRoot { Name = name ?? "", RootDir = norm, Source = source, AppId = appId ?? "" });
            };

            DiscoverSteamGames(addRoot);
            DiscoverEpicGames(addRoot);
            DiscoverGogGames(addRoot);
            DiscoverCommonGameDirs(addRoot);

            foreach (var r in roots)
            {
                SoftRtAutoProfile prof = MatchMandatoryProfile(r.Name, r.RootDir, r.AppId);
                if (prof == null) continue;
                string exe = FindBestExe(r.RootDir, prof);
                if (string.IsNullOrEmpty(exe)) continue;
                var entry = BuildEntryFromExe(prof.DisplayName, r.RootDir, exe, r.Source, prof, false, st);
                if (entry.IsAntiCheat || entry.IsInstalled) continue;
                if (st.DisabledAutoDirs.Any(d => string.Equals(d, entry.ExeDir, StringComparison.OrdinalIgnoreCase))) continue;

                try
                {
                    InstallToGame(entry, installDir, st, log);
                    newly.Add(prof.DisplayName);
                }
                catch { }
            }
            return newly;
        }

        private static SoftRtGameEntry BuildEntryFromExe(
            string displayName, string rootDir, string exePath, string source,
            SoftRtAutoProfile profile, bool isManual, SoftRtState st)
        {
            string exeDir = Path.GetDirectoryName(exePath);
            string acHit = DetectAntiCheat(rootDir);
            if (string.IsNullOrEmpty(acHit) && !string.Equals(rootDir, exeDir, StringComparison.OrdinalIgnoreCase))
                acHit = DetectAntiCheat(exeDir);

            string apiReason;
            SoftRtApiMode api = DetectExeApi(exePath, exeDir, profile, out apiReason);

            string manifestPath = Path.Combine(exeDir, ManifestFileName);
            bool installed = File.Exists(manifestPath);
            string instMode = "";
            if (installed)
            {
                try
                {
                    foreach (string line in File.ReadAllLines(manifestPath))
                    {
                        if (line.StartsWith("MODE=", StringComparison.OrdinalIgnoreCase))
                            instMode = line.Substring(5).Trim().ToUpperInvariant();
                    }
                }
                catch { }
            }

            bool disabledByUser = st.DisabledAutoDirs.Any(d => string.Equals(d, exeDir, StringComparison.OrdinalIgnoreCase));
            string status;
            if (!string.IsNullOrEmpty(acHit)) status = "SkippedAC";
            else if (installed && profile != null) status = "AutoOn";
            else if (installed) status = "Enabled";
            else if (profile != null && disabledByUser) status = "DisabledByUser";
            else status = "Off";

            return new SoftRtGameEntry
            {
                Name = profile != null ? profile.DisplayName : displayName,
                RootDir = rootDir,
                ExePath = exePath,
                ExeDir = exeDir,
                Source = source,
                ProfileId = profile != null ? profile.Id : "",
                IsMandatoryRt = (profile != null),
                IsAntiCheat = !string.IsNullOrEmpty(acHit),
                AntiCheatName = acHit ?? "",
                ApiMode = api,
                ApiReason = apiReason,
                IsInstalled = installed,
                InstalledMode = instMode,
                Status = status,
                IsManual = isManual
            };
        }

        private static SoftRtAutoProfile MatchMandatoryProfile(string name, string path, string steamAppId)
        {
            string nl = (name ?? "").ToLowerInvariant();
            string pl = (path ?? "").ToLowerInvariant();
            foreach (var p in MandatoryProfiles)
            {
                if (!string.IsNullOrEmpty(steamAppId) && p.SteamAppIds.Any(id => id == steamAppId))
                    return p;
                foreach (var ex in p.ExeNames)
                {
                    if (pl.EndsWith("\\" + ex.ToLowerInvariant()) || nl == Path.GetFileNameWithoutExtension(ex).ToLowerInvariant())
                        return p;
                }
                foreach (var kw in p.FolderKeywords)
                {
                    if (nl.Contains(kw) || pl.Contains(kw))
                        return p;
                }
            }
            return null;
        }

        private static void DiscoverSteamGames(Action<string, string, string, string> addRoot)
        {
            var libs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (var rk = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam", false))
                {
                    if (rk != null)
                    {
                        string sp = rk.GetValue("SteamPath") as string;
                        if (!string.IsNullOrEmpty(sp)) libs.Add(sp.Replace('/', '\\'));
                    }
                }
            }
            catch { }

            foreach (string def in new[] { @"C:\Program Files (x86)\Steam", @"C:\Steam", @"D:\Steam", @"D:\SteamLibrary", @"E:\SteamLibrary" })
                if (Directory.Exists(def)) libs.Add(def);

            // Parse libraryfolders.vdf from discovered Steam roots
            foreach (string lib in libs.ToList())
            {
                string vdf = Path.Combine(lib, @"steamapps\libraryfolders.vdf");
                if (!File.Exists(vdf)) continue;
                try
                {
                    string text = File.ReadAllText(vdf, Encoding.UTF8);
                    foreach (Match m in Regex.Matches(text, "\"path\"\\s*\"([^\"]+)\""))
                    {
                        string lp = m.Groups[1].Value.Replace("\\\\", "\\");
                        if (Directory.Exists(lp)) libs.Add(lp);
                    }
                }
                catch { }
            }

            foreach (string lib in libs)
            {
                string sa = Path.Combine(lib, "steamapps");
                if (!Directory.Exists(sa)) continue;
                string common = Path.Combine(sa, "common");

                try
                {
                    foreach (string acf in Directory.GetFiles(sa, "appmanifest_*.acf"))
                    {
                        try
                        {
                            string txt = File.ReadAllText(acf, Encoding.UTF8);
                            Match mId = Regex.Match(txt, "\"appid\"\\s*\"(\\d+)\"");
                            Match mName = Regex.Match(txt, "\"name\"\\s*\"([^\"]+)\"");
                            Match mDir = Regex.Match(txt, "\"installdir\"\\s*\"([^\"]+)\"");
                            if (mDir.Success)
                            {
                                string gDir = Path.Combine(common, mDir.Groups[1].Value);
                                string gName = mName.Success ? mName.Groups[1].Value : mDir.Groups[1].Value;
                                string appId = mId.Success ? mId.Groups[1].Value : "";
                                if (gName.IndexOf("Steamworks Common", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                                if (gName.IndexOf("Proton", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                                addRoot(gName, gDir, "Steam", appId);
                            }
                        }
                        catch { }
                    }
                }
                catch { }

                if (Directory.Exists(common))
                {
                    try
                    {
                        foreach (string d in Directory.GetDirectories(common))
                        {
                            string dn = Path.GetFileName(d);
                            if (dn.IndexOf("Steamworks", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                            addRoot(dn, d, "Steam", "");
                        }
                    }
                    catch { }
                }
            }
        }

        private static void DiscoverEpicGames(Action<string, string, string, string> addRoot)
        {
            string dir = @"C:\ProgramData\Epic\EpicGamesLauncher\Data\Manifests";
            if (!Directory.Exists(dir)) return;
            var js = new JavaScriptSerializer();
            try
            {
                foreach (string f in Directory.GetFiles(dir, "*.item"))
                {
                    try
                    {
                        var dict = js.Deserialize<Dictionary<string, object>>(File.ReadAllText(f, Encoding.UTF8));
                        if (dict == null) continue;
                        string loc = dict.ContainsKey("InstallLocation") ? Convert.ToString(dict["InstallLocation"]) : "";
                        string name = dict.ContainsKey("DisplayName") ? Convert.ToString(dict["DisplayName"]) : "";
                        if (!string.IsNullOrEmpty(loc)) addRoot(name, loc, "Epic", "");
                    }
                    catch { }
                }
            }
            catch { }
        }

        private static void DiscoverGogGames(Action<string, string, string, string> addRoot)
        {
            foreach (string regPath in new[] { @"SOFTWARE\WOW6432Node\GOG.com\Games", @"SOFTWARE\GOG.com\Games" })
            {
                try
                {
                    using (var rk = Registry.LocalMachine.OpenSubKey(regPath, false))
                    {
                        if (rk == null) continue;
                        foreach (string sub in rk.GetSubKeyNames())
                        {
                            using (var gk = rk.OpenSubKey(sub, false))
                            {
                                if (gk == null) continue;
                                string p = gk.GetValue("path") as string;
                                string n = gk.GetValue("gameName") as string;
                                if (!string.IsNullOrEmpty(p)) addRoot(n, p, "GOG", "");
                            }
                        }
                    }
                }
                catch { }
            }
        }

        private static void DiscoverCommonGameDirs(Action<string, string, string, string> addRoot)
        {
            try
            {
                foreach (var di in DriveInfo.GetDrives())
                {
                    if (!di.IsReady || di.DriveType != DriveType.Fixed) continue;
                    string r = di.RootDirectory.FullName;
                    foreach (string rel in new[] { "Games", "XboxGames", "Epic Games", "GOG Games", @"Program Files\Epic Games", @"Program Files (x86)\GOG Galaxy\Games" })
                    {
                        string baseDir = Path.Combine(r, rel);
                        if (!Directory.Exists(baseDir)) continue;
                        try
                        {
                            foreach (string sub in Directory.GetDirectories(baseDir))
                            {
                                string dn = Path.GetFileName(sub);
                                if (dn.StartsWith(".") || dn.Equals("DirectX", StringComparison.OrdinalIgnoreCase)) continue;
                                // XboxGames stores game files inside Content\
                                string contentDir = Path.Combine(sub, "Content");
                                if (rel.Equals("XboxGames", StringComparison.OrdinalIgnoreCase) && Directory.Exists(contentDir))
                                    addRoot(dn, contentDir, "Xbox", "");
                                else
                                    addRoot(dn, sub, "Folder", "");
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        public static SoftRtGameEntry AddManualPath(string path, string installDir, Action<string> log)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            string exe = null;
            string root = null;
            if (File.Exists(path) && path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                exe = Path.GetFullPath(path);
                root = Path.GetDirectoryName(exe);
            }
            else if (Directory.Exists(path))
            {
                root = Path.GetFullPath(path).TrimEnd('\\');
                SoftRtAutoProfile prof = MatchMandatoryProfile(Path.GetFileName(root), root, "");
                exe = FindBestExe(root, prof);
            }
            if (string.IsNullOrEmpty(exe) || !File.Exists(exe))
            {
                if (log != null) log("[WARN] No valid game .exe found at: " + path);
                return null;
            }

            SoftRtState st = LoadState();
            if (!st.ManualExePaths.Any(m => string.Equals(m, exe, StringComparison.OrdinalIgnoreCase)))
            {
                st.ManualExePaths.Add(exe);
                SaveState(st);
            }
            SoftRtAutoProfile matched = MatchMandatoryProfile(Path.GetFileNameWithoutExtension(exe), exe, "");
            return BuildEntryFromExe(Path.GetFileNameWithoutExtension(exe), root, exe, "Manual", matched, true, st);
        }

        private static string FindBestExe(string rootFolder, SoftRtAutoProfile profile)
        {
            var exes = new List<string>();
            CollectExes(rootFolder, 0, 3, exes);
            if (exes.Count == 0) return null;

            if (profile != null)
            {
                foreach (string pref in profile.ExeNames)
                {
                    string hit = exes.FirstOrDefault(e => string.Equals(Path.GetFileName(e), pref, StringComparison.OrdinalIgnoreCase));
                    if (hit != null) return hit;
                }
            }

            string best = null;
            int bestScore = int.MinValue;
            long bestSize = 0;
            foreach (string exe in exes)
            {
                string fn = Path.GetFileName(exe);
                if (IsIgnoredExe(fn)) continue;
                long sz = 0;
                try { sz = new FileInfo(exe).Length; } catch { }
                if (sz < 256 * 1024) continue;
                string rel = exe.Length > rootFolder.Length ? exe.Substring(rootFolder.Length).TrimStart('\\') : fn;
                int sc = ScoreCandidate(rel, fn, sz);
                if (sc > bestScore || (sc == bestScore && sz > bestSize))
                {
                    bestScore = sc;
                    bestSize = sz;
                    best = exe;
                }
            }
            return best;
        }

        private static void CollectExes(string dir, int depth, int maxDepth, List<string> outExes)
        {
            if (depth > maxDepth) return;
            try
            {
                foreach (string f in Directory.GetFiles(dir, "*.exe"))
                    outExes.Add(f);
            }
            catch { return; }
            if (depth == maxDepth) return;
            try
            {
                foreach (string sub in Directory.GetDirectories(dir))
                {
                    string dn = Path.GetFileName(sub).ToLowerInvariant();
                    if (dn == "_commonredist" || dn == "redist" || dn == "directx" || dn == "vcredist"
                        || dn == "crashreportclient" || dn == "prerequisites" || dn == "content"
                        || dn == "movies" || dn == "paks" || dn == "base" || dn == "virtualtextures")
                    {
                        // Note: XboxGames content\ is already normalized to rootDir before calling CollectExes
                        continue;
                    }
                    CollectExes(sub, depth + 1, maxDepth, outExes);
                }
            }
            catch { }
        }

        private static bool IsIgnoredExe(string fileName)
        {
            string l = fileName.ToLowerInvariant();
            string[] bad = {
                "unins", "uninstall", "crashreport", "crashhandler", "bugsplat",
                "ue4prereq", "ueprereq", "vc_redist", "dxsetup", "dotnet",
                "easyanticheat", "battleye", "beservice", "setup", "redist",
                "benchmark_uploader", "unitycrashhandler", "createdump",
                "cefprocess", "webhelper", "updater", "activation",
                "q2rtxded", "dedicated", "server.exe", "server-win64",
                "gamelaunchhelper", "crs-handler", "idtechlauncher"
            };
            foreach (string b in bad) if (l.Contains(b)) return true;
            if (l.EndsWith("ded.exe") || l.EndsWith("ded-x86.exe")) return true;
            return false;
        }

        private static int ScoreCandidate(string rel, string name, long size)
        {
            int score = 0;
            string rl = rel.ToLowerInvariant();
            string nl = name.ToLowerInvariant();
            if (nl.Contains("win64-shipping")) score += 120;
            else if (rl.Contains(@"binaries\win64\")) score += 90;
            else if (rl.Contains(@"bin\x64\") || rl.Contains(@"bin\win64\")) score += 75;
            else if (!rel.Contains("\\")) score += 40;
            if (nl.Contains("vulkan") || nl.Contains("vk")) score += 25;
            if (nl.Contains("dx12") || nl.Contains("d3d12")) score += 25;
            if (nl.Contains("launcher") || nl.Contains("config")) score -= 35;
            if (size > 15L * 1024 * 1024) score += 30;
            else if (size > 3L * 1024 * 1024) score += 15;
            return score;
        }

        private static string DetectAntiCheat(string gameRoot)
        {
            if (string.IsNullOrEmpty(gameRoot) || !Directory.Exists(gameRoot)) return null;
            return WalkAntiCheat(gameRoot, 0, 2);
        }

        private static string WalkAntiCheat(string dir, int depth, int maxDepth)
        {
            if (depth > maxDepth) return null;
            try
            {
                foreach (string f in Directory.GetFiles(dir))
                {
                    string fn = Path.GetFileName(f).ToLowerInvariant();
                    foreach (string m in AntiCheatMarkers)
                        if (fn.Contains(m)) return m;
                }
                if (depth < maxDepth)
                {
                    foreach (string sub in Directory.GetDirectories(dir))
                    {
                        string dn = Path.GetFileName(sub).ToLowerInvariant();
                        foreach (string bf in AntiCheatFolderNames)
                            if (dn.Contains(bf)) return dn;
                        if (dn == "paks" || dn == "movies" || dn == "base" || dn == "virtualtextures") continue;
                        string nested = WalkAntiCheat(sub, depth + 1, maxDepth);
                        if (nested != null) return nested;
                    }
                }
            }
            catch { }
            return null;
        }

        // =====================================================================
        // PE Import API Detection
        // =====================================================================
        private static SoftRtApiMode DetectExeApi(string exePath, string exeDir, SoftRtAutoProfile profile, out string reason)
        {
            if (profile != null)
            {
                reason = "Profile: " + profile.DisplayName + " (Vulkan RT)";
                return profile.PreferredApi;
            }
            var imports = ReadPeImportedDlls(exePath);
            bool impVulkan = imports.Any(d => d.Equals("vulkan-1.dll", StringComparison.OrdinalIgnoreCase));
            bool impD3d12 = imports.Any(d => d.Equals("d3d12.dll", StringComparison.OrdinalIgnoreCase)
                                          || d.Equals("d3d12core.dll", StringComparison.OrdinalIgnoreCase));

            if (impVulkan && !impD3d12) { reason = "PE: vulkan-1.dll"; return SoftRtApiMode.VulkanOnly; }
            if (impD3d12 && !impVulkan) { reason = "PE: d3d12.dll (VKD3D-Proton)"; return SoftRtApiMode.Dx12ViaVkd3d; }
            if (impVulkan && impD3d12) { reason = "PE: DX12+Vulkan"; return SoftRtApiMode.Dx12ViaVkd3d; }

            string nl = Path.GetFileName(exePath).ToLowerInvariant();
            if (nl.Contains("vulkan") || nl.Contains("q2rtx") || nl.Contains("doometernal")
                || nl.Contains("doomthedarkages") || nl.Contains("thegreatcircle") || nl.Contains("youngblood"))
            {
                reason = "Known Vulkan title";
                return SoftRtApiMode.VulkanOnly;
            }
            if (File.Exists(Path.Combine(exeDir, "D3D12Core.dll"))
                || File.Exists(Path.Combine(exeDir, @"D3D12\D3D12Core.dll")))
            {
                reason = "D3D12Core.dll present";
                return SoftRtApiMode.Dx12ViaVkd3d;
            }
            reason = "Default DX12 (VKD3D-Proton)";
            return SoftRtApiMode.Dx12ViaVkd3d;
        }

        private static List<string> ReadPeImportedDlls(string exePath)
        {
            var result = new List<string>();
            try
            {
                using (var fs = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var br = new BinaryReader(fs))
                {
                    if (fs.Length < 0x100 || br.ReadUInt16() != 0x5A4D) return result;
                    fs.Seek(0x3C, SeekOrigin.Begin);
                    int peOff = br.ReadInt32();
                    if (peOff < 0 || peOff + 0x100 > fs.Length) return result;
                    fs.Seek(peOff, SeekOrigin.Begin);
                    if (br.ReadUInt32() != 0x00004550) return result;
                    br.ReadUInt16();
                    ushort numSections = br.ReadUInt16();
                    fs.Seek(12, SeekOrigin.Current);
                    ushort optHdrSize = br.ReadUInt16();
                    br.ReadUInt16();
                    long optStart = fs.Position;
                    ushort magic = br.ReadUInt16();
                    bool isPe64 = (magic == 0x20B);
                    if (!isPe64 && magic != 0x10B) return result;
                    long dataDirOff = optStart + (isPe64 ? 112 : 96);
                    fs.Seek(dataDirOff + 8, SeekOrigin.Begin);
                    uint importRva = br.ReadUInt32();
                    uint importSize = br.ReadUInt32();
                    fs.Seek(dataDirOff + 13 * 8, SeekOrigin.Begin);
                    uint delayRva = br.ReadUInt32();

                    fs.Seek(optStart + optHdrSize, SeekOrigin.Begin);
                    var secs = new List<uint[]>();
                    for (int i = 0; i < numSections; i++)
                    {
                        fs.Seek(8, SeekOrigin.Current);
                        uint vSize = br.ReadUInt32();
                        uint vAddr = br.ReadUInt32();
                        uint rawSize = br.ReadUInt32();
                        uint rawPtr = br.ReadUInt32();
                        fs.Seek(16, SeekOrigin.Current);
                        secs.Add(new[] { vAddr, Math.Max(vSize, rawSize), rawPtr, rawSize });
                    }

                    if (importRva != 0 && importSize != 0)
                    {
                        long off = RvaToOffset(importRva, secs);
                        if (off > 0)
                        {
                            for (int i = 0; i < 512; i++)
                            {
                                long descOff = off + i * 20L;
                                if (descOff + 20 > fs.Length) break;
                                fs.Seek(descOff, SeekOrigin.Begin);
                                uint a = br.ReadUInt32(), b = br.ReadUInt32(), c = br.ReadUInt32(), nameRva = br.ReadUInt32(), e = br.ReadUInt32();
                                if (a == 0 && b == 0 && c == 0 && nameRva == 0 && e == 0) break;
                                string dll = ReadAsciiAtRva(fs, nameRva, secs);
                                if (!string.IsNullOrEmpty(dll)) result.Add(dll);
                            }
                        }
                    }
                    if (delayRva != 0)
                    {
                        long off = RvaToOffset(delayRva, secs);
                        if (off > 0)
                        {
                            for (int i = 0; i < 256; i++)
                            {
                                long descOff = off + i * 32L;
                                if (descOff + 32 > fs.Length) break;
                                fs.Seek(descOff, SeekOrigin.Begin);
                                uint attrs = br.ReadUInt32(), nameRva = br.ReadUInt32();
                                if (attrs == 0 && nameRva == 0) break;
                                string dll = ReadAsciiAtRva(fs, nameRva, secs);
                                if (!string.IsNullOrEmpty(dll)) result.Add(dll);
                            }
                        }
                    }
                }
            }
            catch { }
            return result;
        }

        private static long RvaToOffset(uint rva, List<uint[]> secs)
        {
            foreach (var s in secs)
                if (rva >= s[0] && rva < s[0] + s[1]) return (long)s[2] + (long)(rva - s[0]);
            return -1;
        }

        private static string ReadAsciiAtRva(FileStream fs, uint rva, List<uint[]> secs)
        {
            long off = RvaToOffset(rva, secs);
            if (off <= 0 || off >= fs.Length) return null;
            fs.Seek(off, SeekOrigin.Begin);
            var bytes = new List<byte>(64);
            for (int i = 0; i < 260; i++)
            {
                int b = fs.ReadByte();
                if (b <= 0) break;
                bytes.Add((byte)b);
            }
            return Encoding.ASCII.GetString(bytes.ToArray());
        }

        // =====================================================================
        // Install / Uninstall / Precompile / Launch / Test
        // =====================================================================
        public static void InstallToGame(SoftRtGameEntry target, string installDir, SoftRtState cfg, Action<string> log)
        {
            if (target == null || !Directory.Exists(target.ExeDir))
                throw new DirectoryNotFoundException("Target EXE folder not found.");
            if (target.IsAntiCheat)
                throw new InvalidOperationException(SoftRtLoc.T("ac_blocked"));

            string srDir = ResolveSoftRtDir(installDir);
            if (srDir == null) throw new FileNotFoundException(SoftRtLoc.T("missing_payload"));

            bool useVkd3d = (target.ApiMode == SoftRtApiMode.Dx12ViaVkd3d);
            string vkDir = useVkd3d ? ResolveVkd3dDir(installDir) : null;
            if (useVkd3d && vkDir == null)
                throw new FileNotFoundException("Data\\VKD3D (d3d12.dll / d3d12core.dll / dxgi.dll) not found.");

            if (cfg == null) cfg = LoadState();

            // Clear user-disabled marker if manually re-enabled
            if (cfg.DisabledAutoDirs.RemoveAll(d => string.Equals(d, target.ExeDir, StringComparison.OrdinalIgnoreCase)) > 0)
                SaveState(cfg);

            SyncLocalRuntime(installDir, cfg, log);

            string dir = target.ExeDir;
            var manifestLines = new List<string>
            {
                "# BC160-SoftRT install manifest",
                "EXE=" + target.ExePath,
                "MODE=" + (useVkd3d ? "DX12" : "VULKAN")
            };

            PlaceWithBackup(Path.Combine(srDir, "VkLayer_BC160_SoftRT.dll"), Path.Combine(dir, "VkLayer_BC160_SoftRT.dll"), manifestLines, log);
            PlaceWithBackup(Path.Combine(srDir, "VkLayer_BC160_SoftRT.json"), Path.Combine(dir, "VkLayer_BC160_SoftRT.json"), manifestLines, log);

            string iniPath = Path.Combine(dir, "softrt.ini");
            BackupIfUnmanaged(iniPath, manifestLines, log);
            WriteSoftRtIni(iniPath, cfg);
            manifestLines.Add("FILE=softrt.ini");

            if (useVkd3d)
            {
                PlaceWithBackup(Path.Combine(vkDir, "d3d12.dll"), Path.Combine(dir, "d3d12.dll"), manifestLines, log);
                PlaceWithBackup(Path.Combine(vkDir, "d3d12core.dll"), Path.Combine(dir, "d3d12core.dll"), manifestLines, log);
                PlaceWithBackup(Path.Combine(vkDir, "dxgi.dll"), Path.Combine(dir, "dxgi.dll"), manifestLines, log);
                string dxvkConf = Path.Combine(dir, "dxvk.conf");
                BackupIfUnmanaged(dxvkConf, manifestLines, log);
                File.WriteAllText(dxvkConf, "# Auto-generated by BC160-SoftRT for DX12 VKD3D-Proton compatibility\r\ndxgi.hideAmdGpu = True\r\n", Encoding.ASCII);
                manifestLines.Add("FILE=dxvk.conf");
                EnsureUserVkd3dDxrEnv(log);
            }

            string batPath = Path.Combine(dir, "Launch_BC160_SoftRT.bat");
            WriteGameLauncherBat(batPath, Path.GetFileName(target.ExePath), useVkd3d, cfg.EnableLog);
            manifestLines.Add("FILE=Launch_BC160_SoftRT.bat");

            File.WriteAllLines(Path.Combine(dir, ManifestFileName), manifestLines.Distinct().ToArray(), new UTF8Encoding(false));
            target.IsInstalled = true;
            target.InstalledMode = useVkd3d ? "DX12" : "VULKAN";
            target.Status = target.IsMandatoryRt ? "AutoOn" : "Enabled";
            if (log != null) log("[OK] SoftRT installed -> " + target.Name + " (" + target.InstalledMode + ")");
        }

        public static void UninstallFromGame(SoftRtGameEntry target, Action<string> log)
        {
            if (target == null || !Directory.Exists(target.ExeDir)) return;
            string dir = target.ExeDir;
            string mPath = Path.Combine(dir, ManifestFileName);
            if (File.Exists(mPath))
            {
                string[] lines = File.ReadAllLines(mPath);
                foreach (string line in lines)
                {
                    if (line.StartsWith("FILE=", StringComparison.OrdinalIgnoreCase))
                    {
                        string rel = line.Substring(5).Trim();
                        string full = Path.Combine(dir, rel);
                        if (File.Exists(full))
                        {
                            try { File.Delete(full); if (log != null) log("[DEL] " + rel); }
                            catch (Exception ex) { if (log != null) log("[WARN] " + rel + ": " + ex.Message); }
                        }
                    }
                }
                foreach (string line in lines)
                {
                    if (line.StartsWith("BACKUP=", StringComparison.OrdinalIgnoreCase))
                    {
                        string rel = line.Substring(7).Trim();
                        string orig = Path.Combine(dir, rel);
                        string bak = orig + BackupSuffix;
                        if (File.Exists(bak))
                        {
                            try
                            {
                                if (File.Exists(orig)) File.Delete(orig);
                                File.Move(bak, orig);
                                if (log != null) log("[RESTORE] " + rel);
                            }
                            catch (Exception ex) { if (log != null) log("[WARN] " + rel + ": " + ex.Message); }
                        }
                    }
                }
                try { File.Delete(mPath); } catch { }
            }

            // Remember if user explicitly disabled a mandatory-RT game so auto-scan won't re-add it
            SoftRtState st = LoadState();
            if (target.IsMandatoryRt && !st.DisabledAutoDirs.Any(d => string.Equals(d, dir, StringComparison.OrdinalIgnoreCase)))
            {
                st.DisabledAutoDirs.Add(dir);
                SaveState(st);
            }

            target.IsInstalled = false;
            target.InstalledMode = "";
            target.Status = target.IsMandatoryRt ? "DisabledByUser" : "Off";
            if (log != null) log("[OK] SoftRT removed -> " + target.Name);
        }

        private static void PlaceWithBackup(string src, string dst, List<string> manifestLines, Action<string> log)
        {
            string fn = Path.GetFileName(dst);
            BackupIfUnmanaged(dst, manifestLines, log);
            CopyChecked(src, dst);
            manifestLines.Add("FILE=" + fn);
        }

        private static void BackupIfUnmanaged(string dst, List<string> manifestLines, Action<string> log)
        {
            string fn = Path.GetFileName(dst);
            string bak = dst + BackupSuffix;
            string mp = Path.Combine(Path.GetDirectoryName(dst), ManifestFileName);
            bool managed = false;
            if (File.Exists(mp))
            {
                try
                {
                    string[] prev = File.ReadAllLines(mp);
                    managed = prev.Any(l => string.Equals(l.Trim(), "FILE=" + fn, StringComparison.OrdinalIgnoreCase));
                    if (prev.Any(l => string.Equals(l.Trim(), "BACKUP=" + fn, StringComparison.OrdinalIgnoreCase)))
                        manifestLines.Add("BACKUP=" + fn);
                }
                catch { }
            }
            if (File.Exists(dst) && !managed && !File.Exists(bak))
            {
                File.Copy(dst, bak, false);
                manifestLines.Add("BACKUP=" + fn);
                if (log != null) log("[BACKUP] " + fn + BackupSuffix);
            }
        }

        private static void EnsureUserVkd3dDxrEnv(Action<string> log)
        {
            try
            {
                string current = Environment.GetEnvironmentVariable("VKD3D_CONFIG", EnvironmentVariableTarget.User) ?? "";
                var tokens = current.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(t => t.Trim()).Where(t => t.Length > 0).ToList();
                if (!tokens.Any(t => string.Equals(t, "dxr", StringComparison.OrdinalIgnoreCase)))
                {
                    tokens.Add("dxr");
                    string updated = string.Join(",", tokens.ToArray());
                    Environment.SetEnvironmentVariable("VKD3D_CONFIG", updated, EnvironmentVariableTarget.User);
                    UIntPtr res;
                    SendMessageTimeout(new IntPtr(0xFFFF), 0x001A, UIntPtr.Zero, "Environment", 0x0002, 1000, out res);
                    if (log != null) log("[OK] VKD3D_CONFIG=" + updated);
                }
            }
            catch { }
        }

        private static void WriteGameLauncherBat(string batPath, string exeFileName, bool isDx12, bool enableLog)
        {
            var sb = new StringBuilder();
            sb.Append("@echo off\r\nsetlocal\r\n");
            sb.Append("set \"DIR=%~dp0\"\r\n");
            sb.Append("if \"%DIR:~-1%\"==\"\\\" set \"DIR=%DIR:~0,-1%\"\r\n");
            sb.Append("set \"LAYER_DIR=%LOCALAPPDATA%\\BC160_SoftRT\\runtime\"\r\n");
            sb.Append("if not exist \"%LAYER_DIR%\\VkLayer_BC160_SoftRT.json\" set \"LAYER_DIR=%DIR%\"\r\n");
            sb.Append("set \"VK_LAYER_PATH=%LAYER_DIR%\"\r\n");
            sb.Append("set \"VK_ADD_LAYER_PATH=%LAYER_DIR%\"\r\n");
            sb.Append("set \"VK_INSTANCE_LAYERS=VK_LAYER_BC160_SoftRT\"\r\n");
            if (isDx12)
            {
                sb.Append("set \"VKD3D_CONFIG=dxr\"\r\nset \"VKD3D_FEATURE_LEVEL=12_2\"\r\n");
                if (enableLog)
                    sb.Append("set \"VKD3D_LOG_BUFFERED=1\"\r\nset \"VKD3D_LOG_FILE=%DIR%\\vkd3d_softrt.log\"\r\n");
            }
            sb.Append("if exist \"%LAYER_DIR%\\SoftRT_Precompile.exe\" (\r\n");
            sb.Append("    echo [BC160-SoftRT] Precompiling cached RT shaders...\r\n");
            sb.Append("    \"%LAYER_DIR%\\SoftRT_Precompile.exe\"\r\n");
            sb.Append(")\r\n");
            sb.Append("cd /d \"%DIR%\"\r\nstart \"\" \"%DIR%\\" + exeFileName + "\" %*\r\n");
            File.WriteAllText(batPath, sb.ToString(), Encoding.ASCII);
        }

        public static void RunPrecompile(string installDir, Action<string> log)
        {
            string exe = Path.Combine(LocalRuntimeDir, "SoftRT_Precompile.exe");
            if (!File.Exists(exe))
            {
                string sr = ResolveSoftRtDir(installDir);
                if (sr != null) exe = Path.Combine(sr, "SoftRT_Precompile.exe");
            }
            if (!File.Exists(exe))
            {
                if (log != null) log("[WARN] SoftRT_Precompile.exe not found.");
                return;
            }
            var psi = new ProcessStartInfo
            {
                FileName = exe,
                WorkingDirectory = Path.GetDirectoryName(exe),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = new UTF8Encoding(false),
                StandardErrorEncoding = new UTF8Encoding(false),
                CreateNoWindow = true
            };
            if (log != null) log("[PRECOMPILE] Running SoftRT_Precompile.exe...");
            using (var p = Process.Start(psi))
            {
                if (p == null) return;
                p.OutputDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data) && log != null) log("[PRE] " + e.Data); };
                p.ErrorDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data) && log != null) log("[PRE-ERR] " + e.Data); };
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                p.WaitForExit();
                if (log != null) log("[PRECOMPILE] Done (exit=" + p.ExitCode + ").");
            }
        }

        public static void LaunchGame(SoftRtGameEntry target, string installDir, SoftRtState cfg, Action<string> log)
        {
            if (target == null || !File.Exists(target.ExePath)) throw new FileNotFoundException("Game EXE not found.");
            if (target.IsAntiCheat) throw new InvalidOperationException(SoftRtLoc.T("ac_blocked"));
            if (!target.IsInstalled) InstallToGame(target, installDir, cfg, log);
            if (cfg == null) cfg = LoadState();

            if (cfg.EnableCache) RunPrecompile(installDir, log);

            bool isDx12 = (target.ApiMode == SoftRtApiMode.Dx12ViaVkd3d);
            string layerDir = File.Exists(Path.Combine(LocalRuntimeDir, "VkLayer_BC160_SoftRT.json")) ? LocalRuntimeDir : target.ExeDir;

            var psi = new ProcessStartInfo
            {
                FileName = target.ExePath,
                WorkingDirectory = target.ExeDir,
                UseShellExecute = false
            };
            psi.EnvironmentVariables["VK_LAYER_PATH"] = layerDir;
            psi.EnvironmentVariables["VK_ADD_LAYER_PATH"] = layerDir;
            psi.EnvironmentVariables["VK_INSTANCE_LAYERS"] = "VK_LAYER_BC160_SoftRT";
            if (isDx12)
            {
                psi.EnvironmentVariables["VKD3D_CONFIG"] = "dxr";
                psi.EnvironmentVariables["VKD3D_FEATURE_LEVEL"] = "12_2";
                if (cfg.EnableLog)
                {
                    psi.EnvironmentVariables["VKD3D_LOG_BUFFERED"] = "1";
                    psi.EnvironmentVariables["VKD3D_LOG_FILE"] = Path.Combine(target.ExeDir, "vkd3d_softrt.log");
                }
            }
            Process.Start(psi);
            if (log != null) log("[RUN] Launched " + target.Name + (isDx12 ? " (DX12 -> VKD3D + SoftRT)" : " (Vulkan + SoftRT)"));
        }

        public static void RunCornellBoxTest(string installDir, SoftRtState cfg, Action<string> log)
        {
            string sr = ResolveSoftRtDir(installDir);
            if (sr == null) throw new FileNotFoundException(SoftRtLoc.T("missing_payload"));
            string bat = Path.Combine(sr, "Run_Test_BC160_SoftRT.bat");
            if (!File.Exists(bat)) throw new FileNotFoundException("Run_Test_BC160_SoftRT.bat not found in " + sr);
            WriteSoftRtIni(Path.Combine(sr, "softrt.ini"), cfg ?? LoadState());
            Process.Start(new ProcessStartInfo { FileName = "cmd.exe", Arguments = "/c \"" + bat + "\"", WorkingDirectory = sr, UseShellExecute = true });
            if (log != null) log("[TEST] Started Cornell Box 1080p benchmark...");
        }

        private static void CopyChecked(string src, string dst)
        {
            if (!File.Exists(src)) throw new FileNotFoundException("Missing source file: " + src);
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            File.Copy(src, dst, true);
        }
    }
}
