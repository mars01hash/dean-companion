# Decisions Log — Deen Companion

Format: ID · date · status · decision · reason · consequences.
Status values: `Accepted`, `Proposed` (needs owner confirmation), `Open`.

## D-001 · 2026-12-04 · Accepted, mobile part superseded by D-019 — Technology stack
Use the stack fixed in plan §1.3: ~~Flutter (Riverpod, GoRouter, Dio, Drift,
`gen_l10n`)~~, ASP.NET Core 10 Web API modular monolith, SQL Server, Python
FastAPI AI service with RAG, REST `/api/v1`.

## D-002 · 2026-12-04 · Accepted — Plan file and folder naming
The plan file is `CLAUDE_DEEN_COMPANION_DEVELOPMENT_PLAN.md`; the plan text
calls it `CLAUDE_DEVELOPMENT_PLAN.md`. Both names refer to the same file. The
file is not renamed. The workspace folder is `dean-companion` while the plan
shows `deen-companion/`; the folder name is cosmetic and is left as is
(product name remains "Deen Companion").

## D-003 · 2026-12-04 · Accepted — Solution file format
.NET SDK 10 creates `.slnx` by default (verified: `dotnet new sln` produced
`T.slnx`). The plan specifies `backend/DeenCompanion.sln`. Phase 1 will use
`dotnet new sln --format sln` to match the plan and maximise tooling
compatibility. Migration to `.slnx` can be revisited later.

## D-004 · 2026-12-04 · Accepted — Python version for AI service
Python 3.12 (installed) is used, not the machine default 3.14. Reason: AI/ML
and vector-store packages often lag the newest CPython release; 3.12 is the
safest supported choice. `pyproject.toml` pins `>=3.12,<3.13`; widen after
dependency checks.

## D-005 · 2026-12-04 · Accepted — Python tooling
`uv` (installed, 0.11.19) manages the virtual environment, lockfile and
dependencies. No Poetry.

## D-006 · 2026-12-04 · Accepted — Development SQL Server
No SQL Server engine is installed on the workstation (only SQL 2012 shared
components). Development uses the official SQL Server Linux container
(`mcr.microsoft.com/mssql/server`, 2022 line) via Docker Desktop/WSL2,
defined in `infrastructure/docker` in Phase 1/2. SA password from a
git-ignored env file. SQL Server 2025 may be reconsidered if its native
vector type is chosen for RAG (D-012).

## D-007 · 2026-12-04 · Accepted — Integration test database
Integration tests run against real SQL Server via Testcontainers, not EF Core
InMemory, so constraints, concurrency and SQL behaviour are real. Requires
Docker running.

## D-008 · 2026-12-04 · Accepted — One DbContext, per-module schemas
Single EF Core DbContext in Infrastructure, entity configurations owned by
each module, separate SQL schemas per module. Simpler migrations and
transactions for a one-user MVP; can split later.

## D-009 · 2026-12-04 · Accepted — Authentication design
ASP.NET Core Identity (user store, password hashing, lockout) + self-issued
JWT access tokens (short-lived) + opaque, hashed, rotating refresh tokens
with family revocation. Not using `MapIdentityApi` bearer tokens, because
they are opaque proprietary tokens with limited control over rotation and
per-session revocation.

## D-010 · 2026-12-04 · Accepted — Background jobs
Use `BackgroundService` / hosted services. Introduce Hangfire only if
persistent, retryable scheduled jobs are actually needed.

## D-011 · 2026-12-04 · Accepted — Package selection and pinning
Exact package versions are pinned in Phase 1 after checking compatibility
with the installed SDKs; no preview packages. Known compatibility points to
resolve then:
* **OpenAPI:** .NET 9+ templates use `Microsoft.AspNetCore.OpenApi`
  (built-in document generation) instead of Swashbuckle. Plan: built-in
  OpenAPI document + a UI (Swagger UI or Scalar) in Development only.
* **Validation:** FluentValidation core is fine; the
  `FluentValidation.AspNetCore` auto-validation package is deprecated — use
  explicit validation / endpoint filters.
* **Test assertions:** FluentAssertions v8+ has a commercial licence; use
  xUnit asserts or Shouldly, or pin FluentAssertions 7.x.
