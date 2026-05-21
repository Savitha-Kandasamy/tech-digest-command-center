# Tech Digest

A personalised, AI-summarised tech-news digest delivered to your inbox at 9:30 AM IST
(configurable). Pick your topics, plug in any custom RSS feed, and a background worker
sends you the day's best stories — auto-summarised, importance-ranked, sorted.

```
tech-digest-command-center/
├── backend/    .NET 8 Web API · EF Core · MailKit · Serilog
└── frontend/   React 18 · Vite · Tailwind · PWA
```

---

## Features

- **Multi-user accounts** — register, login, email verification (6-digit code), forgot/reset password
- **Personalised digest** — pick topic categories (.NET, AI/ML, Cloud, Dev Tools, Startups, General Tech) + add your own RSS URLs
- **AI summaries + importance ranking** via Google Gemini (free tier) — each post is auto-labelled `urgent` / `important` / `normal`
- **Story deduplication** — same headline from 3 sources? Shows once.
- **Scheduling** — daily, weekdays-only, weekly, or on-demand. Snooze 1/7/30 days
- **Multiple destination emails** per user — send your digest to yourself + your team
- **Preview tab** — see exactly what would be sent before clicking send
- **History tab** — last 30 days of dispatched digests
- **Light / dark theme**, PWA install, autosave settings, onboarding wizard
- **Production-ready infra** — JWT auth with rate-limited login, Serilog JSON logs, EF Core migrations, health check endpoint

---

## Tech stack

| Layer | Stack |
|---|---|
| Frontend | React 18 + Vite, Tailwind CSS, Lucide icons, Sonner toasts, vite-plugin-pwa |
| Backend | .NET 8 Web API, EF Core, MailKit (SMTP), BCrypt, Serilog |
| Database | PostgreSQL (works locally or with Neon's free cloud tier) |
| Email | Gmail SMTP via app password |
| AI | Google Gemini 2.0 Flash (free tier) |
| Auth | JWT bearer tokens, BCrypt password hashing |

---

## Prerequisites

- **.NET 8 SDK**
- **Node.js 20+** and **npm**
- **PostgreSQL** — either local install or a free [Neon](https://neon.tech) account
- **A Gmail account** with a 16-character [App Password](https://myaccount.google.com/apppasswords)
- **A Gemini API key** (free) from [Google AI Studio](https://aistudio.google.com/app/apikey)

---

## Setup

### 1. Backend

```bash
cd backend/TechDigest.Api
dotnet restore

# Set secrets (never committed)
dotnet user-secrets set "ConnectionStrings:Postgres" "Host=...;Database=...;Username=...;Password=...;SslMode=Require;Trust Server Certificate=true"
dotnet user-secrets set "Smtp:Password" "your-gmail-app-password"
dotnet user-secrets set "Gemini:ApiKey" "AIza..."
dotnet user-secrets set "Jwt:SecretKey" "any-long-random-string-at-least-32-chars"

dotnet run
```

The API starts on `http://localhost:5231`. EF Core auto-applies migrations on startup
to create the `Users` and `DigestHistories` tables.

### 2. Frontend

```bash
cd frontend
npm install
npm run dev
```

Open `http://localhost:5173` → register → check inbox for verification code → onboarding wizard → done.

---

## Endpoints (high-level)

| Method | Path | Purpose |
|---|---|---|
| `POST` | `/api/auth/register` | Create account, send verification code |
| `POST` | `/api/auth/verify-email` | Confirm with 6-digit code |
| `POST` | `/api/auth/login` | Get JWT (rate-limited: 5/15 min) |
| `POST` | `/api/auth/forgot-password` | Email a reset link |
| `POST` | `/api/auth/reset-password` | Set new password using token |
| `GET`  | `/api/auth/me` | Current user + settings |
| `PUT`  | `/api/auth/settings` | Update preferences |
| `POST` | `/api/auth/snooze` | Snooze for N days |
| `POST` | `/api/auth/test-email` | Send sample email |
| `GET`  | `/api/notify/preview` | What today's digest would contain |
| `GET`  | `/api/notify/history` | Last 30 days of sent digests |
| `GET`  | `/api/notify/next-send` | Countdown info |
| `POST` | `/api/notify` | Send digest now |
| `GET`  | `/health` | Service health (Postgres reachable) |

Full Swagger UI at `http://localhost:5231/swagger` when in Development.

---

## Configuration

All non-secret config lives in `backend/TechDigest.Api/appsettings.json`. Secrets go
into `dotnet user-secrets` (local) or environment variables (production).

| Key | Where to set it | What it is |
|---|---|---|
| `ConnectionStrings:Postgres` | user-secrets | Postgres connection string |
| `Smtp:User` | appsettings.json | Gmail address |
| `Smtp:Password` | user-secrets | Gmail App Password (16 chars) |
| `Gemini:ApiKey` | user-secrets | Google AI Studio API key |
| `Jwt:SecretKey` | user-secrets | Long random string for token signing |
| `DailyDigest:SendTimeUtc` | appsettings.json | UTC time for daily send (default `04:00` = 9:30 AM IST) |
| `RssFeeds` | appsettings.json | Fallback feeds if user has no topics |

---

## Deployment

- **Backend** — Docker image or Railway / Render / Fly.io. Set all the secrets above as
  environment variables (e.g. `Smtp__Password=...` with double underscore).
- **Frontend** — Vercel / Netlify static deploy. Set `VITE_API_URL` to your backend URL.
- **Database** — Neon free tier is plenty for personal use; upgrade as needed.

---

## Licence

Personal project. Use freely.
