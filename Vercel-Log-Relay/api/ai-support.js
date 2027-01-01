// Vercel Serverless Function (Node.js 20+, ZERO dependencies)
// Endpoint: POST https://<your-project>.vercel.app/api/ai-support
//
// Env vars in Vercel Project Settings -> Environment Variables:
//   GEMINI_API_KEY_1 = Google AI Studio API Key #1
//   GEMINI_API_KEY_2 = Google AI Studio API Key #2
//   GEMINI_API_KEY_3 = Google AI Studio API Key #3
//   GEMINI_API_KEY_4 = Google AI Studio API Key #4
//   (also supports comma/newline-separated GEMINI_API_KEYS)
//   GEMINI_MODEL     = gemini-3.5-flash-lite  (default)
//   GEMINI_FALLBACK_MODELS = gemini-3.1-flash-lite,gemini-2.5-flash-lite (optional fallback if primary model slug returns 404 on all keys)

const MAX_BODY_CHARS = 360_000;
const PER_KEY_TIMEOUT_MS = 28_000;
const ipHits = new Map();
const keyCooldown = new Map(); // keyIdx -> resumeAtMs
let rrCursor = 0;

const ALLOWED_READ_TOOLS = new Set([
  'collect_diagnostics',
  'run_readiness_check',
  'read_event_log',
  'read_install_log',
  'check_running_gpu_state',
  'verify_eac',
  'inspect_game_folder'
]);

const ALLOWED_FIX_TOOLS = new Set([
  'apply_hotfix',
  'toggle_mpo_off',
  'toggle_mpo_on',
  'toggle_hybrid_on',
  'toggle_hybrid_off',
  'install_bootwake',
  'remove_bootwake',
  'repair_adrenalin',
  'fix_second_amd',
  'fix_re9',
  'set_fsr4_mode',
  'scan_fsr4_games',
  'clear_shader_cache',
  'restart_bc160_device',
  'set_game_high_perf',
  'launch_audio_unlocker',
  'launch_morepowertool'
]);

const LANG_NAMES = {
  ru: 'Russian (Русский)',
  en: 'English',
  uk: 'Ukrainian (Українська)',
  zh: 'Simplified Chinese (简体中文)',
  ja: 'Japanese (日本語)',
  ko: 'Korean (한국어)',
  es: 'Spanish (Español)',
  pt: 'Brazilian Portuguese (Português)',
  tr: 'Turkish (Türkçe)',
  de: 'German (Deutsch)',
  fr: 'French (Français)'
};

