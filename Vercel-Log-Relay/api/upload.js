// Vercel Serverless Function (Node.js 20+, ZERO dependencies)
// Endpoint: POST https://<your-project>.vercel.app/api/upload
// Env vars in Vercel Project Settings -> Environment Variables:
//   TG_BOT_TOKEN = bot token from @BotFather
//   TG_CHAT_ID   = your Telegram user ID or private group/channel ID

const MAX_CONTENT_LEN = 1_500_000; // ~1.5 MB text cap
const ipHits = new Map();

export default async function handler(req, res) {
  if (req.method === 'GET') {
    return res.status(200).json({ ok: true, service: 'BC-160 Log Relay (Vercel)' });
  }
  if (req.method !== 'POST') {
    return res.status(405).json({ error: 'Method Not Allowed' });
  }

  // Basic per-IP rate limit (5 uploads / 10 min per warm instance)
  const ip = (req.headers['x-forwarded-for'] || 'unknown').toString().split(',')[0].trim();
  const now = Date.now();
  const rec = ipHits.get(ip) || { count: 0, resetAt: now + 600_000 };
  if (now > rec.resetAt) { rec.count = 0; rec.resetAt = now + 600_000; }
  rec.count += 1;
  ipHits.set(ip, rec);
  if (rec.count > 5) {
    return res.status(429).json({ error: 'Too many reports. Try again in 10 minutes.' });
  }

  const botToken = process.env.TG_BOT_TOKEN;
  const chatId   = process.env.TG_CHAT_ID;
  if (!botToken || !chatId) {
    return res.status(500).json({ error: 'TG_BOT_TOKEN or TG_CHAT_ID is not set in Vercel Env Vars.' });
  }

  let body = req.body;
  if (typeof body === 'string') {
    try { body = JSON.parse(body); } catch { return res.status(400).json({ error: 'Invalid JSON' }); }
  }
  if (!body || typeof body !== 'object' || typeof body.content !== 'string' || !body.content.trim()) {
    return res.status(400).json({ error: 'Missing log content' });
  }
  if (body.content.length > MAX_CONTENT_LEN) {
    return res.status(413).json({ error: 'Log file too large' });
  }

  const source      = String(body.source      || 'manual').slice(0, 32);
  const category    = String(body.category    || 'Другое').slice(0, 80);
  const contact     = String(body.contact     || '(не указан)').slice(0, 64);
  const version     = String(body.version     || 'N/A').slice(0, 64);
  const kernel      = String(body.kernel      || 'N/A').slice(0, 64);
  const description = String(body.description || '(без описания)').slice(0, 500);
  const aiSummary   = String(body.ai_summary   || '').trim().slice(0, 400);
  const aiSuspicion = String(body.ai_suspicion || '').trim().slice(0, 500);
  const fixesTried  = String(body.fixes_tried  || '').trim().slice(0, 240);
  const rawName     = String(body.filename    || 'BC160_Report.txt').replace(/[^A-Za-z0-9._-]/g, '_');
  const fileName    = rawName.endsWith('.txt') ? rawName : (rawName + '.txt');

  const isAi = source === 'ai_support' || Boolean(aiSummary || aiSuspicion);

  let captionLines;
  if (isAi) {
    captionLines = [
      '[AI-TRIAGE] BC-160 Driver Bug Report',
      `Категория: ${category}`,
      `Пакет: ${version} | KMD: ${kernel}`,
      `Контакт: ${contact}`,
      `Жалоба: ${description.slice(0, 180)}`,
      aiSummary   ? `ИИ (в чём дело): ${aiSummary.slice(0, 240)}` : null,
      aiSuspicion ? `ИИ (подозрение): ${aiSuspicion.slice(0, 260)}` : null,
      fixesTried  ? `Пробовали: ${fixesTried.slice(0, 140)}` : null
    ].filter(Boolean);
  } else {
    captionLines = [
      'BC-160 Bug Report',
      `Категория: ${category}`,
      `Пакет: ${version} | KMD: ${kernel}`,
      `Контакт: ${contact}`,
      `Описание: ${description}`
    ];
  }
  const caption = captionLines.join('\n').slice(0, 1020);

  let finalContent = body.content;
  if (isAi && !finalContent.startsWith('=== AI SUPPORT TRIAGE')) {
    const aiHeader = [
      '================================================================================',
      '  AI SUPPORT TRIAGE SUMMARY (Gemini 3.5 Flash Lite)',
      '================================================================================',
      `Category    : ${category}`,
      `Contact     : ${contact}`,
      `Package/KMD : ${version} | ${kernel}`,
      `User Issue  : ${description}`,
      `AI Summary  : ${aiSummary || 'N/A'}`,
      `Suspicion   : ${aiSuspicion || 'N/A'}`,
      `Fixes Tried : ${fixesTried || 'None'}`,
      '================================================================================',
      ''
    ].join('\r\n');
    finalContent = aiHeader + finalContent;
  }

  const form = new FormData();
  form.append('chat_id', chatId);
  form.append('caption', caption);
  form.append('document', new Blob([finalContent], { type: 'text/plain; charset=utf-8' }), fileName);

  const tgResp = await fetch(`https://api.telegram.org/bot${botToken}/sendDocument`, {
    method: 'POST',
    body: form
  });

  if (!tgResp.ok) {
    const errText = await tgResp.text();
    return res.status(502).json({ error: 'Telegram API error', details: errText.slice(0, 300) });
  }

  return res.status(200).json({ ok: true, mode: isAi ? 'ai_triage' : 'manual' });
}
