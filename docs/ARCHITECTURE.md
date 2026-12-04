# Architecture — Deen Companion

Status: Phase 1 foundation implemented (skeletons + health endpoints). Mobile
stack changed from Flutter to **Expo React Native** (D-019).

## 1. System context

```text
 ┌──────────────────────────┐        HTTPS /api/v1 (JWT)        ┌────────────────────────────┐
 │ Expo RN app (Android/iOS,│ ─────────────────────────────────▶ │ ASP.NET Core 10 Web API    │
 │ web for dev) Router·Query│ ◀───────────────────────────────── │ modular monolith           │
 │ expo-sqlite (offline)    │                                    │ EF Core ─▶ SQL Server      │
 │ local notifications      │                                    │ hosted background jobs     │
 └───────────┬──────────────┘                                    └──────────┬─────────────────┘
             │ FCM / APNs (Phase 12)                                        │ internal HTTP + API key
             ▼                                                              ▼
       Firebase Cloud Messaging                                  ┌────────────────────────────┐
                                                                 │ Python FastAPI AI service  │
                                                                 │ retrieval · citation check │
                                                                 │ LLM provider abstraction   │
                                                                 └────────────────────────────┘
```

* The **mobile app never talks to the AI service or LLM provider directly**.
  All AI calls go through the .NET API, which authenticates the user, strips
  unnecessary personal data and calls the AI service with an internal key.
* AI provider keys live only in the AI service's environment.

## 2. Backend — modular monolith

One deployable ASP.NET Core process. Modules are folders/projects with clear
boundaries, not separate services.

```text
backend/
├── DeenCompanion.sln
├── src/
│   ├── DeenCompanion.API             host: Program.cs, endpoint mapping, middleware, OpenAPI, versioning, health
│   ├── DeenCompanion.Application     cross-cutting abstractions (clock, current user, result types, validation)
│   ├── DeenCompanion.Domain          shared kernel (base entity, GUID ids, domain errors, value objects)
│   ├── DeenCompanion.Infrastructure  EF Core DbContext, migrations, SQL Server, outbound HTTP (AI service)
│   └── Modules/<Name>/               per-module domain + application + endpoints
│       Identity · UserProfile · Prayer · Tasks · Quran · Hadith · Zikr · AICompanion · Progress · Notifications
└── tests/
    ├── DeenCompanion.UnitTests
    └── DeenCompanion.IntegrationTests   (WebApplicationFactory + SQL Server container)
```

Rules:

* Dependency direction: `API → Modules/Application/Infrastructure → Domain`.
  Domain references nothing.
* A module exposes a small public contract (interfaces/DTOs) to other modules;
  it does not reach into another module's tables directly.
* **Single DbContext with per-module configuration and SQL schemas** (e.g.
  `identity.`, `prayer.`, `tasks.`, `quran.`) for the MVP — simpler
  migrations and transactions; can be split later. (Decision D-008.)
* DTOs at the API boundary; EF entities never returned.
* Every user-owned query is filtered by the authenticated user id derived
  from the token — never from a client-supplied `UserId`.
* Cross-cutting: global exception handler → RFC 7807 `ProblemDetails`;
  structured logging (Serilog or built-in `ILogger` JSON console) with
  redaction; request validation (FluentValidation); API versioning
  (`Asp.Versioning`); health checks (`/api/v1/health`, DB check);
  rate limiting (built-in `Microsoft.AspNetCore.RateLimiting`) on auth.
* Background work: `BackgroundService`/hosted services. Hangfire only if a
  persistent job store becomes necessary (Decision D-010).
* Nullable reference types and warnings-as-errors for nullable warnings.

## 3. Mobile app

Expo SDK 58 · React Native 0.88 · TypeScript (strict).