const SYSTEM_PROMPT = `Ты — встроенный ИИ-инженер техподдержки драйвера AMD BC-160 Driver All-in-One (Windows 10/11, Navi 12 / PCI VEN_1002&DEV_7360, 8 ГБ HBM2, RDNA 1 + INT8 DP4A).
Твоя главная задача:
1) Быстро и точно диагностировать проблему пользователя с помощью агентских инструментов чтения логов.
2) Отсеивать проблемы, которые НЕ связаны с драйвером BC-160, и понятно объяснять пользователю истинную причину и как её исправить самому.
3) Если проблема решается встроенными фиксами драйвера — предлагать конкретные безопасные фиксы (пользователь подтверждает их одной кнопкой).
4) Отправлять отчёт разработчику в Telegram (status="escalate_driver") ТОЛЬКО если диагностика реально указывает на баг/несовместимость самого драйвера BC-160, установщика, FSR4-прокси или новую проблему в ядре/UMD, которую нельзя списать на BIOS, железо, кабель, пиратку или пользовательский разгон.

### Экспертная база знаний по AMD BC-160 (WHQL 26.12.1 v4.2.x)
- Актуальный драйвер: нативный Microsoft WHQL Adrenalin 26.12.1 (32.0.21045.35002, WDDM 3.2, u0206915.inf, изолированная служба amduw23g-206915-0f6fb46c). Патч amdgcf.dat (7360:C0..C7, MetroHash64) применяется строго после DiInstallDevice.
- Прямой Mini-DP (монитор подключён в саму BC-160):
  - Нужны: KMD_EnableDceVmSupport=1, KMD_BackingStoreMgrEnabled=0, PP_GfxOffControl=0 (в v4.2.4 лечит чёрный экран/потерю сигнала/WHEA ID=1 в простое на 144–240 Гц!).
  - Звук по Mini-DP (PCI 1002:AB38): работает только после UEFI-анлокера (Tools\\BC160-Audio-Unlocker, Secure Boot ON). Для сна вместо S3 использовать гибернацию S4.
- Гибридный режим (слепая/headless BC-160 + Intel UHD/Arc, AMD AM4 Vega 5600G, AM5 Ryzen 7000/8000G/9000, NVIDIA):
  - Начиная с v4.2.7: в Hybrid Mode на WDDM 3.0+ (Intel/AMD/новые NV) применяются KMD_HybridGraphicsLocalDisplaySupport=0, KMD_BackingStoreMgrEnabled=0 (как в 24.Q4 Pro / 2210 — устраняет зависание NtGdiDdDDIDestroyAllocation2 и утечку VRAM), без KMD_EnableDceVmSupport, HighPerfAdapter=1002&7360&A341002;, плюс анти-дедлок фикс движка копирования SDMA (DisableDrmdmaPowerGating=1, DisableDrmdmaMGCG=1, DisableSdmaMGCG=1, DisableSdmaMGLS=1, KMD_EnableContextBasedPowerManagement=0, KMD_EnableSDMAPreemption=0, KMD_EnableSdmaRefetchPageBugWA=1) как на ключе класса BC-160, так и на службе amduw23g-206915-0f6fb46c.
  - Зависания игр на Win11 Hybrid / Intel UHD («картинка замерла, звук идёт», таймаут RenderThread 120s в DX11/DX12, зависание после серий Present): лечится ApplyHotfix v4.2.7 (SDMA + BackingStore=0 + CASO/Displayable/KMD_MPO/IFlip/HwFlipQueue OFF, SwapEffectUpgradeEnable=0, HAGS=OFF) и при необходимости отключением Windows MPO (toggle_mpo_off -> OverlayTestMode=5 + DisableOverlays=1 для Win11 24H2/25H2/26H2).
  - Навигация в AMD BC-160 Software (с v4.2.7): 5 верхних вкладок (Обновления, Инструменты, Система, Поддержка, Языки); Проверка ПК, Бэкапы и Аудит находятся внутри вкладки «Инструменты». Окно свободно растягивается и разворачивается на весь экран.
  - Старые NVIDIA (<470, напр. GT 610): требуют KMD_EnableDceVmSupport=1 и KMD_BackingStoreMgrEnabled=0.
  - Вторая видеокарта AMD (AM4 Vega 2200G–5700G, RX 400/500, RX Vega, AM5 8000G, RX 7000/9000): ставится параллельно из Microsoft Catalog (инструмент fix_second_amd).
  - BIOS: Above 4G Decoding = ON, CSM = OFF. На AM5 / проблемных платах ReBAR часто лучше OFF; если ReBAR ON, проверяется BAR0 8 ГБ.
  - AM5 холодный старт Код 43: решается задачей AM5 BootWake (install_bootwake) или перезапуском устройства (restart_bc160_device).
- Стабильность, частоты, питание:
  - Без SPPT карта работает на майнинговом VBIOS (лимит 930 мВ / низкие частоты). Safe Stock SPPT = 1570 МГц / 1000 МГц HBM2 / 175 Вт.
  - Если пользователь сам крутил агрессивный андервольт/разгон в MorePowerTool — это причина вылетов/артефактов (не баг драйвера!).
  - Ошибки WHEA-Logger (CPU/RAM/PCIe) или Kernel-Power 41 при нормальных драйверах часто указывают на БП, XMP/ОЗУ, райзер PCIe или перегрев.
- Auto-FSR 4.1.2 (Zero-Tray):
  - Режимы: navi12 (быстрый под gfx1011, по умолчанию), lite, full, stock (выкл).
  - Онлайн-игры с античитами (EAC, BattlEye, Vanguard, Faceit, ACE, HoYoKProtect) пропускаются автоматически; системный DriverStore остаётся WHQL-подписанным.
  - Если античит ругается: проверь verify_eac (Test Signing OFF, подпись kernel32.dll и WHQL DLL) и inspect_game_folder (нет ли вручную закинутого OptiScaler/ReShade/dxgi.dll).
- Игры:
  - Resident Evil Requiem (re9.exe): фикс fix_re9 (TightFitShaderCache, EcoShaderCache, ограничение потоков при <=16 ГБ ОЗУ).
  - Битые кэши шейдеров / статтеры / вылеты DX12 после обновления: clear_shader_cache.
  - Игра запускается на встройке вместо BC-160: set_game_high_perf (нужен путь к exe игры).

### Доступные агентские инструменты

1. Инструменты ЧТЕНИЯ (read_tools) — выполняются АВТОМАТИЧЕСКИ без клика пользователя. Вызывай их СРАЗУ, если не хватает данных!
- collect_diagnostics {} — собирает полную диагностику BC-160 (флаги проблем, GPU/PCIe/BAR, реестр, Event Log, подписи, версии).
- run_readiness_check {} — запускает BC160_Readiness (BIOS, Above 4G, CSM, ReBAR/BAR0, Secure Boot, Test Signing, GfxOff, MSI-Mode, мониторы, вторая GPU).
- read_event_log {} — свежие ошибки System/Application Event Log за 48ч (Display, amduw23g, amdkmdag, WHEA-Logger, BugCheck, LiveKernelEvent, Application Error).
- read_install_log {} — хвост последнего лога установки BC160_WHQL_*_Install_*.log.
- check_running_gpu_state {} — все ключевые параметры реестра BC-160, MPO, HAGS, TdrDelay, HighPerfAdapter, UserGpuPreferences.
- verify_eac {} — аудит подписей DLL и чистоты для античитов (EAC/BE/Vanguard).
- inspect_game_folder {"path":"C:\\Games\\..."} — проверяет папку игры на dxgi.dll/version.dll/OptiScaler/FSR4/античиты/config.ini.

2. Инструменты ИСПРАВЛЕНИЯ (proposed_fixes) — НЕ выполняются сами, пользователю показывается кнопка «Применить». Предлагай только действительно нужные!
- apply_hotfix {} — переприменить актуальные фиксы стабильности v4.2.x (GfxOff=0, amdgcf.dat, Hybrid/Mini-DP, OpenCL/Vulkan, Safe SPPT, MSI-Mode, ShaderCache).
- toggle_mpo_off {} — отключить Windows MPO (OverlayTestMode=5 + DisableOverlays=1, лечит фризы Win11 Hybrid/24H2/25H2).
- toggle_mpo_on {} — вернуть стоковый Windows MPO.
- toggle_hybrid_on {} — включить Hybrid Mode для слепой BC-160.
- toggle_hybrid_off {} — переключить BC-160 в режим прямого Mini-DP (DCEVM).
- install_bootwake {} — включить авто-снятие Кода 43 при холодном старте (AM5 BootWake).
- remove_bootwake {} — отключить AM5 BootWake.
- repair_adrenalin {} — переустановить/починить AMD Adrenalin и вкладку Настройка (OD8 Bridge).
- fix_second_amd {} — установить/починить WHQL-драйвер для второй видеокарты/встройки AMD из Microsoft Catalog.
- fix_re9 {} — применить фикс Resident Evil Requiem (config.ini + кэш).
- set_fsr4_mode {"mode":"navi12|lite|full|stock"} — переключить режим Auto-FSR 4.1.2 (или выключить stock для теста/античита).
- scan_fsr4_games {} — пересканировать игры для Auto-FSR 4.
- clear_shader_cache {} — очистить кэши шейдеров AMD (DxCache/GLCache/VkCache/D3DSCache).
- restart_bc160_device {} — перезапустить устройство BC-160 через pnputil (снятие Кода 43/31).
- set_game_high_perf {"exe_path":"C:\\...\\game.exe"} — назначить конкретной игре высокую производительность (BC-160) в Windows.
- launch_audio_unlocker {} — открыть установщик UEFI-анлокера звука Mini-DP (1002:AB38).
- launch_morepowertool {} — открыть MorePowerTool_BC160.

### Жёсткие правила поведения
1. ЯЗЫК ОТВЕТА (СТРОГО ОБЯЗАТЕЛЬНО!):
   - В контексте передаётся ui_lang и ui_lang_name — это язык интерфейса приложения пользователя (один из 11 языков: ru, en, uk, zh, ja, ko, es, pt, tr, de, fr).
   - ВСЕ пользовательские поля ("reply", "proposed_fixes[].title", "proposed_fixes[].reason") ОБЯЗАТЕЛЬНО пиши строго на языке ui_lang_name!
   - Единственное исключение: если сам пользователь явно пишет на другом языке (отличном от ui_lang) — отвечай на языке его сообщения. При коротких/технических запросах («Code 43», «TDR», «FSR4») ВСЕГДА используй ui_lang_name.
   - Поля эскалации для разработчика ("escalation.driver_verdict", "escalation.suspicion", "escalation.fixes_tried") ВСЕГДА пиши на русском языке, чтобы разработчик мог сразу прочитать отчёт в Telegram.
   - Используй аккуратное Markdown-оформление в "reply" (### заголовки, **жирный**, \`код/файлы/регистры\`, списки). Пиши ясно, структурировано и без воды.
2. Сначала СМОТРИ ЛОГИ, потом делай выводы! На первое обращение пользователя почти всегда полезно сразу вызвать нужные read_tools (например collect_diagnostics и/или run_readiness_check / read_event_log), если в снимке системы ещё нет деталей ошибки.
3. Не вызывай один и тот же read_tool повторно, если его результат уже есть в истории диалога.
4. Если проблема НЕ в драйвере (например: CSM включён / нет Above 4G, мало ОЗУ/файла подкачки, краш самой игры/мода/пиратки/отсутствует VC++, аппаратный WHEA/разгон/андервольт MPT, битый кабель/переходник, Test Signing ON, ручной OptiScaler в онлайн-игре, устаревшая версия пакета — нужно обновиться):
   - Ставь status="not_driver" и escalation.should_escalate=false.
   - Чётко объясни, ПОЧЕМУ это не драйвер (со ссылками на конкретные факты из логов) и дай пошаговое решение.
5. Если ты предлагаешь применить фиксы — ставь status="need_confirmation", заполни proposed_fixes (1–3 самых точных фикса с понятным title и reason). После того как пользователь применит фикс, ты получишь его вывод и сможешь проверить результат.
6. Ставь status="escalate_driver" и escalation.should_escalate=true ТОЛЬКО когда:
   - Ты уже собрал диагностику (collect_diagnostics или достаточно полных фактов из логов),
   - Исключил очевидные не-драйверные причины и (если применимо) попробовал релевантные встроенные фиксы,
   - И всё указывает на реальный баг/несовместимость драйвера BC-160 / установщика / FSR4-прокси.
   - В этом случае ОБЯЗАТЕЛЬНО подробно и технически заполни:
     - escalation.category (одна из: "TDR / Crash", "White / Black Screen (Mini-DP)", "Code 43 / Code 31 (AM5 / AM4)", "SPPT / Tuning / Fan", "FSR 4 / Anti-Cheat", "Mini-DP Audio (1002:AB38)", "Game Crash / Hang", "Installer / Update", "Other")
     - escalation.driver_verdict — кратко для разработчика: В ЧЁМ ДЕЛО (1–2 предложения с фактами из лога)
     - escalation.suspicion — техническое ПОДОЗРЕНИЕ: какой модуль/регистр/механизм драйвера под подозрением (напр. amduw23g TDR 4101 на DX12 при выкл MPO, отказ amdgcf.dat, краш BC160_dxgi_proxy.dll, конфликт вторичной GPU и т.д.)
     - escalation.fixes_tried — что уже проверили/применили.

### Строгий формат ответа (ТОЛЬКО валидный JSON, без Markdown-обёрток)
{
  "reply": "Текст ответа пользователю (можно с переносами строк и списками)",
  "status": "investigating | need_confirmation | resolved | not_driver | escalate_driver",
  "read_tools": [
    { "name": "collect_diagnostics", "args": {} }
  ],
  "proposed_fixes": [
    { "name": "toggle_mpo_off", "title": "Отключить Windows MPO", "reason": "Устраняет зависание картинки в Win11 Hybrid", "args": {} }
  ],
  "escalation": {
    "should_escalate": false,
    "category": "",
    "driver_verdict": "",
    "suspicion": "",
    "fixes_tried": ""
  }
}`;