* **API versioning:** `Asp.Versioning.Http` — confirm a .NET 10 compatible
  release.
* ~~**Flutter:** Riverpod major version …~~ — superseded by D-019 (Expo).

Phase 1 outcome (pinned): see D-020.

## D-012 · 2026-12-04 · Open — Vector store / retrieval index
Deferred to Phase 10. Candidates: SQL Server 2025 vector type, PostgreSQL +
pgvector, or an embedded store (Chroma/LanceDB). Must support per-content-type
collections, source id, edition/version, language and review status.

## D-013 · 2026-12-04 · Accepted — Version control
`git init -b main` in Phase 0. No commits are made without the owner's
approval. Feature work happens on per-phase branches once a baseline commit
exists.

## D-014 · 2026-12-04 · Proposed — Data export / deletion endpoints
Plan §15 item 16 requires export and deletion of personal data, but §7 lists
no endpoint. Proposed: `GET /api/v1/users/me/export` and
`DELETE /api/v1/users/me`, implemented in Phase 14 (data model designed for it
from Phase 2). Needs owner confirmation.

## D-015 · 2026-12-04 · Accepted (updated by D-019) — iOS build limitation
The workstation is Windows. Local iOS builds require macOS + Xcode. With Expo,
iOS builds can instead be produced by EAS Build in the cloud (needs an Expo
account and an Apple Developer account). iOS items are reported as "not run"
until one of these is available.

## D-016 · 2026-12-04 · Accepted — Mobile API base URL is configuration
Android emulator reaches the host at `10.0.2.2`, physical devices need the
LAN IP; the API base URL is supplied via `EXPO_PUBLIC_API_BASE_URL`
(`.env.local`, git-ignored), never hardcoded. Default: `http://localhost:5080`.

## D-017 · 2026-12-04 · Open — Where prayer times are calculated
Offline use and local notifications favour on-device calculation; the plan's
PrayerTimes table and APIs favour server calculation. Likely both, using the
same maintained library family (e.g. the Adhan implementations) with the same
configuration snapshot. To be decided in Phase 4, including the default
method for Dhaka (Q4) — not assumed.

## D-018 · 2026-12-04 · Accepted — No content sources assumed
No Quran/Hadith/Tafsir/Zikr provider is selected or assumed in Phase 0. See
`CONTENT_GOVERNANCE.md`.

## D-019 · 2026-12-04 · Accepted (owner decision) — Mobile app: Expo React Native instead of Flutter
The owner chose a JavaScript-based app so development can start in the
browser now, with Android and iOS later from the same code. Flutter, the
Android SDK and Java are not installed on the workstation.

Selected: **Expo SDK 58 (React Native 0.88, React 19.3) + TypeScript**.
Plan-technology mapping:

| Plan (Flutter) | Replacement |
|---|---|
| Flutter app in `mobile/deen_companion` | Expo app in the same folder |
| Riverpod | Zustand (client/UI state) + TanStack Query (server state, caching) |
| GoRouter | Expo Router (file-based, `src/app/`) |
| Dio | Axios behind `createApiClient()` with normalised `ApiError` |
| Drift / SQLite | `expo-sqlite` (+ ORM such as Drizzle, decided in Phase 13) |
| `flutter_secure_storage` | `expo-secure-store` (no web support — web token strategy decided in Phase 2) |
| `flutter_local_notifications` + FCM | `expo-notifications` (+ FCM/APNs via EAS credentials), Phase 12 |
| `gen_l10n` | i18next + react-i18next + `expo-localization` |
| Flutter widget tests | Jest (`jest-expo`) + React Native Testing Library |

Consequences: the plan text still says Flutter; wherever it does, read the
mapping above. Web is a development/preview target; Android and iOS remain
the product targets. Native features (secure storage, notifications) must be
verified on a device or emulator, not only on web.

