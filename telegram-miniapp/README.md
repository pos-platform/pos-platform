# Telegram Mini App

Do'konning Telegram ichidagi ilovasi (Vue 3 + Vite). Backend bilan bitta domendan `/tg/` manzilida beriladi.
Har bir do'kon o'z botiga ega; Mini App havolasi: `https://<domen>/tg/?store=<slug>`.

## Ishga tushirish (lokal)

```bash
npm install
npm run dev        # http://localhost:5174/tg/?store=<slug>
```

`.env.development` da `VITE_API_BASE=http://localhost:5000`. Brauzerda (Telegram'siz) katalog ko'rinadi,
buyurtma berish uchun Telegram kerak (kirish `initData` orqali).

## Production

```bash
npm ci && npm run build      # dist/ -> backend wwwroot/tg/
```

Backend env:
- `Telegram__MiniAppUrl=https://<domen>/tg/` — HTTPS shart. Bot menyusidagi "🛍 Do'kon" tugmasi shu manzilga o'rnatiladi.
- `Telegram__AdminPanelUrl=https://<domen>` — yangi buyurtma xabaridagi "Admin panelda ochish" tugmasi uchun.

## Oqim

1. SuperAdmin: Tashkilotlar → tashkilot → **Do'kon yo'nalishi** (Oziq-ovqat / Kiyim-kechak) va **Telegram Mini App** belgisi.
2. Do'kon admini: **Telegram Mini App** sahifasi → @BotFather tokeni → buyurtma chatini ulash → logo, rasmlar, tavsif.
3. Mijoz: botni ochadi → "🛍 Do'kon" → katalog → savat → telefonini bir bosishda yuboradi → buyurtma.
4. Buyurtma: admin paneldagi **Online buyurtmalar** (✈️ belgisi bilan) + kassadagi "Online" oyna + do'kon ulagan Telegram chat.
   Holat o'zgarsa mijozga bot orqali xabar boradi.

## Fayllar

- `src/telegram.js` — Telegram.WebApp (MainButton, BackButton, requestContact, haptic).
- `src/api.js` — backend API (`/api/shop/telegram-app/{slug}`, katalog, `/api/customer-auth/telegram`, buyurtmalar).
- `src/store.js` — holat, savatcha (localStorage), ekranlar steki.
- `src/screens/*` — Do'kon, Mahsulot (o'lcham/rang), Savat, Rasmiylashtirish, Buyurtmalar, Buyurtma.
