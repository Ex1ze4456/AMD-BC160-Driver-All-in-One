// BC160_AiSupport.cs — Built-in Support Agent, Persistent Chat Store & Whitelisted Local Toolbox
// Communicates with Vercel Support backend (/api/ai-support) and Telegram escalation (/api/upload).
// Read tools execute automatically with live step callbacks; system fixes require explicit user confirmation.
// C# 5 compatible (.NET Framework 4.x csc.exe, zero third-party dependencies).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using BC160Readiness;

namespace BC160Updater
{
    internal sealed class AiChatMsg
    {
        public string Role = "user"; // "user" | "assistant"
        public string Text = "";
    }

    internal sealed class UiChatEntry
    {
        public string Kind      = "assistant"; // "user" | "assistant" | "activity" | "verdict"
        public string Title     = "";
        public string Text      = "";
        public string Status    = "";          // "" | "resolved" | "not_driver" | "escalate_driver" | "error"
        public string Timestamp = "";
        public List<string> Steps = new List<string>(); // "OK|..." | "RUN|..." | "ERR|..."
        public float  AnimProgress = 1.0f;     // 0..1 slide/fade animation
        public int    VisibleChars = int.MaxValue; // progressive streaming reveal for new assistant replies
    }

    internal sealed class SupportChatSession
    {
        public string Id             = "";
        public string Title          = "";
        public string UpdatedAt      = "";
        public string Status         = "active"; // "active" | "resolved" | "not_driver" | "escalated"
        public string FirstUserIssue = "";
        public bool   Escalated      = false;
        public List<AiChatMsg>   ApiHistory = new List<AiChatMsg>();
        public List<UiChatEntry> UiEntries  = new List<UiChatEntry>();
        public List<string>      FixesTried = new List<string>();
    }

    internal static class SupportChatStore
    {
        private static string StorePath
        {
            get { return Path.Combine(Engine.CustomRoot, @"SupportChats\chats.json"); }
        }

        public static List<SupportChatSession> LoadAll()
        {
            var list = new List<SupportChatSession>();
            try
            {
                if (!File.Exists(StorePath)) return list;
                string raw = File.ReadAllText(StorePath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(raw)) return list;
                var js = new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 };
                var arr = js.DeserializeObject(raw) as IEnumerable;
                if (arr == null) return list;
                foreach (var obj in arr)
                {
                    var d = obj as Dictionary<string, object>;
                    if (d == null) continue;
                    var s = new SupportChatSession
                    {
                        Id             = GetS(d, "id", Guid.NewGuid().ToString("N")),
                        Title          = GetS(d, "title", "Новый чат"),
                        UpdatedAt      = GetS(d, "updated_at", ""),
                        Status         = GetS(d, "status", "active"),
                        FirstUserIssue = GetS(d, "first_issue", ""),
                        Escalated      = GetB(d, "escalated", false)
                    };
                    if (d.ContainsKey("api_history") && d["api_history"] is IEnumerable && !(d["api_history"] is string))
                    {
                        foreach (var ho in (IEnumerable)d["api_history"])
                        {
                            var hd = ho as Dictionary<string, object>;
                            if (hd == null) continue;
                            s.ApiHistory.Add(new AiChatMsg { Role = GetS(hd, "role", "user"), Text = GetS(hd, "text", "") });
                        }
                    }
                    if (d.ContainsKey("ui_entries") && d["ui_entries"] is IEnumerable && !(d["ui_entries"] is string))
                    {
                        foreach (var uo in (IEnumerable)d["ui_entries"])
                        {
                            var ud = uo as Dictionary<string, object>;
                            if (ud == null) continue;
                            var ue = new UiChatEntry
                            {
                                Kind         = GetS(ud, "kind", "assistant"),
                                Title        = GetS(ud, "title", ""),
                                Text         = GetS(ud, "text", ""),
                                Status       = GetS(ud, "status", ""),
                                Timestamp    = GetS(ud, "ts", ""),
                                AnimProgress = 1.0f
                            };
                            if (ud.ContainsKey("steps") && ud["steps"] is IEnumerable && !(ud["steps"] is string))
                            {
                                foreach (var st in (IEnumerable)ud["steps"])
                                    if (st != null) ue.Steps.Add(st.ToString());
                            }
                            s.UiEntries.Add(ue);
                        }
                    }
                    if (d.ContainsKey("fixes_tried") && d["fixes_tried"] is IEnumerable && !(d["fixes_tried"] is string))
                    {
                        foreach (var fx in (IEnumerable)d["fixes_tried"])
                            if (fx != null) s.FixesTried.Add(fx.ToString());
                    }
                    list.Add(s);
                }
            }
            catch { }
            return list;
        }

        public static void SaveAll(List<SupportChatSession> sessions)
        {
            try
            {
                string dir = Path.GetDirectoryName(StorePath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                var payload = new List<Dictionary<string, object>>();
                int cap = Math.Min(sessions.Count, 25);
                for (int i = 0; i < cap; i++)
                {
                    var s = sessions[i];
                    if (s == null || s.UiEntries.Count == 0) continue;
                    var apiList = new List<Dictionary<string, object>>();
                    int apiStart = Math.Max(0, s.ApiHistory.Count - 24);
                    for (int j = apiStart; j < s.ApiHistory.Count; j++)
                    {
                        string t = s.ApiHistory[j].Text ?? "";
                        if (t.Length > 12000) t = t.Substring(0, 12000);
                        apiList.Add(new Dictionary<string, object> { { "role", s.ApiHistory[j].Role }, { "text", t } });
                    }
                    var uiList = new List<Dictionary<string, object>>();
                    foreach (var u in s.UiEntries)
                    {
                        uiList.Add(new Dictionary<string, object>
                        {
                            { "kind",   u.Kind },
                            { "title",  u.Title },
                            { "text",   u.Text },
                            { "status", u.Status },
                            { "ts",     u.Timestamp },
                            { "steps",  u.Steps }
                        });
                    }
                    payload.Add(new Dictionary<string, object>
                    {
                        { "id",          s.Id },
                        { "title",       s.Title },
                        { "updated_at",  s.UpdatedAt },
                        { "status",      s.Status },
                        { "first_issue", s.FirstUserIssue },
                        { "escalated",   s.Escalated },
                        { "api_history", apiList },
                        { "ui_entries",  uiList },
                        { "fixes_tried", s.FixesTried }
                    });
                }
                var js = new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 };
                File.WriteAllText(StorePath, js.Serialize(payload), new UTF8Encoding(false));
            }
            catch { }
        }