## D-020 · 2026-12-04 · Accepted — Pinned versions (Phase 1)
* Backend: .NET SDK 10.0.404, `Microsoft.AspNetCore.OpenApi` 10.0.15,
  `Asp.Versioning.Http` 10.2.3, `Asp.Versioning.Mvc.ApiExplorer` 10.2.1,
  `Asp.Versioning.OpenApi` 10.2.3, `Serilog.AspNetCore` 11.0.1,
  `Swashbuckle.AspNetCore.SwaggerUI` 11.0.1 (UI only; document generation is
  the built-in OpenAPI), xUnit 2.9.3, `Microsoft.AspNetCore.Mvc.Testing`
  10.0.15.
* .NET 11 packages exist (e.g. Mvc.Testing 11.0.0) but target `net11.0`; the
  project stays on .NET 10 (LTS, as the plan specifies). Microsoft packages are
  pinned to 10.0.x.
* AI service: Python 3.12, FastAPI 0.165.1, Starlette 1.10.0, Pydantic 2.14.4,
  pydantic-settings 2.16.4, Uvicorn 0.55.0, pytest 9.2.0, ruff; exact versions
  in `ai-service/uv.lock`. Starlette 1.x deprecates `httpx` for its test
  client, so the dev dependency is `httpx2`.
* Mobile: exact versions in `mobile/deen_companion/package-lock.json`,
  installed with `npx expo install` so they match SDK 58.

## D-021 · 2026-12-04 · Accepted — OpenAPI with API versioning
Use `Asp.Versioning.OpenApi`: `AddApiVersioning().AddApiExplorer().AddOpenApi()`
and `MapOpenApi().WithDocumentPerVersion()` (the library's analyzers AV0029 /
AV0030 require this). Documents: `/openapi/v1.json`; Swagger UI at `/swagger`;
both Development only.

## D-022 · 2026-12-04 · Accepted — Code analysis
`TreatWarningsAsErrors` + `AnalysisLevel latest-recommended` for all backend
projects (`backend/Directory.Build.props`). Test projects allow underscores in
test names (`backend/.editorconfig`, CA1707 off for `tests/**`).

## D-023 · 2026-12-04 · Accepted — Arabic RTL approach in Phase 1
The root view sets the `direction` style from the selected language, so the
layout flips immediately on all platforms; on web, `<html dir lang>` is also
set. The platform-wide `I18nManager.forceRTL` switch (needs an app reload via
`expo-updates`, not available in Expo Go) is added in Phase 3 with onboarding.

## D-024 · 2026-12-04 · Accepted — Local development ports
API `http://localhost:5080` (HTTPS profile 7080), AI service
`http://127.0.0.1:8001`, Expo dev server / web `http://localhost:8081`.
API CORS in Development allows `http://localhost:8081`.

## D-025 · 2026-12-04 · Proposed — App identifiers
`com.deencompanion.app` is a **placeholder** iOS bundle id / Android package.
It must be replaced with an identifier the owner controls before any store or
EAS build.

## D-026 · 2026-12-04 · Accepted — Module projects and shared HTTP helpers
Modules are class-library projects under `backend/src/Modules/<Name>`
(`DeenCompanion.Modules.Identity`, `DeenCompanion.Modules.UserProfile`); each
owns its endpoints, DTOs, validators and services. Entities live in Domain,
EF configurations and the single `AppDbContext` in Infrastructure (D-008).
Modules do not reference each other; cross-module needs go through
Application interfaces (e.g. `IUserProvisioning`, `ICurrentUser`). The
Application project references the ASP.NET Core shared framework so the
shared `ValidationFilter<T>` endpoint filter can live there.

## D-027 · 2026-12-04 · Accepted — Password and lockout policy
Minimum 10 characters, at least 4 distinct characters, no forced
upper/lower/digit/symbol rules (NIST SP 800-63B: length over composition),
maximum 128. Lockout: 5 failed attempts → 15 minutes. Hashing: ASP.NET Core
Identity v3 (PBKDF2). Revisit with breached-password checking before any
public release.

## D-028 · 2026-12-04 · Accepted — Token storage on the client
Access token: memory only. Refresh token: `expo-secure-store`
(Keychain/Keystore, `AFTER_FIRST_UNLOCK_THIS_DEVICE_ONLY`) on Android/iOS.
Web is a development preview only: refresh token in `sessionStorage`
(cleared when the tab closes). A production web build would need an httpOnly
cookie flow — out of MVP scope.

