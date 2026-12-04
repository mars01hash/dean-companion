# API Specification — Deen Companion

Status: **planned contract (Phase 0)**. No endpoint is implemented. The
authoritative contract will be the generated OpenAPI document; this file
tracks scope and implementation status per endpoint.

## 1. Conventions

* Base route `/api/v1`; URL-segment versioning via `Asp.Versioning`.
* JSON, `camelCase`; enums serialised as strings.
* Timestamps ISO-8601 UTC (`...Z`); calendar days as `yyyy-MM-dd` local dates.
* IDs are GUIDs unless the resource has a natural key (e.g. Surah number).
* Auth: `Authorization: Bearer <access token>` (short-lived JWT); refresh via
  rotating opaque refresh token. All endpoints except `health`, `register`,
  `login`, `refresh` require authentication.
* The user is always taken from the token. No endpoint accepts a `userId`
  for user-owned data.
* Errors: RFC 7807 `application/problem+json` with `traceId`; validation
  errors use `ValidationProblemDetails`.
* Pagination: `?page=&pageSize=` (max 100) or cursor where noted.
* Idempotency: write endpoints used by sync accept a client `operationId`.
* Rate limiting: auth endpoints limited per IP + account.
* Language: `Accept-Language` (`bn`, `ar`, `en`) overrides stored preference
  for content selection.
* Every endpoint publishes request/response DTOs and example payloads in
  OpenAPI. Empty placeholder endpoints are not marked implemented.

## 2. Endpoint inventory

Status legend: `Planned` → `Implemented` (only when it runs and its tests
pass).