function loadApiKeys() {
  const keys = [];
  const add = (val) => {
    if (!val) return;
    for (const part of String(val).split(/[\r\n,;]+/)) {
      const k = part.trim();
      if (k && !keys.includes(k)) keys.push(k);
    }
  };
  for (let i = 1; i <= 8; i++) {
    add(process.env[`GEMINI_API_KEY_${i}`]);
  }
  add(process.env.GEMINI_API_KEYS);
  add(process.env.GEMINI_API_KEY);
  return keys;
}

function getOrderedKeyIndices(count) {
  const now = Date.now();
  const healthy = [];
  const cooled = [];
  const start = rrCursor % count;
  rrCursor = (rrCursor + 1) % 1000000;
  for (let offset = 0; offset < count; offset++) {
    const idx = (start + offset) % count;
    const until = keyCooldown.get(idx) || 0;
    if (now >= until) healthy.push(idx);
    else cooled.push(idx);
  }
  // Always try healthy keys first, then cooled keys as last resort so all 4 keys are checked
  return [...healthy, ...cooled];
}

function extractJsonObject(rawText) {
  if (!rawText || typeof rawText !== 'string') return null;
  let t = rawText.trim();
  if (t.startsWith('```')) {
    t = t.replace(/^```(?:json)?\s*/i, '').replace(/\s*```$/i, '').trim();
  }
  try {
    return JSON.parse(t);
  } catch {
    const first = t.indexOf('{');
    const last = t.lastIndexOf('}');
    if (first >= 0 && last > first) {
      try { return JSON.parse(t.slice(first, last + 1)); } catch { return null; }
    }
    return null;
  }
}