## D-029 · 2026-12-04 · Accepted — Account enumeration trade-off
Login returns the same 401 message for unknown email and wrong password.
Registration with an existing email returns 409 with a clear message (better
usability for a personal app); the auth rate limit reduces enumeration risk.
Revisit before multi-user public release (e.g. email verification flow).

## D-030 · 2026-12-04 · Accepted — Immediate session revocation
Access tokens carry `sid` (refresh-token family id). On every authenticated
request the API checks that the family still has an active refresh token, so
logout and refresh-token reuse take effect immediately instead of after the
15-minute access-token lifetime. Cost: one indexed query per request —
acceptable for the MVP; replace with a cache if needed.

## D-031 · 2026-12-04 · Accepted — No email confirmation in the personal MVP
Accounts are usable immediately after registration. Email confirmation and
password reset require an email provider and are deferred (needed before a
multi-user release).

## D-032 · 2026-12-04 · Accepted — Default preferences
New users: language from the registration request (default `en`), theme
System, time zone `Asia/Dhaka`, daily task limit 3 (range 1–10), preferred task
duration 5 minutes (range 1–60), notifications **off** until the user opts in
after the permission explanation, no quiet hours. All are user-editable. Time
zones are validated as IANA ids (Windows ids rejected).

## D-033 · 2026-12-04 · Accepted — Strict request bodies
`JsonUnmappedMemberHandling.Disallow`: unknown JSON properties (e.g. a
client-supplied `userId`) are rejected with 400. Malformed bodies return 400
problem details (not 500).

## D-034 · 2026-12-04 · Accepted — Dev database connection uses 127.0.0.1
The SQL Server container port is bound to `127.0.0.1` only. `localhost` can
resolve to IPv6 `::1` first and time out, so connection strings use
`127.0.0.1,1433`.

## D-035 · 2026-12-04 · Accepted — Bundled fonts
Noto Sans Bengali (Bangla UI), Noto Naskh Arabic (Arabic UI and Arabic
content) and Inter (English UI) via `@expo-google-fonts/*`, all under the SIL
Open Font License 1.1 (bundling permitted; licence files ship in the
packages). Regular/SemiBold/Bold weights are loaded as separate families
because custom fonts need one family per weight on Android/iOS. Bengali and
Arabic text gets larger line heights (1.6× / 1.75×) to avoid clipped marks.
`expo-font` requires `expo-asset`, which is installed explicitly (found by tests).

## D-036 · 2026-12-04 · Accepted — Home location model and city list
`UserPreferences` stores the user's home location: name, latitude, longitude
(decimal(9,6), WGS-84) and source (Default/Preset/Device/Manual). New users
default to **Dhaka, Bangladesh (23.8103, 90.4125)**; existing rows were
back-filled with the same value by migration `AddLocationAndOnboarding`. The
onboarding city list holds Bangladesh's eight divisional headquarters with
APPROXIMATE city-centre coordinates (≈4 decimals), which is sufficient for
city-level prayer times; exact coordinates become editable in Phase 4, where
the Prayer module will read (or move) this location into
`PrayerConfigurations`. The model deliberately has no database defaults for
these columns (a store default would make EF skip writing a real `0`, e.g. the
equator); a regression test covers this.

## D-037 · 2026-12-04 · Accepted — Native RTL
The app's own layout flips immediately via the root view `direction` style
(D-023). On Android/iOS the app additionally calls `I18nManager.allowRTL(true)`
and `I18nManager.forceRTL(isArabic)` when the language changes, so system
components (navigation gestures, native controls) follow after the next app
start. No forced reload (`expo-updates`) is used, to avoid losing in-progress
input; to be verified on devices.

