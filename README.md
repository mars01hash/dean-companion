# Deen Companion

A private, multilingual (Bangla, Arabic, English) Islamic learning and daily
accountability app: Salah tracking, small daily tasks, Quran and Hadith
learning, Zikr, reflections, and a source-grounded AI companion.

> **Status: Phase 7 (Quran quiz) complete.** Read the full Quran (Tanzil
> Uthmani text) with English and Bangla translations from QuranEnc, bookmark
> ayahs, continue where you left off, and quiz yourself on up to 10 ayahs:
> questions use only the approved text and translation, written answers are
> compared with the translation by you, and the result never claims to prove
> how attentively you read. Quiz-based Quran tasks are ready but stay Draft
> until a qualified reviewer approves them. Daily tasks and prayer tracking
> work; AI Companion is a labelled placeholder.
> See [docs/IMPLEMENTATION_STATUS.md](docs/IMPLEMENTATION_STATUS.md).

The development guide is
[CLAUDE_DEEN_COMPANION_DEVELOPMENT_PLAN.md](CLAUDE_DEEN_COMPANION_DEVELOPMENT_PLAN.md).
**Deviation:** the mobile app uses **Expo React Native** instead of Flutter
(owner decision D-019 in [docs/DECISIONS.md](docs/DECISIONS.md), which maps each
Flutter library in the plan to its replacement).

## Stack

| Layer | Technology |
|---|---|
| Mobile | Expo SDK 58 (React Native 0.88, TypeScript), Expo Router, Zustand, TanStack Query, axios, i18next. Runs in the browser now; Android/iOS later from the same code |
| Backend | ASP.NET Core 10 Web API, modular monolith, REST `/api/v1`, Serilog, built-in OpenAPI + Swagger UI |
| Database | Microsoft SQL Server (dev: Docker container) — from Phase 2 |
| AI service | Python 3.12, FastAPI, Pydantic — RAG from Phase 10 |

Details: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Repository layout

```text
deen-companion/
├── docs/                    Requirements, architecture, data, API, security, content, tests, decisions, status
├── mobile/deen_companion/   Expo app (src/app = routes, src/core, src/features, __tests__)
├── backend/                 DeenCompanion.sln
│   ├── src/                 DeenCompanion.{API,Application,Domain,Infrastructure}, Modules/*
│   └── tests/               DeenCompanion.{UnitTests,IntegrationTests}
├── ai-service/              FastAPI (app/, tests/, pyproject.toml, uv.lock)
├── database/{seed,scripts}  (Phase 2+)
└── infrastructure/{docker,deployment}
```

## Prerequisites

| Tool | Needed for | Version | This PC |
|---|---|---|---|
| Node.js + npm | mobile | Node 20+ (tested 24.18) | ✅ |
| .NET SDK | backend | 10.0.x (tested 10.0.404) | ✅ |
| Python + uv | AI service | Python 3.12, uv 0.4+ | ✅ |
| Docker Desktop | SQL Server, integration tests | WSL2 backend | ✅ (must be running) |
| dotnet-ef | migrations | 10.0.x | ✅ 10.0.15 |
| Android Studio (emulator) or a phone with Expo Go | Android | current | later |
| Expo/EAS account, Apple Developer account | iOS builds without a Mac | — | later |

## One-time database setup

```powershell
# 1. Start Docker Desktop, then create the SQL Server container
cd infrastructure/docker
copy .env.example .env          # edit .env: set a strong MSSQL_SA_PASSWORD
docker compose up -d            # SQL Server 2022 on 127.0.0.1:1433

# 2. Give the API its secrets (stored outside the repo by dotnet user-secrets)
cd ../../backend/src/DeenCompanion.API
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=127.0.0.1,1433;Database=DeenCompanion;User Id=sa;Password=<your MSSQL_SA_PASSWORD>;TrustServerCertificate=True;Encrypt=True"
dotnet user-secrets set "Jwt:SigningKey" "<any random string of 32+ characters>"
# Optional dev seed user:
#   dotnet user-secrets set "DevSeed:Email" "me@example.test"
#   dotnet user-secrets set "DevSeed:Password" "<10+ characters>"
```

In Development the API applies EF Core migrations automatically at start-up.
To apply them manually: `dotnet ef database update --project src/DeenCompanion.Infrastructure --startup-project src/DeenCompanion.API` (from `backend/`).

## Run locally (Windows, three terminals)

Docker Desktop and the `deen-companion-sqlserver` container must be running.

**1. Backend API** → http://localhost:5080

```powershell
cd backend
dotnet run --project src/DeenCompanion.API --launch-profile http
# Health:  http://localhost:5080/api/v1/health
# Swagger: http://localhost:5080/swagger   (Development only)
# OpenAPI: http://localhost:5080/openapi/v1.json
```

**2. AI service** → http://127.0.0.1:8001

```powershell
cd ai-service
uv sync                                  # first time: creates .venv with Python 3.12
uv run uvicorn app.main:app --host 127.0.0.1 --port 8001 --reload
# Health: http://127.0.0.1:8001/health   Docs: http://127.0.0.1:8001/docs
```

**3. Mobile app (web)** → http://localhost:8081

```powershell
cd mobile/deen_companion
npm install                              # first time
npm run web                              # or: npx expo start --web
```

On first launch the app asks for your language, then you create an account and
go through onboarding; after that it opens on the Home tab. Language and theme choices are saved to your account
and restored after you sign in again. "Connected (Healthy)" means the API and
database are reachable.

Later, for Android/iOS: run `npx expo start` and scan the QR code with Expo Go,
or press `a` for an Android emulator. Set `EXPO_PUBLIC_API_BASE_URL` in
`mobile/deen_companion/.env.local` (see `.env.example`): `http://10.0.2.2:5080`
for the Android emulator, `http://<PC-LAN-IP>:5080` for a phone. For a phone,
the API must listen on the LAN
(`dotnet run --project src/DeenCompanion.API --launch-profile http -- --urls http://0.0.0.0:5080`)
and the Windows firewall must allow the port.

## Tests and checks

```powershell
# Backend (unit + integration). Integration tests start their own throw-away
# SQL Server container (Testcontainers), so Docker must be running.
cd backend;  dotnet build;  dotnet test

# AI service
cd ai-service;  uv run pytest;  uv run ruff check .

# Mobile
cd mobile/deen_companion
npm test                # Jest + React Native Testing Library
npm run typecheck       # tsc --noEmit
npm run lint            # expo lint
npm run build:web       # production web bundle in dist/
npx expo-doctor         # dependency/config health
```

## Configuration and secrets

No secrets are committed. Each project has an `.env.example` with
placeholders:

* `backend/.env.example` — use environment variables or `dotnet user-secrets`.
* `ai-service/.env.example` — copy to `ai-service/.env` (git-ignored).
* `mobile/deen_companion/.env.example` — copy to `.env.local` (git-ignored).
  `EXPO_PUBLIC_*` values are compiled into the app and are public: never put
  secrets there.

See [docs/SECURITY_AND_PRIVACY.md](docs/SECURITY_AND_PRIVACY.md).

## Religious content

No Quran, Hadith, translation, Tafsir or grading content is included. Content
is imported only from sources approved in
[docs/CONTENT_GOVERNANCE.md](docs/CONTENT_GOVERNANCE.md). The AI does not issue
Fatwas and is not a substitute for a qualified scholar.