        private static string GetS(Dictionary<string, object> d, string k, string def)
        {
            if (d == null || !d.ContainsKey(k) || d[k] == null) return def;
            return d[k].ToString();
        }
        private static bool GetB(Dictionary<string, object> d, string k, bool def)
        {
            if (d == null || !d.ContainsKey(k) || d[k] == null) return def;
            try { return Convert.ToBoolean(d[k]); } catch { return def; }
        }
    }

    internal sealed class SpptInfo
    {
        public bool   Present       = false;
        public int    Bytes         = 0;
        public string Sha256        = "";
        public string Mode          = "none"; // "safe" | "undervolt" | "oc" | "custom" | "none"
        public string ShortLabel    = "VBIOS (no SPPT)";
        public string ProfileName   = "Raw mining VBIOS (no SPPT)";
        public bool   IsOverclocked = false;
        public bool   IsUndervolted = false;
        public int    GfxMaxMhz     = 0;
        public int    SocMaxMhz     = 0;
        public int    UclkMaxMhz    = 0;
        public int    PptAcW        = 0;
        public int    PptDcW        = 0;
        public int    TdcGfxA       = 0;
        public int    TdcSocA       = 0;
        public double MinVddGfxMv   = 0;
        public double MaxVddGfxMv   = 0;
        public double MaxVddSocMv   = 0;
        public double MemMvddMv     = 0;
        public int    OdGfxFmax     = 0;
        public int    OdUclkFmax    = 0;
        public int    OdVoltMaxMv   = 0;
        public int    OdPowerPct    = 0;
        public int    FanMinPwmPct  = 0;
        public int    FanAcousticRpm = 0;
        public int    FanMaxRpm     = 0;
        public int    FanTargetC    = 0;
        public int    TedgeLimitC   = 0;
        public int    ThotspotLimitC = 0;
        public int    TmemLimitC    = 0;
        public int    AutoOcEngine  = 0;
        public bool   HasWattManOverride = false;
        public string Od8Hex        = "";

        public string FormatCompactLine()
        {
            if (!Present || Bytes < 1000) return "VBIOS (no SPPT)";
            if (GfxMaxMhz <= 0) return ProfileName + " (" + Bytes + " B)";
            return string.Format("{0} | Core={1} MHz, HBM2={2} MHz, SoC={3} MHz, VddGfx={4:0} mV, PPT={5} W, TDC={6} A",
                ProfileName, GfxMaxMhz, UclkMaxMhz, SocMaxMhz, MaxVddGfxMv, PptAcW, TdcGfxA);
        }

        public string FormatDetailedReport()
        {
            var sb = new StringBuilder();
            if (!Present || Bytes < 1000)
            {
                sb.AppendLine("  SPPT Profile : NONE (Raw mining VBIOS — clocks/power/voltage sliders locked)");
            }
            else
            {
                sb.AppendLine("  SPPT Profile : " + ProfileName + (IsOverclocked ? " [OVERCLOCKED / MODIFIED vs Stock!]" : (IsUndervolted ? " [UNDERVOLTED vs Stock]" : "")));
                sb.AppendLine("  SPPT Size    : " + Bytes + " bytes | SHA256=" + Sha256);
                if (GfxMaxMhz > 0)
                {
                    sb.AppendLine(string.Format("  Clocks (SMC) : Core={0} MHz ({1:+#;-#;0} vs 1570) | HBM2={2} MHz ({3:+#;-#;0} vs 1000) | SoC={4} MHz ({5:+#;-#;0} vs 1267)",
                        GfxMaxMhz, GfxMaxMhz - 1570, UclkMaxMhz, UclkMaxMhz - 1000, SocMaxMhz, SocMaxMhz - 1267));
                    sb.AppendLine(string.Format("  Voltage (SMC): VddGfx Max={0:0.##} mV ({1:+#;-#;0} vs 1000) | Min={2:0.##} mV | VddSoc Max={3:0.##} mV | HBM2 MVDD={4:0.##} mV",
                        MaxVddGfxMv, Math.Round(MaxVddGfxMv - 1000), MinVddGfxMv, MaxVddSocMv, MemMvddMv));
                    sb.AppendLine(string.Format("  Power / Curr : PPT AC={0} W / DC={1} W ({2:+#;-#;0}W vs 175W) | TDC GFX={3} A ({4:+#;-#;0}A vs 150A) | TDC SoC={5} A",
                        PptAcW, PptDcW, PptAcW - 175, TdcGfxA, TdcGfxA - 150, TdcSocA));
                    sb.AppendLine(string.Format("  OD Limits    : GfxFmax={0} MHz | UclkFmax={1} MHz | CurveVoltMax={2} mV | PowerLimit=+{3}%",
                        OdGfxFmax, OdUclkFmax, OdVoltMaxMv, OdPowerPct));
                    sb.AppendLine(string.Format("  Thermals/Fan : Tedge={0}C / Thotspot={1}C / Tmem={2}C | FanMin={3}% / Acoustic={4} RPM / Max={5} RPM / Target={6}C",
                        TedgeLimitC, ThotspotLimitC, TmemLimitC, FanMinPwmPct, FanAcousticRpm, FanMaxRpm, FanTargetC));
                }
            }
            sb.AppendLine("  Adrenalin OD : PP_AutoOCEngineClock=" + AutoOcEngine + " | OD8Settings=" + (string.IsNullOrEmpty(Od8Hex) ? "-" : Od8Hex) + " | WattManSoftWT=" + (HasWattManOverride ? "PRESENT (check Adrenalin Tuning)" : "none/default"));
            return sb.ToString().TrimEnd();
        }
    }

    internal static class SpptInspector
    {
        public const string HashSafe      = "4021397B8A5DB22EEF70534F7C583CDCFF8254848B8BFFEC2746B61FDAC8605B";
        public const string HashUndervolt = "C682F3ACFC71373E061DCB34543D8882E1DA852C63E6ACB1FD9D018FCFD7B32A";
        public const string HashOc        = "A4E6F79FE601417620574E800016D513CAD51B230CDE2222A0A3619DD7834DA7";

        public static SpptInfo Inspect(string bcKeyPath)
        {
            var info = new SpptInfo();
            if (string.IsNullOrEmpty(bcKeyPath)) return info;
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(bcKeyPath, false))
                {
                    if (k == null) return info;
                    var raw = k.GetValue("PP_PhmSoftPowerPlayTable") as byte[];
                    object autoOc = k.GetValue("PP_AutoOCEngineClock");
                    if (autoOc is int) info.AutoOcEngine = (int)autoOc;
                    var od8 = k.GetValue("OD8Settings") as byte[];
                    if (od8 != null && od8.Length > 0) info.Od8Hex = BitConverter.ToString(od8);
                    var wt = k.GetValue("PP_PhmSoftWTTable") as byte[];
                    if (wt != null && wt.Length >= 16) info.HasWattManOverride = true;

                    if (raw == null || raw.Length == 0) return info;
                    return ParseBytes(raw, info);
                }
            }
            catch { return info; }
        }

        public static SpptInfo ParseBytes(byte[] b, SpptInfo info = null)
        {
            if (info == null) info = new SpptInfo();
            if (b == null || b.Length == 0) return info;

            info.Present = true;
            info.Bytes = b.Length;
            try
            {
                using (var sha = System.Security.Cryptography.SHA256.Create())
                    info.Sha256 = BitConverter.ToString(sha.ComputeHash(b)).Replace("-", "").ToUpperInvariant();
            }
            catch { }

            // Exact verified Navi 10/12 smu_11_0_powerplay_table layout (1674 bytes, fmt=14, smc_off=0x01E2)
            if (b.Length >= 0x0486)
            {
                int smc = BitConverter.ToUInt16(b, 5);
                if (smc >= 0x0100 && smc + 0x70 <= b.Length)
                {
                    info.PptAcW      = BitConverter.ToUInt16(b, smc + 0x0C);
                    info.PptDcW      = BitConverter.ToUInt16(b, smc + 0x1C);
                    info.TdcSocA     = BitConverter.ToUInt16(b, smc + 0x2C);
                    info.TdcGfxA     = BitConverter.ToUInt16(b, smc + 0x30);
                    info.TedgeLimitC = BitConverter.ToUInt16(b, smc + 0x34);
                    info.ThotspotLimitC = BitConverter.ToUInt16(b, smc + 0x36);
                    info.TmemLimitC  = BitConverter.ToUInt16(b, smc + 0x38);
                    info.MinVddGfxMv = BitConverter.ToUInt16(b, smc + 0x68) / 4.0;
                    info.MaxVddGfxMv = BitConverter.ToUInt16(b, smc + 0x6C) / 4.0;
                    info.MaxVddSocMv = BitConverter.ToUInt16(b, smc + 0x6E) / 4.0;
                }
                info.OdGfxFmax      = (int)BitConverter.ToUInt32(b, 0x00E2);
                info.OdVoltMaxMv    = (int)BitConverter.ToUInt32(b, 0x00EE);
                info.OdUclkFmax     = (int)BitConverter.ToUInt32(b, 0x0102);
                info.OdPowerPct     = (int)BitConverter.ToUInt32(b, 0x0106);
                info.GfxMaxMhz      = BitConverter.ToUInt16(b, 0x032E);
                info.SocMaxMhz      = BitConverter.ToUInt16(b, 0x0370);
                info.UclkMaxMhz     = BitConverter.ToUInt16(b, 0x040A);
                info.MemMvddMv      = BitConverter.ToUInt16(b, 0x0434) / 4.0;
                info.FanMinPwmPct   = BitConverter.ToUInt16(b, 0x0476);
                info.FanAcousticRpm = BitConverter.ToUInt16(b, 0x0478);
                info.FanMaxRpm      = BitConverter.ToUInt16(b, 0x047C);
                info.FanTargetC     = BitConverter.ToUInt16(b, 0x047E);
            }

            if (string.Equals(info.Sha256, HashSafe, StringComparison.OrdinalIgnoreCase))
            {
                info.Mode = "safe";
                info.ProfileName = "Safe Stock (1570 / 1000 mV / 175W)";
                info.ShortLabel = "Stock 1570 / 1000 mV";
            }
            else if (string.Equals(info.Sha256, HashUndervolt, StringComparison.OrdinalIgnoreCase))
            {
                info.Mode = "undervolt";
                info.ProfileName = "Undervolt (1570 / 850 mV / 175W)";
                info.ShortLabel = "UV 1570 / 850 mV";
                info.IsUndervolted = true;
            }
            else if (string.Equals(info.Sha256, HashOc, StringComparison.OrdinalIgnoreCase))
            {
                info.Mode = "oc";
                info.ProfileName = "OC Unlock (1800 / 1100 mV / 190W)";
                info.ShortLabel = "OC 1800 / 1100 mV";
                info.IsOverclocked = true;
            }
            else
            {
                info.Mode = "custom";
                info.IsOverclocked = (info.GfxMaxMhz > 1570 || info.UclkMaxMhz > 1000 || info.SocMaxMhz > 1267 || info.PptAcW > 175 || info.MaxVddGfxMv > 1000 || info.TdcGfxA > 150);
                info.IsUndervolted = (!info.IsOverclocked && info.MaxVddGfxMv > 0 && info.MaxVddGfxMv < 990);
                string tag = info.IsOverclocked ? "Custom OC" : (info.IsUndervolted ? "Custom UV" : "Custom SPPT");
                if (info.GfxMaxMhz > 0)
                {
                    info.ProfileName = string.Format("{0} ({1}/{2} MHz, {3:0} mV, {4}W)", tag, info.GfxMaxMhz, info.UclkMaxMhz, info.MaxVddGfxMv, info.PptAcW);
                    info.ShortLabel = string.Format("{0} {1}/{2} {3}W", tag, info.GfxMaxMhz, info.UclkMaxMhz, info.PptAcW);
                }
                else
                {
                    info.ProfileName = tag + " (" + b.Length + " B)";
                    info.ShortLabel = tag + " (" + b.Length + " B)";
                }
            }
            return info;
        }
    }

    internal sealed class AiReadToolCall
    {
        public string Name = "";
        public Dictionary<string, object> Args = new Dictionary<string, object>();
    }

    internal sealed class AiProposedFix
    {
        public string Name   = "";
        public string Title  = "";
        public string Reason = "";
        public Dictionary<string, object> Args = new Dictionary<string, object>();
    }

    internal sealed class AiEscalation
    {
        public bool   ShouldEscalate = false;
        public string Category       = "Other";
        public string DriverVerdict  = "";
        public string Suspicion      = "";
        public string FixesTried     = "";
    }

    internal sealed class AiTurnResult
    {
        public bool   Ok     = false;
        public string Error  = "";
        public string Reply  = "";
        public string Status = "investigating"; // investigating | need_confirmation | resolved | not_driver | escalate_driver
        public List<AiReadToolCall> ReadTools       = new List<AiReadToolCall>();
        public List<AiProposedFix>  ProposedFixes   = new List<AiProposedFix>();
        public List<string>         ServerToolsUsed = new List<string>();
        public AiEscalation         Escalation      = new AiEscalation();
    }

    internal static class AiSupportClient
    {
        public const string DefaultAiUrl = "https://bc160-log-relay.vercel.app/api/ai-support";
        public static string LastSentEndpoint = "";
        public static string LastSentJsonPreview = "";

        public static List<string> ResolveEndpoints(RemoteManifest remote)
        {
            var urls = new List<string>();
            if (remote != null && remote.AiSupportUrls != null)
            {
                foreach (var u in remote.AiSupportUrls)
                {
                    if (!string.IsNullOrWhiteSpace(u) && !urls.Contains(u.Trim()))
                        urls.Add(u.Trim());
                }
            }
            if (remote != null && remote.LogUploadUrls != null)
            {
                foreach (var u in remote.LogUploadUrls)
                {
                    if (string.IsNullOrWhiteSpace(u)) continue;
                    string derived = u.Trim();
                    int idx = derived.IndexOf("/api/upload", StringComparison.OrdinalIgnoreCase);
                    if (idx >= 0)
                    {
                        derived = derived.Substring(0, idx) + "/api/ai-support";
                        if (!urls.Contains(derived)) urls.Add(derived);
                    }
                }
            }
            if (!urls.Contains(DefaultAiUrl)) urls.Add(DefaultAiUrl);
            return urls;
        }

        public static AiTurnResult SendTurn(List<string> endpoints, string uiLang, string systemSnapshot, List<AiChatMsg> messages)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var js = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 };

            var msgList = new List<Dictionary<string, object>>();
            if (messages != null)
            {
                foreach (var m in messages)
                {
                    if (m == null || string.IsNullOrWhiteSpace(m.Text)) continue;
                    msgList.Add(new Dictionary<string, object>
                    {
                        { "role", m.Role ?? "user" },
                        { "text", m.Text }
                    });
                }
            }

            var bodyObj = new Dictionary<string, object>
            {
                { "lang", string.IsNullOrWhiteSpace(uiLang) ? "ru" : uiLang },
                { "system_snapshot", systemSnapshot ?? "" },
                { "messages", msgList }
            };
            string serialized = js.Serialize(bodyObj);
            byte[] payload = Encoding.UTF8.GetBytes(serialized);
            LastSentJsonPreview = serialized.Length > 12000 ? (serialized.Substring(0, 12000) + "\r\n...[truncated preview]") : serialized;

            string lastError = "Сервис поддержки временно недоступен. Проверьте подключение к интернету.";
            foreach (var url in endpoints)
            {
                if (string.IsNullOrWhiteSpace(url)) continue;
                try
                {
                    LastSentEndpoint = url.Trim();
                    var req = (HttpWebRequest)WebRequest.Create(url.Trim());
                    req.Method = "POST";
                    req.UserAgent = "BC160-Support/4.2.8";
                    req.ContentType = "application/json; charset=utf-8";
                    req.Timeout = 65000;
                    req.ReadWriteTimeout = 65000;
                    req.ContentLength = payload.Length;
                    using (var rs = req.GetRequestStream())
                        rs.Write(payload, 0, payload.Length);

                    string rawJson;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                        rawJson = sr.ReadToEnd();

                    return ParseResponse(rawJson, js);
                }
                catch (WebException wex)
                {
                    string errBody = "";
                    try
                    {
                        if (wex.Response != null)
                        {
                            using (var sr = new StreamReader(wex.Response.GetResponseStream(), Encoding.UTF8))
                                errBody = sr.ReadToEnd();
                        }
                    }
                    catch { }

                    if (!string.IsNullOrWhiteSpace(errBody))
                    {
                        try
                        {
                            var ed = js.Deserialize<Dictionary<string, object>>(errBody);
                            string em = Str(ed, "error");
                            if (!string.IsNullOrWhiteSpace(em)) lastError = em;
                            else lastError = wex.Message;
                        }
                        catch { lastError = wex.Message; }
                    }
                    else
                    {
                        lastError = wex.Message;
                    }
                }
                catch (Exception ex)
                {
                    lastError = ex.Message;
                }
            }

            return new AiTurnResult { Ok = false, Error = lastError };
        }

        private static AiTurnResult ParseResponse(string rawJson, JavaScriptSerializer js)
        {
            var res = new AiTurnResult();
            var root = js.Deserialize<Dictionary<string, object>>(rawJson);
            if (root == null)
            {
                res.Ok = false;
                res.Error = "Пустой ответ сервиса поддержки.";
                return res;
            }
            bool ok = Bool(root, "ok", false);
            if (!ok)
            {
                res.Ok = false;
                res.Error = Str(root, "error", "Сервис поддержки временно недоступен.");
                return res;
            }

            res.Ok = true;
            var agent = root.ContainsKey("agent") ? root["agent"] as Dictionary<string, object> : null;
            if (agent == null)
            {
                res.Ok = false;
                res.Error = "Некорректный ответ сервиса поддержки.";
                return res;
            }

            res.Reply  = Str(agent, "reply");
            res.Status = Str(agent, "status", "investigating");

            // IMPORTANT: JavaScriptSerializer deserializes JSON arrays as ArrayList (IEnumerable), NOT object[]!
            if (agent.ContainsKey("read_tools") && agent["read_tools"] is IEnumerable && !(agent["read_tools"] is string))
            {
                foreach (var obj in (IEnumerable)agent["read_tools"])
                {
                    var d = obj as Dictionary<string, object>;
                    if (d == null) continue;
                    string name = Str(d, "name");
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    var call = new AiReadToolCall { Name = name };
                    if (d.ContainsKey("args") && d["args"] is Dictionary<string, object>)
                        call.Args = (Dictionary<string, object>)d["args"];
                    res.ReadTools.Add(call);
                }
            }

            if (agent.ContainsKey("proposed_fixes") && agent["proposed_fixes"] is IEnumerable && !(agent["proposed_fixes"] is string))
            {
                foreach (var obj in (IEnumerable)agent["proposed_fixes"])
                {
                    var d = obj as Dictionary<string, object>;
                    if (d == null) continue;
                    string name = Str(d, "name");
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    var fix = new AiProposedFix
                    {
                        Name   = name,
                        Title  = Str(d, "title", name),
                        Reason = Str(d, "reason")
                    };
                    if (d.ContainsKey("args") && d["args"] is Dictionary<string, object>)
                        fix.Args = (Dictionary<string, object>)d["args"];
                    res.ProposedFixes.Add(fix);
                }
            }

            if (root.ContainsKey("server_tools_used") && root["server_tools_used"] is IEnumerable && !(root["server_tools_used"] is string))
            {
                foreach (var st in (IEnumerable)root["server_tools_used"])
                    if (st != null && !string.IsNullOrWhiteSpace(st.ToString()))
                        res.ServerToolsUsed.Add(st.ToString());
            }

            var esc = agent.ContainsKey("escalation") ? agent["escalation"] as Dictionary<string, object> : null;
            if (esc != null)
            {
                res.Escalation = new AiEscalation
                {
                    ShouldEscalate = Bool(esc, "should_escalate", false),
                    Category       = Str(esc, "category", "Other"),
                    DriverVerdict  = Str(esc, "driver_verdict"),
                    Suspicion      = Str(esc, "suspicion"),
                    FixesTried     = Str(esc, "fixes_tried")
                };
            }

            return res;
        }

        private static string Str(Dictionary<string, object> d, string key, string defVal = "")
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return defVal;
            return d[key].ToString();
        }

        private static bool Bool(Dictionary<string, object> d, string key, bool defVal = false)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return defVal;
            try { return Convert.ToBoolean(d[key]); } catch { return defVal; }
        }
    }

    internal static class AiAgentToolbox
    {
        public static string BuildCompactSystemSnapshot(LocalStatus st)
        {
            var sb = new StringBuilder();
            try
            {
                if (st == null) st = Engine.CollectLocalStatus();
                sb.AppendLine("=== BC-160 QUICK SYSTEM SNAPSHOT ===");
                sb.AppendLine("OS       : " + Environment.OSVersion.VersionString);
                try
                {
                    using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                    {
                        if (k != null)
                            sb.AppendLine("WinVer   : " + k.GetValue("ProductName") + " | DisplayVersion=" + k.GetValue("DisplayVersion") + " | Build=" + k.GetValue("CurrentBuild") + "." + k.GetValue("UBR"));
                    }
                }
                catch { }
                sb.AppendLine("Package  : v" + st.PackageVersion + " (" + st.Edition + ")");
                sb.AppendLine("Driver   : " + st.DriverDesc + " | Ver=" + st.DriverVer + " | KMD=" + st.KernelLabel);
                sb.AppendLine("UMD/FSR4 : UMD=" + st.UmdVersion + " | FSR4=" + st.Fsr4Mode + " (" + st.Fsr4ShortMode + ")");
                sb.AppendLine("BC Key   : " + (string.IsNullOrEmpty(st.BcKeyPath) ? "NOT FOUND" : st.BcKeyPath));
                sb.AppendLine("Topology : Hybrid=" + st.HybridModeActive + " | DCEVM=" + st.DceVm + " | MPO_Disabled=" + st.MpoDisabled + " | BootWake=" + st.BootWakeActive + " | GfxOff=" + st.GfxOffControl + " | BackStore=" + st.BackingStore);
                if (!string.IsNullOrEmpty(st.LegacyNvidia))
                    sb.AppendLine("LegacyNV : " + st.LegacyNvidia);

                sb.AppendLine("--- BC-160 SPPT / Clocks / Voltage / Power (BINARY PARSED — AUTHORITATIVE!) ---");
                var spptInfo = SpptInspector.Inspect(st.BcKeyPath);
                sb.AppendLine(spptInfo.FormatDetailedReport());

                sb.AppendLine("--- Hardware & System Config ---");
                AppendSystemHardwareSummary(sb);

                sb.AppendLine("--- GPUs (Win32_VideoController) ---");
                try
                {
                    using (var s = new ManagementObjectSearcher("SELECT Name, PNPDeviceID, DriverVersion, Status, ConfigManagerErrorCode, CurrentHorizontalResolution, CurrentVerticalResolution, CurrentRefreshRate FROM Win32_VideoController"))
                    {
                        foreach (ManagementObject mo in s.Get())
                        {
                            string resStr = (mo["CurrentHorizontalResolution"] != null && mo["CurrentVerticalResolution"] != null)
                                ? (" | Mode=" + mo["CurrentHorizontalResolution"] + "x" + mo["CurrentVerticalResolution"] + "@" + mo["CurrentRefreshRate"] + "Hz")
                                : "";
                            sb.AppendLine("  * " + mo["Name"] + " | Ver=" + mo["DriverVersion"] + " | Status=" + mo["Status"] + " | ErrCode=" + mo["ConfigManagerErrorCode"] + resStr + " | PNP=" + mo["PNPDeviceID"]);
                        }
                    }
                }
                catch (Exception ex) { sb.AppendLine("  [WMI err: " + ex.Message + "]"); }

                sb.AppendLine("--- Readiness Quick Summary ---");
                try
                {
                    var rep = ReadinessChecker.RunLiveCheck();
                    if (rep != null)
                    {
                        sb.AppendLine("Verdict: " + rep.Verdict() + " (OK=" + rep.OkCount + ", WARN=" + rep.WarnCount + ", FAIL=" + rep.FailCount + ")");
                        foreach (var item in rep.Items)
                        {
                            if (item.Status != CheckStatus.Ok)
                                sb.AppendLine("  [" + item.Status + "] " + item.Title(true) + " -> " + item.Current(true) + " | " + item.Detail(true));
                        }
                    }
                }
                catch (Exception ex) { sb.AppendLine("  [Readiness err: " + ex.Message + "]"); }
            }
            catch (Exception ex)
            {
                sb.AppendLine("[Snapshot error: " + ex.Message + "]");
            }
            return Engine.Sanitize(sb.ToString());
        }

        private static void AppendSystemHardwareSummary(StringBuilder sb)
        {
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT Name, NumberOfCores, NumberOfLogicalProcessors, MaxClockSpeed FROM Win32_Processor"))
                {
                    foreach (ManagementObject mo in s.Get())
                    {
                        sb.AppendLine("  CPU      : " + (mo["Name"] ?? "").ToString().Trim() + " (" + mo["NumberOfCores"] + "C/" + mo["NumberOfLogicalProcessors"] + "T, max " + mo["MaxClockSpeed"] + " MHz)");
                        break;
                    }
                }
            }
            catch { }
            try
            {
                long ramBytes = 0; int sticks = 0; string spd = "";
                using (var s = new ManagementObjectSearcher("SELECT Capacity, Speed, ConfiguredClockSpeed FROM Win32_PhysicalMemory"))
                {
                    foreach (ManagementObject mo in s.Get())
                    {
                        if (mo["Capacity"] != null) ramBytes += Convert.ToInt64(mo["Capacity"]);
                        sticks++;
                        object clk = mo["ConfiguredClockSpeed"] ?? mo["Speed"];
                        if (clk != null && string.IsNullOrEmpty(spd)) spd = clk.ToString() + " MHz";
                    }
                }
                double ramGb = ramBytes / 1073741824.0;
                sb.AppendLine("  RAM      : " + ramGb.ToString("0.0") + " GB (" + sticks + "x DIMM" + (string.IsNullOrEmpty(spd) ? "" : ", " + spd) + ")");
            }
            catch { }
            try
            {
                string mb = "", bios = "";
                using (var s = new ManagementObjectSearcher("SELECT Manufacturer, Product FROM Win32_BaseBoard"))
                    foreach (ManagementObject mo in s.Get()) { mb = ((mo["Manufacturer"] ?? "") + " " + (mo["Product"] ?? "")).Trim(); break; }
                using (var s = new ManagementObjectSearcher("SELECT SMBIOSBIOSVersion, ReleaseDate FROM Win32_BIOS"))
                    foreach (ManagementObject mo in s.Get()) { bios = (mo["SMBIOSBIOSVersion"] ?? "").ToString().Trim(); break; }
                if (!string.IsNullOrEmpty(mb) || !string.IsNullOrEmpty(bios))
                    sb.AppendLine("  Board    : " + mb + " | BIOS=" + bios);
            }
            catch { }
            try
            {
                var drvList = new List<string>();
                foreach (var di in DriveInfo.GetDrives())
                {
                    if (di.DriveType == DriveType.Fixed && di.IsReady)
                        drvList.Add(string.Format("{0} {1:0.0}/{2:0.0}GB free", di.Name.TrimEnd('\\'), di.AvailableFreeSpace / 1073741824.0, di.TotalSize / 1073741824.0));
                }
                if (drvList.Count > 0) sb.AppendLine("  Storage  : " + string.Join(" | ", drvList.ToArray()));
            }
            catch { }
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT TotalVirtualMemorySize, FreeVirtualMemory FROM Win32_OperatingSystem"))
                {
                    foreach (ManagementObject mo in s.Get())
                    {
                        double virtGb = Convert.ToDouble(mo["TotalVirtualMemorySize"]) / 1048576.0;
                        sb.AppendLine("  Pagefile+: TotalCommit=" + virtGb.ToString("0.0") + " GB");
                        break;
                    }
                }
            }
            catch { }
        }

        public static string DescribeReadTool(string name)
        {
            switch (name)
            {
                case "collect_diagnostics":     return SLoc.T("tool_collect_diagnostics");
                case "run_readiness_check":     return SLoc.T("tool_run_readiness_check");
                case "read_event_log":          return SLoc.T("tool_read_event_log");
                case "read_install_log":        return SLoc.T("tool_read_install_log");
                case "check_running_gpu_state": return SLoc.T("tool_check_running_gpu_state");
                case "verify_eac":              return SLoc.T("tool_verify_eac");
                case "inspect_game_folder":     return SLoc.T("tool_inspect_game_folder");
                case "read_sppt_and_tuning":    return SLoc.T("tool_check_running_gpu_state");
                case "github_get_releases":     return "GitHub Releases";
                case "github_list_issues":      return "GitHub Issues";
                case "github_read_file":        return "GitHub Repo File";
                default:                        return SLoc.T("tool_default");
            }
        }

        public static string ExecuteReadTool(AiReadToolCall call, LocalStatus st, string psLang, ref string cachedFullDiag)
        {
            if (call == null || string.IsNullOrWhiteSpace(call.Name))
                return "[error: empty tool name]";
            try
            {
                switch (call.Name)
                {
                    case "collect_diagnostics":
                    {
                        string fast = BuildFastDiagnosticsForAi(st);
                        return CompactDiagnosticForAi(fast, 18000);
                    }
                    case "run_readiness_check":
                    {
                        var rep = ReadinessChecker.RunLiveCheck();
                        return Engine.Sanitize(rep != null ? rep.BuildTextReport(true) : "ReadinessChecker returned null");
                    }
                    case "read_event_log":
                        return Engine.Sanitize(ReadRecentWindowsEvents());
                    case "read_install_log":
                        return Engine.Sanitize(ReadLatestInstallLogTail());
                    case "check_running_gpu_state":
                        return Engine.Sanitize(ReadGpuRegistryState(st));
                    case "verify_eac":
                    {
                        string ps1 = Engine.FindInstallerScript(st);
                        if (string.IsNullOrEmpty(ps1)) return "Install_BC160_WHQL_v3.0.ps1 не найден на ПК.";
                        string outTxt;
                        int rc = RunPowerShellCapture("-NoProfile -ExecutionPolicy Bypass -File \"" + ps1 + "\" -Lang " + psLang + " -GuiAction VerifyEac", Path.GetDirectoryName(ps1), 45000, out outTxt);
                        return Engine.Sanitize("ExitCode=" + rc + "\r\n" + TruncateTail(outTxt, 8000));
                    }
                    case "inspect_game_folder":
                        return Engine.Sanitize(InspectGameFolder(GetArgStr(call.Args, "path")));
                    case "read_sppt_and_tuning":
                        return Engine.Sanitize(ReadSpptAndLiveInfo(st));
                    default:
                        return "[error: unknown read tool '" + call.Name + "']";
                }
            }
            catch (Exception ex)
            {
                return "[tool error " + call.Name + ": " + ex.Message + "]";
            }
        }

        public static string ExecuteFixTool(AiProposedFix fix, LocalStatus st, string psLang, out bool ok)
        {
            ok = false;
            if (fix == null || string.IsNullOrWhiteSpace(fix.Name))
                return "Пустая команда фикса.";

            try
            {
                switch (fix.Name)
                {
                    case "apply_hotfix":      return RunGuiAction("ApplyHotfix", st, psLang, out ok);
                    case "toggle_mpo_off":    return RunGuiAction("ToggleMpoOff", st, psLang, out ok);
                    case "toggle_mpo_on":     return RunGuiAction("ToggleMpoOn", st, psLang, out ok);
                    case "toggle_hybrid_on":  return RunGuiAction("ToggleHybridOn", st, psLang, out ok);
                    case "toggle_hybrid_off": return RunGuiAction("ToggleHybridOff", st, psLang, out ok);
                    case "install_bootwake":  return RunGuiAction("InstallBootWake", st, psLang, out ok);
                    case "remove_bootwake":   return RunGuiAction("RemoveBootWake", st, psLang, out ok);
                    case "repair_adrenalin":  return RunGuiAction("RepairAdrenalin", st, psLang, out ok);
                    case "fix_second_amd":    return RunGuiAction("FixSecondAmd", st, psLang, out ok);
                    case "fix_re9":           return RunGuiAction("FixRe9", st, psLang, out ok);
                    case "scan_fsr4_games":   return RunGuiAction("ScanFsr4Games", st, psLang, out ok);

                    case "set_fsr4_mode":
                    {
                        string mode = GetArgStr(fix.Args, "mode").Trim().ToLowerInvariant();
                        string act;
                        if (mode == "navi12") act = "SetFsr4Navi12";
                        else if (mode == "lite") act = "SetFsr4Lite";
                        else if (mode == "full") act = "SetFsr4Full";
                        else if (mode == "stock" || mode == "off") act = "SetFsr4Stock";
                        else return "Недопустимый режим FSR 4: " + mode;
                        return RunGuiAction(act, st, psLang, out ok);
                    }

                    case "set_sppt_profile":
                    {
                        string prof = GetArgStr(fix.Args, "profile").Trim().ToLowerInvariant();
                        string act;
                        if (prof == "safe" || prof == "stock") act = "SetSpptSafe";
                        else if (prof == "undervolt" || prof == "uv" || prof == "850") act = "SetSpptUndervolt";
                        else if (prof == "oc" || prof == "overclock") act = "SetSpptOc";
                        else if (prof == "none" || prof == "vbios") act = "SetSpptNone";
                        else return "Недопустимый профиль SPPT: " + prof;
                        return ApplySpptProfileDirectOrPs(prof, act, st, psLang, out ok);
                    }

                    case "clear_shader_cache":
                        ok = true;
                        return ClearShaderCaches();

                    case "restart_bc160_device":
                        return RestartBc160PnpDevice(out ok);

                    case "set_game_high_perf":
                        return SetGameHighPerfPreference(GetArgStr(fix.Args, "exe_path").Trim().Trim('"'), out ok);

                    case "launch_audio_unlocker":
                    {
                        string bat = FindExistingPath(
                            Path.Combine(Engine.CustomRoot, @"Tools\BC160-Audio-Unlocker\Install_BC160_Audio_UEFI.bat"),
                            st != null && !string.IsNullOrEmpty(st.InstallDir) ? Path.Combine(st.InstallDir, @"Tools\BC160-Audio-Unlocker\Install_BC160_Audio_UEFI.bat") : "");
                        if (string.IsNullOrEmpty(bat)) return "Файл Install_BC160_Audio_UEFI.bat не найден.";
                        Process.Start(new ProcessStartInfo(bat) { WorkingDirectory = Path.GetDirectoryName(bat), UseShellExecute = true });
                        ok = true;
                        return "Запущен установщик анлокера звука Mini-DP.";
                    }

                    case "launch_morepowertool":
                    {
                        string exe = FindExistingPath(
                            Path.Combine(Engine.CustomRoot, @"Tools\MorePowerTool\MorePowerTool_BC160.exe"),
                            st != null && !string.IsNullOrEmpty(st.InstallDir) ? Path.Combine(st.InstallDir, @"Tools\MorePowerTool\MorePowerTool_BC160.exe") : "");
                        if (string.IsNullOrEmpty(exe)) return "Файл MorePowerTool_BC160.exe не найден.";
                        Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = true });
                        ok = true;
                        return "Запущен MorePowerTool_BC160.exe.";
                    }

                    default:
                        return "Неразрешённый или неизвестный фикс: " + fix.Name;
                }
            }
            catch (Exception ex)
            {
                ok = false;
                return "Ошибка выполнения фикса " + fix.Name + ": " + ex.Message;
            }
        }

        private static string RunGuiAction(string actionName, LocalStatus st, string psLang, out bool ok)
        {
            ok = false;
            string ps1 = Engine.FindInstallerScript(st);
            if (string.IsNullOrEmpty(ps1))
                return "Не найден скрипт Install_BC160_WHQL_v3.0.ps1 (укажите папку пакета во вкладке ОБНОВЛЕНИЯ).";

            string outTxt;
            int rc = RunPowerShellCapture("-NoProfile -ExecutionPolicy Bypass -File \"" + ps1 + "\" -Lang " + psLang + " -GuiAction " + actionName, Path.GetDirectoryName(ps1), 120000, out outTxt);
            ok = (rc == 0);
            return Engine.Sanitize("GuiAction=" + actionName + " | ExitCode=" + rc + "\r\n" + TruncateTail(outTxt, 5000));
        }

        private static int RunPowerShellCapture(string args, string workDir, int timeoutMs, out string output)
        {
            var sb = new StringBuilder();
            var psi = new ProcessStartInfo("powershell.exe", args)
            {
                WorkingDirectory       = string.IsNullOrEmpty(workDir) ? Engine.CustomRoot : workDir,
                UseShellExecute        = false,
                CreateNoWindow         = true,
                RedirectStandardOutput = true,
                RedirectStandardError  = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding  = Encoding.UTF8
            };
            using (var p = Process.Start(psi))
            {
                p.OutputDataReceived += (s, ev) =>
                {
                    if (ev.Data != null && !Regex.IsMatch(ev.Data, @"^\[PROGRESS:\d+\]$"))
                        lock (sb) { sb.AppendLine(ev.Data); }
                };
                p.ErrorDataReceived += (s, ev) =>
                {
                    if (ev.Data != null && !ev.Data.StartsWith("#< CLIXML") && !ev.Data.StartsWith("<Objs "))
                        lock (sb) { sb.AppendLine("[ERR] " + ev.Data); }
                };
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                if (!p.WaitForExit(timeoutMs))
                {
                    try { p.Kill(); } catch { }
                    lock (sb) { sb.AppendLine("[TIMEOUT]"); }
                    output = sb.ToString();
                    return -1;
                }
                p.WaitForExit();
                output = sb.ToString();
                return p.ExitCode;
            }
        }

        private static string BuildFastDiagnosticsForAi(LocalStatus st)
        {
            var sb = new StringBuilder();
            sb.AppendLine(BuildCompactSystemSnapshot(st));
            sb.AppendLine();
            sb.AppendLine(ReadGpuRegistryState(st));
            sb.AppendLine();
            sb.AppendLine(ReadRecentWindowsEvents());
            sb.AppendLine();
            sb.AppendLine(ReadLatestInstallLogTail());
            return Engine.Sanitize(sb.ToString());
        }

        private static string ReadRecentWindowsEvents()
        {
            string ps = "$ProgressPreference='SilentlyContinue'; [Console]::OutputEncoding=[Text.Encoding]::UTF8; $since=(Get-Date).AddHours(-72); " +
                        "$sys=Get-WinEvent -FilterHashtable @{LogName='System';StartTime=$since;Level=1,2,3} -MaxEvents 120 -EA SilentlyContinue | " +
                        "Where-Object { $_.ProviderName -match 'Display|amd|WHEA|BugCheck|Kernel-Power|nvlddmkm|PCI|DXGKrnl' } | Select-Object -First 25; " +
                        "Write-Output '=== SYSTEM GPU/WHEA/POWER EVENTS (72h) ==='; " +
                        "foreach($e in $sys){ $m=($e.Message -replace '\\s+',' '); Write-Output ('['+$e.TimeCreated.ToString('MM-dd HH:mm')+'] '+$e.ProviderName+' ID='+$e.Id+' Lvl='+$e.LevelDisplayName+' : '+$m.Substring(0,[Math]::Min(220,$m.Length))) }; " +
                        "$app=Get-WinEvent -FilterHashtable @{LogName='Application';StartTime=$since;Level=1,2} -MaxEvents 80 -EA SilentlyContinue | " +
                        "Where-Object { $_.ProviderName -match 'Application Error|Application Hang|Windows Error Reporting' } | Select-Object -First 15; " +
                        "Write-Output '=== APPLICATION CRASHES/HANGS (72h) ==='; " +
                        "foreach($e in $app){ $m=($e.Message -replace '\\s+',' '); Write-Output ('['+$e.TimeCreated.ToString('MM-dd HH:mm')+'] '+$e.ProviderName+' ID='+$e.Id+' : '+$m.Substring(0,[Math]::Min(240,$m.Length))) }";
            string enc = Convert.ToBase64String(Encoding.Unicode.GetBytes(ps));
            string outTxt;
            RunPowerShellCapture("-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + enc, Engine.CustomRoot, 20000, out outTxt);
            return string.IsNullOrWhiteSpace(outTxt) ? "Критических событий за последние 72 часа не найдено." : TruncateTail(outTxt, 9000);
        }

        private static string ReadLatestInstallLogTail()
        {
            var candidates = new List<FileInfo>();
            string[] dirs = {
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Path.Combine(Engine.CustomRoot, "Logs")
            };
            foreach (var d in dirs)
            {
                if (string.IsNullOrEmpty(d) || !Directory.Exists(d)) continue;
                try
                {
                    foreach (var f in Directory.GetFiles(d, "BC160_*Install*.log"))
                        candidates.Add(new FileInfo(f));
                }
                catch { }
            }
            if (candidates.Count == 0) return "Логи установки BC160_*Install*.log не найдены.";
            candidates.Sort((a, b) => b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc));
            var newest = candidates[0];
            string[] lines = File.ReadAllLines(newest.FullName, Encoding.UTF8);
            int start = Math.Max(0, lines.Length - 110);
            var sb = new StringBuilder();
            sb.AppendLine("=== " + newest.Name + " (" + newest.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss") + ") ===");
            string user = Environment.UserName;
            for (int i = start; i < lines.Length; i++)
            {
                string ln = lines[i];
                if (!string.IsNullOrEmpty(user) && ln.IndexOf(user, StringComparison.OrdinalIgnoreCase) >= 0)
                    ln = Regex.Replace(ln, Regex.Escape(user), "<USER>", RegexOptions.IgnoreCase);
                sb.AppendLine(ln);
            }
            return TruncateTail(sb.ToString(), 9000);
        }

        private static string ReadGpuRegistryState(LocalStatus st)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== BC-160 & WINDOWS GRAPHICS REGISTRY ===");
            if (st != null && !string.IsNullOrEmpty(st.BcKeyPath))
            {
                sb.AppendLine("--- SPPT & Tuning (Parsed Binary) ---");
                sb.AppendLine(SpptInspector.Inspect(st.BcKeyPath).FormatDetailedReport());
                sb.AppendLine("Key: HKLM\\" + st.BcKeyPath);
                try
                {
                    using (var k = Registry.LocalMachine.OpenSubKey(st.BcKeyPath))
                    {
                        if (k != null)
                        {
                            string[] prefixes = { "KMD_", "PP_", "Dal", "EnableUlps", "HighPerf", "DriverVersion", "ReleaseVersion", "RadeonSoftware", "FeatureScore", "DisableDrmdma", "DisableSdma", "DisableGfxCG", "DisableDynamicGfx", "DisableVCE", "DisableUVD" };
                            foreach (var vn in k.GetValueNames())
                            {
                                bool keep = false;
                                foreach (var pf in prefixes)
                                    if (vn.StartsWith(pf, StringComparison.OrdinalIgnoreCase)) { keep = true; break; }
                                if (!keep) continue;
                                object val = k.GetValue(vn);
                                if (val is byte[])
                                    sb.AppendLine("  " + vn + " = [byte[" + ((byte[])val).Length + "]]");
                                else
                                    sb.AppendLine("  " + vn + " = " + val);
                            }
                            using (var umd = k.OpenSubKey("UMD"))
                            {
                                if (umd != null)
                                {
                                    object sc = umd.GetValue("ShaderCache");
                                    if (sc is byte[]) sb.AppendLine("  UMD\\ShaderCache = " + BitConverter.ToString((byte[])sc));
                                }
                            }
                            using (var dxva = k.OpenSubKey(@"UMD\DXVA"))
                            {
                                if (dxva != null)
                                {
                                    object cpm = dxva.GetValue("Cm_EnableContextBasedPowerManagement");
                                    if (cpm != null) sb.AppendLine("  UMD\\DXVA\\Cm_EnableContextBasedPowerManagement = " + cpm);
                                }
                            }
                        }
                    }
                }
                catch (Exception ex) { sb.AppendLine("  [Reg err: " + ex.Message + "]"); }

                // Also inspect active KMD service flags (critical for v4.2.7 Hybrid SDMA / BackingStore!)
                string svcKey = @"SYSTEM\CurrentControlSet\Services\amduw23g-206915-0f6fb46c";
                try
                {
                    using (var sk = Registry.LocalMachine.OpenSubKey(svcKey))
                    {
                        if (sk != null)
                        {
                            sb.AppendLine("--- Active KMD Service (amduw23g-206915-0f6fb46c) ---");
                            string[] sNames = {
                                "KMD_BackingStoreMgrEnabled", "KMD_HybridGraphicsSupport", "KMD_HybridGraphicsLocalDisplaySupport",
                                "KMD_EnableMultiadapter", "KMD_EnableDceVmSupport", "KMD_EnableContextBasedPowerManagement",
                                "DisableDrmdmaPowerGating", "DisableDrmdmaMGCG", "DisableSdmaMGCG", "DisableSdmaMGLS",
                                "KMD_EnableSDMAPreemption", "KMD_EnableSdmaRefetchPageBugWA"
                            };
                            foreach (var sn in sNames)
                            {
                                object sv = sk.GetValue(sn);
                                if (sv != null) sb.AppendLine("  " + sn + " = " + sv);
                            }
                        }
                    }
                }
                catch { }
            }
            else
            {
                sb.AppendLine("BC-160 class key NOT FOUND.");
            }

            sb.AppendLine("--- DWM & GraphicsDrivers ---");
            AppendRegVal(sb, Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode");
            AppendRegVal(sb, Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "DisableOverlays");
            AppendRegVal(sb, Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode");
            AppendRegVal(sb, Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "TdrDelay");
            AppendRegVal(sb, Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "TdrDdiDelay");
            AppendRegVal(sb, Registry.CurrentUser,  @"Software\Microsoft\DirectX\UserGpuPreferences", "DirectXUserGlobalSettings");

            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences"))
                {
                    if (k != null)
                    {
                        var names = k.GetValueNames();
                        sb.AppendLine("--- UserGpuPreferences (" + names.Length + " entries, showing up to 20) ---");
                        int c = 0;
                        foreach (var n in names)
                        {
                            if (c++ >= 20) break;
                            sb.AppendLine("  " + n + " = " + k.GetValue(n));
                        }
                    }
                }
            }
            catch { }

            return sb.ToString();
        }

        private static void AppendRegVal(StringBuilder sb, RegistryKey root, string sub, string name)
        {
            try
            {
                using (var k = root.OpenSubKey(sub))
                {
                    object v = k != null ? k.GetValue(name) : null;
                    sb.AppendLine("  " + sub + "\\" + name + " = " + (v != null ? v.ToString() : "(not set)"));
                }
            }
            catch { }
        }

        private static string InspectGameFolder(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return "Путь к папке игры не указан. Попросите пользователя указать путь к папке с .exe игры.";
            path = path.Trim().Trim('"');
            if (File.Exists(path)) path = Path.GetDirectoryName(path);
            if (!Directory.Exists(path))
                return "Папка не найдена: " + path;

            string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            if (path.StartsWith(winDir, StringComparison.OrdinalIgnoreCase))
                return "Доступ к системной папке Windows запрещён.";

            var sb = new StringBuilder();
            sb.AppendLine("=== INSPECT GAME FOLDER: " + path + " ===");
            string[] patterns = {
                "*dxgi*.dll", "*version*.dll", "*d3d12*.dll", "*fidelityfx*.dll", "*fsr*.dll",
                "*optiscaler*", "*reshade*", "*sl.interposer*", "*cyboman*",
                "*EasyAntiCheat*", "*BattlEye*", "*vgk*", "*ACE-*", "config.ini", "*.exe"
            };
            var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var pat in patterns)
            {
                try
                {
                    foreach (var f in Directory.GetFiles(path, pat, SearchOption.TopDirectoryOnly))
                        found.Add(f);
                }
                catch { }
            }
            foreach (var sub in new[] { "EasyAntiCheat", "BattlEye", "plugins" })
            {
                string sd = Path.Combine(path, sub);
                if (Directory.Exists(sd)) sb.AppendLine("  [DIR] " + sub);
            }
            int count = 0;
            foreach (var f in found)
            {
                if (count++ >= 40) break;
                try
                {
                    var fi = new FileInfo(f);
                    var vi = FileVersionInfo.GetVersionInfo(f);
                    sb.AppendLine("  [FILE] " + fi.Name + " (" + (fi.Length / 1024) + " KB) | Ver=" + vi.FileVersion + " | Desc=" + vi.FileDescription);
                }
                catch { sb.AppendLine("  [FILE] " + Path.GetFileName(f)); }
            }

            string cfgIni = Path.Combine(path, "config.ini");
            if (File.Exists(cfgIni))
            {
                try
                {
                    string txt = File.ReadAllText(cfgIni, Encoding.UTF8);
                    sb.AppendLine("--- config.ini ---");
                    sb.AppendLine(txt.Length > 1500 ? txt.Substring(0, 1500) : txt);
                }
                catch { }
            }

            string fsrJson = Path.Combine(Engine.CustomRoot, "fsr4_games.json");
            if (File.Exists(fsrJson))
            {
                try
                {
                    string fj = File.ReadAllText(fsrJson, Encoding.UTF8);
                    sb.AppendLine("--- fsr4_games.json ---");
                    sb.AppendLine(fj.Length > 1500 ? fj.Substring(0, 1500) : fj);
                }
                catch { }
            }
            return sb.ToString();
        }

        private static string ReadSpptAndLiveInfo(LocalStatus st)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== BC-160 FULL SPPT / TUNING / POWER TELEMETRY ===");
            string keyPath = (st != null && !string.IsNullOrEmpty(st.BcKeyPath)) ? st.BcKeyPath : ("SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e968-e325-11ce-bfc1-08002be10318}\\" + Engine.FindBc160ClassIndex());
            sb.AppendLine(SpptInspector.Inspect(keyPath).FormatDetailedReport());
            sb.AppendLine();
            sb.AppendLine("--- Active Power Plan & GPU Counters ---");
            try
            {
                string outPwr;
                RunPowerShellCapture("-NoProfile -Command \"powercfg /getactivescheme\"", Engine.CustomRoot, 6000, out outPwr);
                if (!string.IsNullOrWhiteSpace(outPwr)) sb.AppendLine("  " + outPwr.Trim());
            }
            catch { }
            try
            {
                string outGpu;
                RunPowerShellCapture("-NoProfile -Command \"$ProgressPreference='SilentlyContinue'; $mem=(Get-Counter '\\GPU Adapter Memory(*)\\Dedicated Usage' -EA 0).CounterSamples | ?{$_.CookedValue -gt 0} | Select -First 4; foreach($m in $mem){ '{0} = {1:N1} MB' -f $m.InstanceName, ($m.CookedValue/1MB) }\"", Engine.CustomRoot, 8000, out outGpu);
                if (!string.IsNullOrWhiteSpace(outGpu)) sb.AppendLine(outGpu.TrimEnd());
            }
            catch { }
            sb.AppendLine("--- Full Hardware ---");
            AppendSystemHardwareSummary(sb);
            return sb.ToString();
        }

        private static string ApplySpptProfileDirectOrPs(string prof, string guiAction, LocalStatus st, string psLang, out bool ok)
        {
            ok = false;
            string ps1 = Engine.FindInstallerScript(st);
            if (!string.IsNullOrEmpty(ps1))
                return RunGuiAction(guiAction, st, psLang, out ok);

            // Direct registry fallback when installer pack folder was removed/moved
            string keyIdx = (st != null && !string.IsNullOrEmpty(st.BcKeyIndex)) ? st.BcKeyIndex : Engine.FindBc160ClassIndex();
            if (string.IsNullOrEmpty(keyIdx)) return "BC-160 не найдена в реестре.";
            string regPath = Engine.ClassRegSub + "\\" + keyIdx;
            if (prof == "none" || prof == "vbios")
            {
                using (var k = Registry.LocalMachine.OpenSubKey(regPath, true))
                {
                    if (k != null) k.DeleteValue("PP_PhmSoftPowerPlayTable", false);
                }
                ok = true;
                return "Профиль SPPT удалён (чистый VBIOS). Перезагрузите ПК для применения.";
            }
            string fileName = (prof == "undervolt" || prof == "uv" || prof == "850") ? "bc160_undervolt_sppt.bin"
                            : ((prof == "oc" || prof == "overclock") ? "bc160_stock_unlock_sppt.bin" : "bc160_safe_stock_sppt.bin");
            string binPath = FindExistingPath(
                Path.Combine(Engine.CustomRoot, "SPPT\\" + fileName),
                st != null && !string.IsNullOrEmpty(st.InstallDir) ? Path.Combine(st.InstallDir, @"Data\Adrenalin_26.12.1\OD8_Bridge\" + fileName) : "");
            if (string.IsNullOrEmpty(binPath)) return "Не найден файл SPPT: " + fileName;
            byte[] data = File.ReadAllBytes(binPath);
            using (var k = Registry.LocalMachine.OpenSubKey(regPath, true))
            {
                if (k == null) return "Нет доступа к ключу реестра BC-160.";
                k.SetValue("PP_PhmSoftPowerPlayTable", data, RegistryValueKind.Binary);
            }
            ok = true;
            return "Записан профиль SPPT (" + fileName + ", " + data.Length + " B). Перезагрузите ПК для применения!";
        }

        private static string ClearShaderCaches()
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string userProf = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string[] dirs = {
                Path.Combine(localApp, @"AMD\DxCache"),
                Path.Combine(localApp, @"AMD\GLCache"),
                Path.Combine(localApp, @"AMD\VkCache"),
                Path.Combine(localApp, @"D3DSCache"),
                Path.Combine(userProf, @"AppData\LocalLow\AMD\DxCache"),
                Path.Combine(userProf, @"AppData\LocalLow\AMD\GLCache"),
                Path.Combine(userProf, @"AppData\LocalLow\AMD\VkCache")
            };
            int deleted = 0, skipped = 0;
            long freedBytes = 0;
            foreach (var d in dirs)
            {
                if (!Directory.Exists(d)) continue;
                foreach (var f in Directory.GetFiles(d, "*", SearchOption.AllDirectories))
                {
                    try
                    {
                        long len = new FileInfo(f).Length;
                        File.Delete(f);
                        deleted++;
                        freedBytes += len;
                    }
                    catch { skipped++; }
                }
            }
            return string.Format("Очистка кэша шейдеров завершена: удалено файлов={0}, освобождено {1:0.0} МБ (занято={2}).", deleted, freedBytes / (1024.0 * 1024.0), skipped);
        }

        private static string RestartBc160PnpDevice(out bool ok)
        {
            ok = false;
            string pnpId = "";
            using (var s = new ManagementObjectSearcher("SELECT PNPDeviceID FROM Win32_VideoController WHERE PNPDeviceID LIKE '%VEN_1002&DEV_7360%'"))
            {
                foreach (ManagementObject mo in s.Get())
                {
                    pnpId = mo["PNPDeviceID"] != null ? mo["PNPDeviceID"].ToString() : "";
                    if (!string.IsNullOrEmpty(pnpId)) break;
                }
            }
            if (string.IsNullOrEmpty(pnpId))
            {
                using (var s = new ManagementObjectSearcher("SELECT DeviceID FROM Win32_PnPEntity WHERE DeviceID LIKE '%VEN_1002&DEV_7360%'"))
                {
                    foreach (ManagementObject mo in s.Get())
                    {
                        pnpId = mo["DeviceID"] != null ? mo["DeviceID"].ToString() : "";
                        if (!string.IsNullOrEmpty(pnpId)) break;
                    }
                }
            }
            if (string.IsNullOrEmpty(pnpId))
                return "Устройство AMD BC-160 (VEN_1002&DEV_7360) не найдено в PnP.";

            string pnpExe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "pnputil.exe");
            var psi = new ProcessStartInfo(pnpExe, "/restart-device \"" + pnpId + "\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using (var p = Process.Start(psi))
            {
                string o = p.StandardOutput.ReadToEnd() + "\r\n" + p.StandardError.ReadToEnd();
                p.WaitForExit(20000);
                ok = (p.ExitCode == 0);
                return "pnputil /restart-device " + pnpId + " -> ExitCode=" + p.ExitCode + "\r\n" + o.Trim();
            }
        }

        private static string SetGameHighPerfPreference(string exePath, out bool ok)
        {
            ok = false;
            if (string.IsNullOrWhiteSpace(exePath) || !exePath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(exePath))
                return "Файл игры не найден или не является .exe: " + exePath;
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences"))
            {
                if (k == null) return "Не удалось открыть ключ UserGpuPreferences.";
                k.SetValue(exePath, "GpuPreference=2;", RegistryValueKind.String);
            }
            ok = true;
            return "Для " + Path.GetFileName(exePath) + " назначена высокая производительность (AMD BC-160).";
        }

        private static string CompactDiagnosticForAi(string full, int maxChars)
        {
            if (string.IsNullOrEmpty(full)) return "";
            if (full.Length <= maxChars) return full;
            int headLen = (int)(maxChars * 0.65);
            int tailLen = maxChars - headLen - 120;
            return full.Substring(0, headLen) + "\r\n\r\n...[MIDDLE TRUNCATED — FULL LOG ATTACHED ON ESCALATION]...\r\n\r\n" + full.Substring(full.Length - tailLen);
        }

        private static string TruncateTail(string s, int maxChars)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.Length <= maxChars) return s;
            return "...[truncated]\r\n" + s.Substring(s.Length - maxChars);
        }

        private static string GetArgStr(Dictionary<string, object> args, string key)
        {
            if (args == null || !args.ContainsKey(key) || args[key] == null) return "";
            return args[key].ToString();
        }

        private static string FindExistingPath(params string[] paths)
        {
            foreach (var p in paths)
                if (!string.IsNullOrEmpty(p) && File.Exists(p)) return p;
            return "";
        }
    }
}