## D-038 · 2026-12-04 · Accepted — Onboarding flow and endpoint
Order: welcome (language, stored on the device before sign-in) → register or
sign in → onboarding (1 location & time zone · 2 name & learning level ·
3 daily tasks · 4 reminders) → home tabs. All answers are saved atomically by a
new endpoint `PUT /api/v1/users/me/onboarding` (not in plan §7; added because
onboarding must persist several modules' values in one transaction), which
sets `UserProfiles.OnboardingCompletedAtUtc` (first completion time kept).
Signed-in users without completed onboarding are routed to it.

## D-039 · 2026-12-04 · Accepted — Local preference persistence
Language, theme and the "language chosen" flag are persisted on the device
with `@react-native-async-storage/async-storage` (Zustand `persist`), so the
welcome language works before sign-in and survives restarts. Server
preferences override local values after sign-in.

## D-040 · 2026-12-04 · Accepted — Permission requests
Notification permission is requested only after the reminders explanation and
only when the user taps "Turn on reminders" (never at start-up); "Not now" never
prompts. Denied → reminders stay off, the app stays fully usable. On web,
reminders are reported as unavailable. Location permission is requested only
from "Use my current location"; denial shows a notice and the city list keeps
working.

## D-041 · 2026-12-04 · Accepted — Placeholder tabs
Quran, Tasks and AI Companion tabs are clearly labelled "Coming later" empty
states with no sample content (no Quran text) until their phases deliver real,
source-approved features.

## D-042 · 2026-12-04 · Accepted — Prayer-time engine: adhan-js on the device
Prayer times are calculated on the device with **adhan** (adhan-js 4.4.6,
Batoul Apps, MIT, actively maintained; same algorithm family as the Adhan
Swift/Kotlin libraries). Reasons: a maintained, widely used library (plan
Phase 4); works offline (Phase 13) and feeds local reminders (Phase 12).
The .NET options found on NuGet were rejected: low adoption and, for the
most relevant port ("Adhan" 0.9.0), no project URL or declared licence, so
redistribution rights are unknown. No prayer-time algorithm is hand-written
in this project. The server stores the configuration, the generated times
with all their inputs, and the logs (D-044). This resolves D-017.

## D-043 · 2026-12-04 · Accepted (owner decision) — No default calculation method
The owner chose **no default**: no `PrayerConfigurations` row exists until the
user picks a calculation method AND an Asr method; until then no prayer
times are shown anywhere (setup prompt instead), and nothing is
pre-selected in the setup screen. Resolves open question Q4.

## D-044 · 2026-12-04 · Accepted — Prayer data model
* `prayer.PrayerConfigurations` (1 per user): method, Asr method,
  high-latitude rule (Automatic = engine's recommendation), six minute
  adjustments (−30..30), `Version` (+1 on any change).
* Location and time zone are not duplicated: they come from
  `UserPreferences` (D-036).
* `prayer.PrayerTimes`: one row per user and local date, replaced on
  recomputation; stores the six UTC times plus every input (method, Asr,
  applied high-latitude rule, adjustments, coordinates, time zone,
  configuration version, engine + version, generated time). The API rejects
  submissions whose inputs differ from the current configuration/location
  (409), whose Dhuhr does not fall on the requested local date, or whose
  times are out of order (also a database CHECK).

## D-045 · 2026-12-04 · Accepted — Prayer logs
* Always `SelfReported`; the UI says so on every Salah screen.
* Unique (user, local date, prayer) index; duplicates → 409 with
  `existingId` (also under concurrent requests); the app then updates the
  existing record.
* Local dates are computed in the user's time zone; future days are
  rejected; logging is allowed up to 400 days back.
* The app only offers status buttons for prayers whose time has started today.
* Monthly summary counts only elapsed days, so future days never appear as
  "not marked". Labels are factual, not a score.

## D-046 · 2026-12-04 · Accepted — Method names and descriptions
Calculation-method names are shown in their official English form in all
languages (proper names, avoiding unreviewed translations). The Fajr/Isha
angle or interval shown under each method is read from the library's own
parameters at run time, not typed by hand.

## D-047 · 2026-12-04 · Accepted — Additional prayer endpoints
Beyond plan §7: `GET /prayer/configuration` (read settings; 404 = not
chosen) and `PUT /prayer/times/{date}` (store device-generated times with
inputs). Prayer screens live in a stack under Home (`/prayer`,
`/prayer/history`, `/prayer/settings`, `/prayer/setup`), not as a sixth tab,
keeping the five tabs from Phase 3.

## D-048 · 2026-12-04 · Accepted — Task template review rules (Q3 still open)
Templates carry `ContentKind` (Generic / Religious) and `ReviewStatus`
(Draft / Reviewed / Approved / Retired). Only **Approved** templates are
assigned; a **Religious** template additionally needs a named qualified
reviewer (`ReviewedBy`), enforced in the domain and by a database CHECK.
Because no reviewer has been named yet (Q3), the 4 religious templates
(Quran reading, Zikr, Dua, Hadith) are seeded as **Draft** and never
assigned. The 11 **Generic baseline** templates (gratitude, kindness,
family check-in, recording prayers in the app, learning from a trusted
source, ...) contain no religious text, reward claims or rulings; they were
written by the development assistant, are **not scholar-reviewed**, say so in
their review note, and may be retired by the owner at any time.

## D-049 · 2026-12-04 · Accepted — Generation, no backlog, gentle restart
* Deterministic selection (SHA-256 rank of user + date + template key):
  respects the daily limit and preferred duration (falls back to the
  shortest templates), prefers one task per category, avoids yesterday's
  templates when possible, never pads beyond available templates.
* Generated once per user and local date (unique index + deterministic
  set makes concurrent requests safe); later preference changes do not
  regenerate the day.
* Unfinished tasks are never carried over; after their day they display
  as "Not done" and cannot be changed (409). No penalty wording.
* After 3 consecutive days that had tasks but none completed, the next
  day is a "gentle restart": one short, easy task with a welcoming message.

## D-050 · 2026-12-04 · Accepted — Completion vs verification
Completion (`TaskCompletions`: method, time, optional private note) and
verification (`TaskVerifications`: status + method) are separate records.
Only self-reported completion exists for now; it is recorded as
verification status `SelfReported` and shown as "the app does not check
this". `Verified` is reserved for app-recorded evidence (reading sessions,
quizzes, counters) in later phases.

## D-051 · 2026-12-04 · Accepted — Task templates as versioned seed content
Templates live in `database/seed/task-templates.json` (keys, versions,
review status, reviewer, translations bn/ar/en) and are upserted at API
start-up (`Database:SeedContent`, default true); only a higher version
replaces a template; templates are retired, never deleted. Daily tasks
record the template version they were created from.

## D-052 · 2026-12-04 · Accepted — Content language via Accept-Language
The app sends its current UI language as `Accept-Language` on every
request; content endpoints (tasks) use it before the saved preference
(`RequestLanguage.Resolve`). Mobile task caches are keyed by language.
Found in E2E: without this, task text stayed in the previous language after
switching (cached query, and a race with saving the preference).

## D-053 · 2026-12-04 · Accepted (owner decision) — Approved Quran sources
After documented licence research, the owner approved and authorised the
download of:
* **Arabic text:** Tanzil Quran Text, Uthmani, v1.1 (CC BY 3.0; verbatim
  only; credit Tanzil Project + link to tanzil.net; copyright block kept).
* **English:** QuranEnc `english_saheeh` v1.1.2, Noor International Center
  (QuranEnc terms: unmodified, credit publisher + QuranEnc, state version,
  keep the translation information, keep updated).
* **Bangla:** QuranEnc `bengali_rwwad` v1.1.4, Rowwad Translation Center.
  The owner first chose Abu Bakr Zakaria (`bengali_zakaria`), but it is no
  longer in QuranEnc's published list (no file, no current version), so its
  terms could not be met; the owner then chose Rowwad Bengali.
Quran.com/Quran Foundation API was rejected for bundling (its terms forbid a
prepackaged copy). Translator-level rights beyond the publishers' published
terms were not independently confirmed; written permission should be
obtained before any public/commercial release. Resolves Q1.

## D-054 · 2026-12-04 · Accepted — Verbatim content import
Downloaded files live unchanged in `database/content/<source>/` with a
`manifest.json` (provider, edition, version, language, licence, attribution,
URLs, SHA-256 per file, review status, approver). At API start-up the
importer (idempotent) verifies every checksum, parses (XML with DTDs
prohibited; RFC 4180 CSV), validates integrity (114 surahs, 6236 ayahs,
contiguous numbering matching the metadata; translations cover exactly the
text references), and writes all rows in one transaction with a
`content.ContentVersions` register row. A changed file under an unchanged
version is refused. Only Approved, non-fixture versions are active. Text is
stored and served byte-identical to the source (tests compare against an
independent extraction of the file).

## D-055 · 2026-12-04 · Accepted — Quran font
Quran text is rendered with **Amiri Quran** (`@expo-google-fonts/amiri-quran`,
SIL OFL 1.1), designed for Uthmani script with full marks; a single weight
(never bolded or restyled), right-to-left, line height 2.1x. UI Arabic keeps
Noto Naskh Arabic.

## D-056 · 2026-12-04 · Accepted — No Tafsir in this phase
No Tafsir source has been approved, so no Tafsir table or content exists;
`GET /quran/tafsir` returns 404 "No approved Tafsir source is available" and
the Sources screen says so. Not marked implemented.

## D-057 · 2026-12-04 · Accepted — Reading sessions and last position
Reading sessions are **app-recorded activity** (ayahs shown + foreground
time), explicitly not proof of attentive reading. Client-generated id
(idempotent upsert); duration never decreases; recorded as soon as the
reader opens, then every 30 s, on background and on close (found in E2E:
recording only on close lost sessions on a hard navigation). "Continue
reading" uses the latest server session, falling back to the device's last
position offline.

## D-058 · 2026-12-04 · Accepted — Offline reading (Phase 6 scope)
Each surah opened is stored on the device exactly as received (with its
source/version/attribution), keyed by translation selection; offline, the
saved copy is shown with an "offline copy" notice and saved surahs are
marked in the list. With no saved copy offline, an error is shown — never
other text. Full download management and sync are Phase 13.

## D-059 · 2026-12-04 · Accepted — Quran API additions and references
Additions beyond plan §7: `GET /quran/sources` (active sources, licence,
attribution, verbatim notice) and `GET /quran/reading-sessions/latest` (last
position). `GET /quran/ayahs/{id}` uses the stable reference `surah:ayah`
(e.g. `2:255`). Bookmarks reference `surah:ayah` (version-independent),
are unique per user and ayah, and creating an existing one returns it (200).
Translation selection: `?translations=en,bn`, default = request/UI language
(English when the UI is Arabic).

## D-060 · 2026-12-04 · Accepted — Exact assigned passages
Quran task templates can carry the rule `quran:next-passage:N` (1–20). When
the task is assigned, the exact range is resolved and stored on the task as
`quran:S:A-B` (`DailyTasks.ContentReference`): the N ayahs after the user's
latest position (the later of the last app-recorded reading and the last
submitted quiz), never crossing a surah boundary, 114 → 1. A task built from
such a template without an exact range is refused (domain rule). Without an
approved text the template is not assigned. The quiz for a task always uses
the task's stored range. New template `quran.read-passage-quiz` (Religious,
**Draft** until Q3) uses this rule; no Quran task is assigned in production yet.

