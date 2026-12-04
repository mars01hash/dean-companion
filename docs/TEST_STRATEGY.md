# Test Strategy — Deen Companion

Status: **strategy defined (Phase 0)**. No tests exist yet. A feature is
"complete" only when its tests have actually been executed and pass; results
are recorded in `IMPLEMENTATION_STATUS.md`.

## 1. Tooling

| Layer | Tools |
|---|---|
| .NET unit | xUnit, NSubstitute; assertion library decided in Phase 1 (D-011) |
| .NET integration | `WebApplicationFactory` + SQL Server via Testcontainers (Docker) — same engine as prod; no EF InMemory for persistence tests |
| Mobile | Jest (`jest-expo` preset) + React Native Testing Library; `expo-router/testing-library` for routes; device E2E (e.g. Maestro) evaluated in Phase 14 |
| Python | pytest, FastAPI `TestClient` (httpx2), fake LLM provider for deterministic tests |
| Static | .NET analyzers (warnings as errors); `tsc --noEmit` + `expo lint`; `ruff` |

## 2. Test levels

**Unit:** domain rules, task scheduling and daily limits, prayer
configuration validation, quiz scoring, sync operation handling, AI citation
validation, guardrail classification.

**Integration:** API ↔ SQL Server persistence, authentication flows and token
rotation, cross-user authorization denial for every user-owned endpoint, task
completion transaction, Quran/Hadith retrieval, sync idempotency.

**Mobile (Expo):** reusable component tests, navigation/redirect tests, localisation
(`bn`, `ar`, `en`) switching, Arabic RTL layout, Bangla rendering, offline
persistence and restart.

**AI:** correct source retrieval, citation integrity (invalid citations
dropped), unsupported-question response, no invented references,
prompt-injection resistance (user input and retrieved content), Bangla /
Arabic / English behaviour, Fatwa boundary.

**Manual QA:** Android real device, iPhone real device (needs macOS), low/no
network, app killed/restarted, notification permission denied, font scaling,
dark mode, time-zone and date transitions (Dhaka midnight, prayer after
midnight).

## 3. Phase test gates

| Phase | Must pass before phase is complete |
|---|---|
| 0 | Structure + docs present; secret scan of repo clean |
| 1 | Expo web build + locale switch test; API `/api/v1/health`; AI `/health` tests |
| 2 | Auth flows, hashing, rotation, revocation, cross-user denial |
| 4 | Date boundaries, `Asia/Dhaka`, calculation settings, duplicate logs, authz |
| 5 | Generation idempotency, daily limit, missed-task recovery, authz |
| 6–8 | Surah/Ayah boundaries, import integrity/checksums, fixture labelling |
| 9 | Counter persistence, restart, offline, duplicate sync, accessibility |
| 10 | Injection, unsupported question, citation validation, multilingual |
| 13 | Airplane mode, restart, interrupted/repeated upload, two-device conflicts |
| 14 | Full critical journeys, security checks, Android build, iOS build on macOS |

## 4. Reporting

Each phase reports: command run, passed, failed, not run (with reason). Tests
that cannot run on this workstation (e.g. iOS) are reported as **not run**,
never as passed.