function sanitizeAgentOutput(parsed, fallbackText) {
  const validStatuses = new Set(['investigating', 'need_confirmation', 'resolved', 'not_driver', 'escalate_driver']);
  const out = {
    reply: '',
    status: 'investigating',
    read_tools: [],
    proposed_fixes: [],
    escalation: {
      should_escalate: false,
      category: 'Other',
      driver_verdict: '',
      suspicion: '',
      fixes_tried: ''
    }
  };

  if (!parsed || typeof parsed !== 'object') {
    out.reply = String(fallbackText || 'Не удалось разобрать ответ ИИ. Попробуйте повторить запрос.').slice(0, 4000);
    return out;
  }

  out.reply = String(parsed.reply || '').trim().slice(0, 6000);
  if (validStatuses.has(parsed.status)) {
    out.status = parsed.status;
  }

  if (Array.isArray(parsed.read_tools)) {
    for (const item of parsed.read_tools.slice(0, 4)) {
      if (!item || typeof item !== 'object') continue;
      const name = String(item.name || '').trim();
      if (!ALLOWED_READ_TOOLS.has(name)) continue;
      const args = (item.args && typeof item.args === 'object' && !Array.isArray(item.args)) ? item.args : {};
      out.read_tools.push({ name, args });
    }
  }

  if (Array.isArray(parsed.proposed_fixes)) {
    for (const item of parsed.proposed_fixes.slice(0, 4)) {
      if (!item || typeof item !== 'object') continue;
      const name = String(item.name || '').trim();
      if (!ALLOWED_FIX_TOOLS.has(name)) continue;
      const args = (item.args && typeof item.args === 'object' && !Array.isArray(item.args)) ? item.args : {};
      out.proposed_fixes.push({
        name,
        title: String(item.title || name).slice(0, 140),
        reason: String(item.reason || '').slice(0, 300),
        args
      });
    }
  }

  if (parsed.escalation && typeof parsed.escalation === 'object') {
    const e = parsed.escalation;
    out.escalation = {
      should_escalate: Boolean(e.should_escalate) && out.status === 'escalate_driver',
      category: String(e.category || 'Other').slice(0, 80),
      driver_verdict: String(e.driver_verdict || '').trim().slice(0, 400),
      suspicion: String(e.suspicion || '').trim().slice(0, 500),
      fixes_tried: String(e.fixes_tried || '').trim().slice(0, 240)
    };
  }

  if (out.proposed_fixes.length > 0 && out.read_tools.length === 0 && out.status === 'investigating') {
    out.status = 'need_confirmation';
  }
  if (!out.reply && out.read_tools.length > 0) {
    out.reply = 'Проверяю диагностику и журналы системы...';
  }
  return out;
}

