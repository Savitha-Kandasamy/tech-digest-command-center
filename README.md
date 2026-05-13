# Tech Digest — Command Center

Secure, internal web dashboard that fetches the latest architectural updates
from the Microsoft .NET engineering teams, parses the RSS feeds, and routes a
cleanly formatted summary to **Email** or **WhatsApp** via the Courier API.

```
tech-digest-command-center/
├── frontend/    React 18 + Vite + Tailwind CSS (dark palette, Sonner toasts)
└── backend/     .NET 8 Web API (RSS parsing via System.ServiceModel.Syndication)
```

The two sides are fully decoupled — the frontend talks to the backend over
HTTP only, so you can deploy them to **Azure Static Web Apps** and
**Azure App Service** independently.

---

## Prerequisites

- Node.js 18+ and npm
- .NET 8 SDK
- A [Courier](https://www.courier.com/) account with an **Auth Token** and
  configured Email + WhatsApp providers

---

## 1. Backend — `.NET 8 Web API`

```bash
cd backend/TechDigest.Api
dotnet restore
dotnet user-secrets init
dotnet user-secrets set "Courier:ApiKey" "pk_prod_XXXXXXXXXXXXX"
dotnet run
```

The API listens on `http://localhost:5231` (see `Properties/launchSettings.json`).

### Endpoints

| Method | Path                          | Purpose                                    |
| ------ | ----------------------------- | ------------------------------------------ |
| GET    | `/api/notify/feed?maxItems=5` | Returns parsed RSS posts (debug / preview) |
| POST   | `/api/notify`                 | Fetches feeds and dispatches via Courier   |

POST body:

```json
{
  "email": "you@example.com",
  "whatsAppNumber": "+15555550123",
  "maxItems": 5
}
```

### Configuration

`appsettings.json` holds the feed list and a blank `Courier:ApiKey`. **Never
commit your real key** — use `dotnet user-secrets` locally and Azure App
Service **Configuration → Application settings** in production.

```json
{
  "RssFeeds": [
    "https://devblogs.microsoft.com/dotnet/feed/",
    "https://devblogs.microsoft.com/aspnet/feed/",
    "https://devblogs.microsoft.com/visualstudio/feed/"
  ],
  "Courier": { "ApiKey": "" }
}
```

---

## 2. Frontend — `React + Vite + Tailwind`

```bash
cd frontend
npm install
cp .env.example .env     # adjust VITE_API_URL if the backend port differs
npm run dev
```

Open `http://localhost:5173`.

- Click the gear icon → enter a destination email and/or WhatsApp number.
  Preferences live in `localStorage`, not on the server.
- Click **Blast Updates** to trigger the `.NET` API.
- Toast notifications surface success / failure via **Sonner**.

---

## 3. Azure deployment (milestones)

- **Backend** → Azure App Service (Linux, .NET 8). Set the `Courier:ApiKey`
  and optionally `RssFeeds__0`, `RssFeeds__1`, … under Configuration.
- **Frontend** → Azure Static Web Apps. Set a `VITE_API_URL` build-time
  variable pointing at the App Service URL and rebuild.
- Lock the API down with **CORS** (already wired in `Program.cs`) and an
  App Service access restriction or Azure AD auth for internal-only use.

---

## Tech stack summary

| Layer         | Tech                                                      |
| ------------- | --------------------------------------------------------- |
| UI            | React 18, Vite, Tailwind CSS, Lucide icons, Sonner toasts |
| API           | .NET 8 Web API, controllers, typed `HttpClient`           |
| RSS parsing   | `System.ServiceModel.Syndication`                         |
| Routing       | Courier `/send` (email + WhatsApp channels)               |
| Cloud target  | Azure Static Web Apps + Azure App Service                 |