| Area | Method & path | Phase | Status |
|---|---|---|---|
| Health | `GET /health` | 1 | **Implemented** (anonymous; 200 Healthy / 503 Unhealthy; `HealthResponse`) |
| Auth | `POST /auth/register` | 2 | **Implemented** — 201 `AuthResponse`; 400 validation; 409 email exists; 429 |
| Auth | `POST /auth/login` | 2 | **Implemented** — 200 `AuthResponse`; 401 generic; 429 |
| Auth | `POST /auth/refresh` | 2 | **Implemented** — rotates; reuse of an old token revokes the session; 401; 429 |
| Auth | `POST /auth/logout` | 2 | **Implemented** — 204; revokes current session immediately |
| Users | `GET /users/me` | 2 | **Implemented** — `MeResponse` |
| Users | `PUT /users/me/profile` | 2 | **Implemented** — `UpdateProfileRequest` → `MeResponse` |
| Users | `PUT /users/me/preferences` | 2 | **Implemented** — full replace incl. `location` (Phase 3), `UpdatePreferencesRequest` → `MeResponse` |
| Users | `PUT /users/me/onboarding` | 3 | **Implemented** — addition (D-038): saves onboarding answers atomically, sets `profile.onboardingCompletedAtUtc` (idempotent) |
| Prayer | `GET /prayer/configuration` | 4 | **Implemented** — addition (D-047); 404 until a method is chosen (no default, D-043) |
| Prayer | `GET /prayer/times` | 4 | **Implemented** — `?from&to` (≤62 days); stored times with all inputs |
| Prayer | `PUT /prayer/times/{date}` | 4 | **Implemented** — addition (D-047); device-calculated times + inputs; 409 if inputs are stale |
| Prayer | `PUT /prayer/configuration` | 4 | **Implemented** — method, Asr method, high-latitude rule, adjustments; `version` +1 on change |
| Prayer | `GET /prayer/logs` | 4 | **Implemented** — `?from&to` (≤62 days) |
| Prayer | `POST /prayer/logs` | 4 | **Implemented** — 201; 409 + `existingId` on duplicate; future local dates 400 |
| Prayer | `PUT /prayer/logs/{id}` | 4 | **Implemented** — owner only (others: 404) |
| Prayer | `GET /prayer/monthly-summary` | 4 | **Implemented** — `?year&month`; per-day statuses + totals over elapsed days; `source: SelfReported` |
| Tasks | `GET /tasks/today` | 5 | **Implemented**: generates once per local day if needed; text per `Accept-Language` |
| Tasks | `GET /tasks/{id}` | 5 | **Implemented**: owner only (others 404) |
| Tasks | `POST /tasks/generate` | 5 | **Implemented**: idempotent (returns the existing set) |
| Tasks | `POST /tasks/{id}/start` | 5 | **Implemented**: today's open tasks only (else 409) |
| Tasks | `POST /tasks/{id}/complete` | 5 | **Implemented**: `{ note? }`; self-reported; verification recorded separately |
| Tasks | `POST /tasks/{id}/skip` | 5 | **Implemented** |
| Tasks | `GET /tasks/history` | 5 | **Implemented**: `?from&to` (max 62 days); past open tasks = `NotDone` |
| Tasks | `GET /tasks/calendar` | 5 | **Implemented**: `?year&month`; per-day assigned/completed/skipped/notDone (elapsed days) |
| Quran | `GET /quran/sources` | 6 | **Implemented** (addition, D-059): active sources with licence, attribution, verbatim notice |
| Quran | `GET /quran/surahs` | 6 | **Implemented**: 114 surahs + text source |
| Quran | `GET /quran/surahs/{number}` | 6 | **Implemented**: ayahs + `?translations=en,bn` blocks with attribution |
| Quran | `GET /quran/ayahs` | 6 | **Implemented**: `?surah&from&to` (max 300) + translations |
| Quran | `GET /quran/ayahs/{id}` | 6 | **Implemented**: id = `surah:ayah`, e.g. `2:255` |
| Quran | `GET /quran/translation` | 6 | **Implemented**: `?language&surah&from&to` |
| Quran | `GET /quran/tafsir` | 6 | **Not available**: returns 404, no approved Tafsir source (D-056) |
| Quran | `GET /quran/bookmarks` | 6 | **Implemented** |
| Quran | `POST /quran/bookmarks` | 6 | **Implemented**: `{surah, ayah, note?}`; 201 new / 200 existing; 404 invalid ayah |
| Quran | `DELETE /quran/bookmarks/{id}` | 6 | **Implemented**: owner only |
| Quran | `POST /quran/reading-sessions` | 6 | **Implemented**: idempotent upsert by client id; app-recorded activity |
| Quran | `GET /quran/reading-sessions/latest` | 6 | **Implemented** (addition): last reading position; 204 if none |
| Quran | `POST /quran/quizzes` | 7 | **Implemented** (D-066): `{dailyTaskId}` or `{surah, fromAyah, toAyah}` (1–10 ayahs), optional `language`; 201 new, 200 existing task quiz; 404 no text/translation; 409 task without ayahs or not open |
| Quran | `GET /quran/quizzes` | 7 | **Implemented**: recent quizzes (newest first) |
| Quran | `GET /quran/quizzes/{id}` | 7 | **Implemented**: answers, correct options, reference translations and `explanation` (approved translation + translator's notes, or reviewer's text; D-068) only after submission. Quiz `language` bn/en (D-067) |
| Quran | `POST /quran/quizzes/{id}/submit` | 7 | **Implemented**: once; identical repeat → 200 same result; different → 409; completes a linked task with quiz evidence (D-064) |
| Quran | `PUT /quran/quizzes/{id}/answers/{questionId}/self-assessment` | 7 | **Implemented**: short answers only, after submission; not scored |
| Tasks | `GET /tasks/{id}` → `verification` | 7 | **Implemented**: method, quiz score, reading record and self-report as separate fields |
| Hadith | `GET /hadith/collections` | 8 | Planned |
| Hadith | `GET /hadith/daily` | 8 | Planned |
| Hadith | `GET /hadith/{id}` | 8 | Planned |
| Hadith | `GET /hadith/search` | 8 | Planned |
| Hadith | `POST /hadith/reading-sessions` | 8 | Planned |
| Hadith | `POST /hadith/quiz/generate` | 8 | Planned |
| Hadith | `POST /hadith/quiz/submit` | 8 | Planned |
| Zikr | `GET /zikr/library` | 9 | Planned |
| Zikr | `GET /zikr/daily` | 9 | Planned |
| Zikr | `POST /zikr/sessions` | 9 | Planned |
| Zikr | `GET /zikr/history` | 9 | Planned |
| Zikr | `GET /zikr/statistics` | 9 | Planned |
| AI | `POST /ai/chat` | 10 | Planned |
| AI | `GET /ai/conversations` | 10 | Planned |
| AI | `GET /ai/conversations/{id}` | 10 | Planned |
| AI | `DELETE /ai/conversations/{id}` | 10 | Planned |
| AI | `POST /ai/task-recommendations` | 10 | Planned |
| AI | `POST /ai/explain-content` | 10 | Planned |
| Dashboard | `GET /dashboard/today` | 11 | Planned |
| Dashboard | `GET /dashboard/summary` | 11 | Planned |
| Dashboard | `GET /dashboard/calendar` | 11 | Planned |
| Dashboard | `GET /dashboard/reflection` | 11 | Planned |
| Dashboard | `POST /dashboard/reflection` | 11 | Planned |
| Dashboard | `PUT /dashboard/reflection/{id}` | 11 | Planned |
| Dashboard | `DELETE /dashboard/reflection/{id}` | 11 | Planned |
| Sync | `GET /sync/bootstrap` | 13 | Planned |
| Sync | `POST /sync/push` | 13 | Planned |
| Sync | `GET /sync/pull` | 13 | Planned |
| Sync | `GET /sync/status` | 13 | Planned |
| Sync | `POST /sync/resolve-conflict` | 13 | Planned |
| Data rights | `GET /users/me/export`, `DELETE /users/me` | 14 | Proposed addition for success criterion 16 (not in plan §7; see D-014) |

## 3. Internal AI service API (not public)

Called only by the .NET backend with header `X-Internal-Api-Key`.