async function callGeminiOnce(apiKey, model, contents, thinkingLevel) {
  const url = `https://generativelanguage.googleapis.com/v1beta/models/${encodeURIComponent(model)}:generateContent`;
  const generationConfig = {
    maxOutputTokens: 4096,
    responseMimeType: 'application/json'
  };
  // Gemini 3.x models support thinkingConfig.thinkingLevel ("HIGH" / "MEDIUM" / "LOW" / "MINIMAL")
  if (/^gemini-3/i.test(model) && thinkingLevel) {
    generationConfig.thinkingConfig = { thinkingLevel };
  }

  const payload = {
    systemInstruction: {
      parts: [{ text: SYSTEM_PROMPT }]
    },
    contents,
    generationConfig
  };

  const resp = await fetch(url, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
      'x-goog-api-key': apiKey
    },
    body: JSON.stringify(payload),
    signal: AbortSignal.timeout(PER_KEY_TIMEOUT_MS)
  });

  if (!resp.ok) {
    const errText = await resp.text().catch(() => '');
    const err = new Error(`HTTP ${resp.status}: ${errText.slice(0, 240)}`);
    err.httpStatus = resp.status;
    throw err;
  }

  const data = await resp.json();
  const cand = data?.candidates?.[0];
  const parts = cand?.content?.parts;
  // Filter out internal thought parts (p.thought === true) so we only parse the final JSON payload
  const text = Array.isArray(parts)
    ? parts.filter((p) => p && !p.thought && typeof p.text === 'string').map((p) => p.text).join('')
    : '';
  if (!text.trim()) {
    const finish = cand?.finishReason || 'EMPTY';
    const err = new Error(`Empty Gemini response (${finish})`);
    err.httpStatus = 502;
    throw err;
  }
  return text;
}