## D-061 · 2026-12-04 · Accepted — Source-derived quiz questions only
Until a qualified reviewer exists (Q3), quiz questions are built
mechanically from the approved content of the exact range, and contain no
religious statements of their own:
* **Meaning comprehension** — "Which is the approved translation of this
  ayah?" Options are verbatim approved translations of ayahs of the same surah.
* **Multiple choice** — "Which ayah comes next?" Options are verbatim
  Arabic ayahs of the same surah.
* **Short answer** — the meaning in the user's own words; never auto-scored;
  after submission the user compares it with the approved translation and
  self-assesses (Close / Partly / Not yet). Plan: "do not pretend subjective
  religious reflection has one universally correct wording."
* **Practical reflection** — private, never scored.
* **Main lesson identification** needs interpretation, so it can only come
  from the reviewed bank (D-062); the generator refuses that type.
Validation before use: every option and reference text must equal the source
text of the ayah it cites; the correct option must be the subject's own
text; options distinct, exactly one correct, 3–5 options; repeated ayahs
(identical text) are never distractors for each other; a question is skipped
rather than weakened when a surah has too little distinct material.
Deterministic per quiz (seeded, runtime-independent generator). Each question
stores its range, text/translation version ids, generator key and version,
provenance `SourceDerived` and status `AutoValidated`. Tested over every
surah of the approved files. No AI generation (the AI service arrives later
and would have to pass the same validation).