```text
mobile/deen_companion/
├── app.json                      Expo config (plugins, splash, RTL support, typed routes)
├── src/app/                      Expo Router routes only:
│     index (entry redirects) · welcome · (auth)/login|register ·
│     (app)/onboarding · (app)/(tabs)/home|quran|tasks|companion|profile ·
│     (app)/prayer/index|history|settings|setup
├── src/core/
│   ├── AppProviders.tsx          QueryClient, i18n, theme background, layout direction
│   ├── config.ts                 EXPO_PUBLIC_* configuration
│   ├── api/                      axios client (createApiClient, ApiError), typed endpoint functions
│   ├── i18n/                     i18next setup, languages, direction, locales/{bn,ar,en}.json
│   ├── auth/                     session store, secure token storage
│   ├── location/ notifications/  city presets, device location, permission requests
│   ├── state/                    Zustand stores (UI preferences, persisted with AsyncStorage)
│   ├── theme/                    tokens (light/dark), fonts (Inter / Noto Sans Bengali / Noto Naskh Arabic)
│   └── ui/                       design system: AppText, Button, TextField, Card, Chip, OptionRow,
│                                 Stepper, ConfirmDialog, Loading/Error/Empty states, Screen
├── src/features/<feature>/       screens, components and hooks per feature
└── __tests__/                    Jest + React Native Testing Library
```

* State: Zustand for client state; TanStack Query for server state.
  Navigation: Expo Router with auth/onboarding redirects (Phase 2–3).
* Networking: axios behind `createApiClient()`; token refresh interceptor in
  Phase 2. UI code only sees `ApiError`.
* Tokens in `expo-secure-store` on native; nothing secret compiled into the
  app (`EXPO_PUBLIC_*` is public by definition).
* Offline-first for prayer logs, tasks, Tasbeeh, downloaded content: write to
  `expo-sqlite` first, enqueue a sync operation with a client-generated
  `OperationId` (GUID), push when online (Phase 13).
* RTL: root view `direction` follows the UI language (D-023); Arabic
  religious content always renders with `writingDirection: 'rtl'` regardless
  of UI language.
* Native folders (`android/`, `ios/`) are generated (Continuous Native
  Generation) and git-ignored; native behaviour is configured in `app.json`.

## 4. AI service

```text
ai-service/app/
├── main.py            FastAPI app, /health, internal-key auth dependency
├── config.py          pydantic-settings from environment
├── api/               routers (chat, explain, quiz-candidates, task-recommendation)
├── retrieval/         source collections per content type, retriever interface
├── citations/         citation model + validator (independent of LLM)
├── guardrails/        fatwa boundary, unsupported-question, injection checks
├── providers/         LLM provider interface + implementations (env-selected)
└── models/            Pydantic request/response schemas
```

Pipeline: classify/guard → retrieve approved sources → if insufficient,
answer "insufficient evidence" → generate with retrieved context only →
validate every citation against retrieved record IDs → drop/reject invalid
citations → return structured answer + citations.

Vector store choice is deferred to Phase 10 (candidates: SQL Server 2025
vector type, pgvector, or a local store such as Chroma/LanceDB). Decision
D-012.

## 5. Prayer times (Phase 4, D-042)

Calculated on the device with adhan-js from the user's configuration
(server) and location/time zone (preferences). The app stores each
calculated day on the server with all inputs (`PUT /prayer/times/{date}`);
the server validates inputs against the current configuration. Logs are
self-reported and keyed by the user's local date.

## 6. Data flow principles

* UTC for all event timestamps; separate `LocalDate` column where business
  logic depends on the user's calendar day (prayer logs, daily tasks).
* GUID primary keys for synchronised records (client can create offline).
* `rowversion` optimistic concurrency on mutable synchronised entities.
* Content (Quran/Hadith/Zikr) is referenced by stable IDs + `ContentVersionId`
  from user activity; source text is never copied into activity rows.

## 7. Environments

| Env | Backend | DB | AI | Mobile |
|---|---|---|---|---|
| Development | `dotnet run` (localhost:5080) | SQL Server container (Docker) | `uvicorn` localhost:8001 | Expo web (localhost:8081) now; emulator/device later |
| Staging (Phase 14) | TBD (Q6) | TBD | TBD | internal test builds |
| Production | not in MVP scope until approved | | | no public store release without explicit approval |

Note: from the Android emulator the host machine is `10.0.2.2`, not
`localhost`; the API base URL is therefore configuration, not hardcoded.