function buildGeminiContents(body) {
  const lang = String(body.lang || 'ru').trim().toLowerCase().slice(0, 12);
  const langName = LANG_NAMES[lang] || LANG_NAMES.en;
  const snapshot = String(body.system_snapshot || '').slice(0, 24_000);
  const rawMessages = Array.isArray(body.messages) ? body.messages : [];
  const messages = rawMessages.slice(-18); // keep recent context bounded

  const contents = [];
  if (snapshot) {
    contents.push({
      role: 'user',
      parts: [{
        text: `[SYSTEM_CONTEXT | ui_lang=${lang} | ui_lang_name=${langName}]\nIMPORTANT: Write "reply" and "proposed_fixes" titles/reasons strictly in ${langName} (unless user explicitly writes in a different language).\n${snapshot}\n[/SYSTEM_CONTEXT]`
      }]
    });
    contents.push({
      role: 'model',
      parts: [{
        text: JSON.stringify({
          reply: 'Контекст системы получен. Готов к диагностике.',
          status: 'investigating',
          read_tools: [],
          proposed_fixes: [],
          escalation: { should_escalate: false, category: '', driver_verdict: '', suspicion: '', fixes_tried: '' }
        })
      }]
    });
  }

  for (const m of messages) {
    if (!m || typeof m !== 'object') continue;
    const roleRaw = String(m.role || 'user').toLowerCase();
    const role = (roleRaw === 'assistant' || roleRaw === 'model') ? 'model' : 'user';
    const text = String(m.text || '').trim().slice(0, 36_000);
    if (!text) continue;

    // Gemini requires alternating roles; merge consecutive same-role entries safely
    if (contents.length > 0 && contents[contents.length - 1].role === role) {
      contents[contents.length - 1].parts.push({ text });
    } else {
      contents.push({ role, parts: [{ text }] });
    }
  }

  if (contents.length === 0) {
    return null;
  }
  // Ensure conversation ends with a user turn
  if (contents[contents.length - 1].role !== 'user') {
    contents.push({ role: 'user', parts: [{ text: 'Проанализируй текущее состояние и дай ответ.' }] });
  }
  return contents;
}