## D-062 · 2026-12-04 · Accepted — Reviewed question bank
`database/seed/quran-quiz-questions.json` (empty until Q3) holds reviewed
questions: key, version, type, status, reviewer, exact range, language,
prompt, options. Imported at start-up and validated as a whole (unknown
types, invalid ranges/languages, approval without a reviewer, bad options →
the file is refused and nothing is written). Versions are immutable; a newer
version retires the older. Only `Approved` questions with a named reviewer
(DB CHECK) are served, only on quizzes covering their verses and language
(max 2 per quiz).

## D-063 · 2026-12-04 · Accepted — Scoring, duplicates, reproducibility
One point per correct choice answer; written answers are never scored;
unanswered choice questions count as not correct. Scoring is a pure,
versioned function (`ScoringVersion` 1) and the stored score always equals a
recomputation from stored answers (tested in unit, integration and E2E). A
quiz is submitted once: an identical repeat (including concurrent duplicates)
returns the same result (200); different answers → 409. Correct answers,
sources of options and reference translations are hidden until submission.
Self-assessment never changes the score. One quiz per task (unique filtered
index); starting it again returns the same quiz.

## D-064 · 2026-12-04 · Accepted — Quiz-based task verification
Submitting a task's quiz completes the task (if still open today) with
completion method `QuizBased` and a verification record
`QuizCompleted` holding three **separate** facts: the quiz score
(`QuizCorrect`/`QuizScored`, attempt id), the app's reading record
(`ReadingRecorded`: an app-recorded reading session overlapping the assigned
ayahs that day) and the user's own statement (`SelfReportedReading`,
optional). The UI and API state that none of these shows how attentively the
user read (plan Phase 7). Self-reported completion stays available.