| Method & path | Phase | Status |
|---|---|---|
| `GET /health` | 1 | **Implemented** (no key required; liveness only) |
| `POST /v1/chat` | 10 | Planned |
| `POST /v1/explain` | 10 | Planned |
| `POST /v1/quiz-candidates` | 10 | Planned |
| `POST /v1/task-recommendations` | 10 | Planned |

Responses carry `citations: [{ sourceType, sourceId, contentVersionId,
reference, language }]`; the backend re-validates that each cited id exists
and is approved before returning it to the client.

## 4. Phase 2 contract details

Request/response schemas and example payloads are published in the OpenAPI
document (`/openapi/v1.json`, Swagger UI at `/swagger`, Development only).
Protected operations declare the `Bearer` security scheme.

### Auth flow

1. `POST /auth/register` or `POST /auth/login` → `AuthResponse`
   (`accessToken` JWT, 15 min; opaque `refreshToken`, 30 days).
2. Call protected endpoints with `Authorization: Bearer <accessToken>`.
3. On 401, call `POST /auth/refresh` with the stored refresh token. The
   response contains a **new** refresh token; the old one is now invalid.
   Presenting an old refresh token again revokes the whole session.
4. `POST /auth/logout` (Bearer) ends the session: its refresh tokens and its
   access tokens stop working immediately.

`device` (optional on register/login): `{ installId, platform: Android|Ios|Web, name? }`.

### Status codes

| Code | Meaning |
|---|---|
| 400 | `ValidationProblemDetails` (field errors), malformed JSON, or unknown JSON property (e.g. `userId`) |
| 401 | Missing/invalid/expired access token, revoked session, wrong credentials (same message for unknown email), invalid refresh token |
| 409 | Registration email already exists |
| 429 | Auth rate limit (default 10 requests / 60 s per client IP on register, login, refresh) |

### Validation rules

| Field | Rule |
|---|---|
| email | valid email, ≤ 256 |
| password | 10–128 characters, ≥ 4 distinct characters |
| displayName | ≤ 100 (blank → null) |
| language | `bn`, `ar`, `en` |
| themeMode | `System`, `Light`, `Dark` |
| learningLevel | `Beginner`, `Intermediate`, `Advanced` or null |
| timeZoneId | IANA id (e.g. `Asia/Dhaka`); Windows ids rejected |
| dailyTaskLimit | 1–10 |
| preferredTaskDurationMinutes | 1–60 |
| quietHoursStart / quietHoursEnd | `HH:mm:ss`, both or neither |

## 5. Phase 3 additions

* `PreferencesDto.location` / `UpdatePreferencesRequest.location`:
  `{ name (≤100), latitude (-90..90), longitude (-180..180), source: Default|Preset|Device|Manual }`.
  New users: `Dhaka, Bangladesh`, 23.8103, 90.4125, `Default`.
* `ProfileDto.onboardingCompletedAtUtc` (null until onboarding is finished).
* `PUT /users/me/onboarding` body `CompleteOnboardingRequest`:
  `displayName?, learningLevel?, language, timeZoneId, location, dailyTaskLimit,
  preferredTaskDurationMinutes, notificationsEnabled` → `MeResponse`. Theme and
  quiet hours are left unchanged. Same validation rules as preferences.

## 6. Phase 4 — Prayer contract

* Enums (strings): `method` MuslimWorldLeague | Egyptian | Karachi | UmmAlQura |
  Dubai | MoonsightingCommittee | NorthAmerica | Kuwait | Qatar | Singapore |
  Tehran | Turkey · `asrMethod` Standard | Hanafi · `highLatitudeRule`
  Automatic | MiddleOfTheNight | SeventhOfTheNight | TwilightAngle ·
  `prayer` Fajr | Dhuhr | Asr | Maghrib | Isha · `status` NotMarked |
  Completed | Missed | Excused | CompletedLate · `source` SelfReported.
* `adjustments`: `{ fajr, sunrise, dhuhr, asr, maghrib, isha }`, each −30..30 minutes.
* Dates are the user's local dates (`yyyy-MM-dd`) in the time zone from
  preferences; times are UTC instants.
* Location/time zone are not part of the prayer configuration; they come
  from `PUT /users/me/preferences` (and appear in `PrayerConfigurationDto.location`).

## 7. Phase 5: Tasks contract

`DailyTaskDto`: id, localDate, templateKey, templateVersion, category
(Salah | Quran | Hadith | Zikr | Dua | IslamicKnowledge | Character | Family |
Reflection), taskType, completionMethod, durationMinutes, difficulty,
scheduledWindow (Anytime | Morning | Afternoon | Evening), contentReference,
title, instructions, language, status (Pending | InProgress | Completed |
Skipped | NotDone), verificationStatus (null | SelfReported | Verified |
NotVerified), generationSource (TemplateEngine), startedAtUtc,
completedAtUtc, completionNote. `TodayTasksDto`: localDate, gentleRestart,
dailyTaskLimit, tasks. Content language: `Accept-Language` first, then the
saved preference (D-052).