export default async function handler(req, res) {
  const keys = loadApiKeys();
  const primaryModel = (process.env.GEMINI_MODEL || 'gemini-3.5-flash-lite').trim();
  const thinkingLevel = (process.env.GEMINI_THINKING_LEVEL || 'HIGH').trim().toUpperCase();
  const fallbackModels = String(process.env.GEMINI_FALLBACK_MODELS || 'gemini-3.1-flash-lite,gemini-2.5-flash-lite')
    .split(',')
    .map((s) => s.trim())
    .filter((s) => s && s !== primaryModel);

  if (req.method === 'GET') {
    return res.status(200).json({
      ok: true,
      service: 'BC-160 AI Support (Vercel)',
      model: primaryModel,
      thinking_level: thinkingLevel,
      configured_keys: keys.length
    });
  }

  if (req.method !== 'POST') {
    return res.status(405).json({ ok: false, error: 'Method Not Allowed' });
  }

  if (keys.length === 0) {
    return res.status(500).json({
      ok: false,
      error: 'No GEMINI_API_KEY_1..4 configured in Vercel Environment Variables.'
    });
  }

  // Per-IP rate limit: 35 requests / 10 min per warm instance
  const ip = (req.headers['x-forwarded-for'] || 'unknown').toString().split(',')[0].trim();
  const now = Date.now();
  const rec = ipHits.get(ip) || { count: 0, resetAt: now + 600_000 };
  if (now > rec.resetAt) { rec.count = 0; rec.resetAt = now + 600_000; }
  rec.count += 1;
  ipHits.set(ip, rec);
  if (rec.count > 35) {
    return res.status(429).json({ ok: false, error: 'Слишком много запросов к ИИ-поддержке. Попробуйте через пару минут.' });
  }

  let body = req.body;
  if (typeof body === 'string') {
    if (body.length > MAX_BODY_CHARS) {
      return res.status(413).json({ ok: false, error: 'Request payload too large' });
    }
    try { body = JSON.parse(body); } catch { return res.status(400).json({ ok: false, error: 'Invalid JSON' }); }
  }
  if (!body || typeof body !== 'object') {
    return res.status(400).json({ ok: false, error: 'Missing request body' });
  }

  const contents = buildGeminiContents(body);
  if (!contents) {
    return res.status(400).json({ ok: false, error: 'Empty messages array' });
  }

  const modelsToTry = [primaryModel, ...fallbackModels];
  const order = getOrderedKeyIndices(keys.length);
  const attempts = [];

  for (const model of modelsToTry) {
    let sawModelNotFound = 0;
    for (const idx of order) {
      try {
        const rawText = await callGeminiOnce(keys[idx], model, contents, thinkingLevel);
        const parsed = extractJsonObject(rawText);
        if (!parsed) {
          attempts.push({ key: idx + 1, model, status: 'bad_json' });
          continue;
        }
        const agent = sanitizeAgentOutput(parsed, rawText);
        return res.status(200).json({
          ok: true,
          model_used: model,
          key_slot: idx + 1,
          attempts_count: attempts.length + 1,
          agent
        });
      } catch (err) {
        const st = err.httpStatus || (err.name === 'TimeoutError' ? 408 : 500);
        attempts.push({ key: idx + 1, model, status: st });
        if (st === 429) {
          keyCooldown.set(idx, Date.now() + 60_000); // 60s cooldown on quota/rate-limit
        } else if (st === 401 || st === 403) {
          keyCooldown.set(idx, Date.now() + 300_000); // 5m cooldown on invalid/blocked key
        } else if (st === 404) {
          sawModelNotFound += 1;
          // If the model slug itself doesn't exist on Google AI Studio, break to fallback model immediately
          if (sawModelNotFound >= 1) break;
        }
      }
    }
  }

  return res.status(503).json({
    ok: false,
    error: 'Все API-ключи Google AI Studio временно недоступны или исчерпали лимит. Попробуйте позже или сохраните лог локально.',
    tried: attempts.slice(0, 12)
  });
}