## D-065 · 2026-12-04 · Accepted — Temporary failures never end a session (bug fix)
Found during Phase 7 E2E: when the auth rate limit (10/min) answered a token
refresh with 429, the app deleted the stored refresh token and signed the
user out. Now only an explicit rejection (400/401/403) ends the session;
429, 5xx and network failures keep the token, and start-up restore retries
twice (after 1 s and 3 s). Regression tests added.

## D-066 · 2026-12-04 · Accepted — Quiz API shape
The plan's `POST /quran/quiz/generate` and `/quran/quiz/submit` are
implemented as a resource: `POST /quran/quizzes` (task id or exact range,
1–10 ayahs; 201 new / 200 existing task quiz), `GET /quran/quizzes`,
`GET /quran/quizzes/{id}`, `POST /quran/quizzes/{id}/submit`,
`PUT /quran/quizzes/{id}/answers/{questionId}/self-assessment`. Task
verification details are returned in `DailyTaskDto.Verification`. The quiz
language defaults to the translation language rule of D-059.

## D-067 · 2026-12-04 · Accepted (owner request) — Quiz language
A quiz can be taken in Bangla or English (the approved translation
languages), independent of the app language. The setup screen offers
বাংলা / English; the default is the reader's chosen translation, else the
app language (English for an Arabic UI). The quiz language sets the
translation used for options and explanations and the language of the
question text and explanation labels (Bangla text uses the Bangla font); app
controls stay in the app language. Task quizzes use the same default.

## D-068 · 2026-12-04 · Accepted (owner request) — Explanations without new religious content
After submission every question has an explanation. It is never written by
the app or an AI:
* **Source explanation** (all generated questions): the relevant ayahs with
  verbatim Arabic, the approved translation and the **translator's own
  footnotes** (QuranEnc publishes these with the translation; they are the
  "[১]"/"[2011]" markers), plus, for a wrong choice, which ayah the chosen
  text belongs to, and the translation's attribution. A reflection shows the
  approved translation of the whole range.
* **Reviewed explanation** (bank questions): text written by the qualified
  reviewer, shown with the reviewer's name. An Approved choice question in
  the bank must have one (validated; max 2000 characters).
* Tafsir-based explanations only once an approved Tafsir source exists
  (D-056); the explanation says so.
Explanations are hidden until the quiz is submitted. Migration
`AddQuizExplanation` adds `QuranQuizQuestions.Explanation`.
