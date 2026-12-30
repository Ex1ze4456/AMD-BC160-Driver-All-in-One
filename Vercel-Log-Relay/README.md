# BC-160 Log Relay & AI Support (Vercel)

Серверная часть для `AMD BC-160 Software` (`BC160_Updater.exe`):
1. `POST /api/ai-support` — ИИ-агент техподдержки на **Gemini 3.5 Flash Lite** с мгновенным переключением между **4 API-ключами Google AI Studio** (ключи хранятся только на сервере, не попадают в `.exe` и работают в РФ без VPN).
2. `POST /api/upload` — отправка диагностических `.txt` логов в Telegram-бота с комментарием ИИ («В чём дело» и «Подозрение»).

## Настройка переменных окружения в Vercel

В **Vercel Dashboard → Project → Settings → Environment Variables** добавьте:

| Переменная | Обязательно | Значение |
|---|---|---|
| `TG_BOT_TOKEN` | Да | Токен Telegram-бота от `@BotFather` |
| `TG_CHAT_ID` | Да | ID чата / группы / лички для отчётов |
| `GEMINI_API_KEY_1` | Да | Ключ Google AI Studio #1 |
| `GEMINI_API_KEY_2` | Да | Ключ Google AI Studio #2 |
| `GEMINI_API_KEY_3` | Да | Ключ Google AI Studio #3 |
| `GEMINI_API_KEY_4` | Да | Ключ Google AI Studio #4 |
| `GEMINI_MODEL` | Нет | По умолчанию `gemini-3.5-flash-lite` |
| `GEMINI_FALLBACK_MODELS` | Нет | По умолчанию `gemini-3.1-flash-lite,gemini-2.5-flash-lite` (только если основная модель вернула 404) |

*(Вместо `GEMINI_API_KEY_1..4` также можно указать один параметр `GEMINI_API_KEYS` через запятую.)*

## Деплой и проверка

```bash
cd Vercel-Log-Relay
npx vercel --prod
```

Проверка после деплоя:
- `GET https://bc160-log-relay.vercel.app/api/ai-support` → должно вернуть `{"ok":true,"model":"gemini-3.5-flash-lite","configured_keys":4}`
- `GET https://bc160-log-relay.vercel.app/api/upload` → должно вернуть `{"ok":true,"service":"BC-160 Log Relay (Vercel)"}`
