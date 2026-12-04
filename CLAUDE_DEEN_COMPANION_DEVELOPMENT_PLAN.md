# Deen Companion --- Claude Development Master Plan

**Version:** 1.0\
**Purpose:** Sequential, implementation-ready instructions for building
the Deen Companion personal MVP with Claude Code or Claude in an IDE.

------------------------------------------------------------------------

## 0. How to Use This Document

This document is the single development guide for Claude. Follow it
**sequentially**. Do not ask Claude to build the entire application in
one prompt.

### Working rules for Claude

1.  Read this complete document before changing files.
2.  Work only on the current phase. Do not jump ahead.
3.  Before coding each phase:
    -   inspect the repository and existing implementation;
    -   summarize the proposed changes;
    -   identify assumptions and risks;
    -   list files to create or modify.
4.  Implement the phase, run relevant tests, and report the actual
    results.
5.  Do not claim a feature is complete unless it runs and its tests
    pass.
6.  Do not replace working code unnecessarily.
7.  Keep the architecture modular, readable, testable, and suitable for
    a future multi-user product.
8.  Use stable package versions compatible with the installed SDKs. Do
    not blindly use preview packages.
9.  Keep secrets out of source control. Provide `.env.example` or
    equivalent placeholders.
10. If a requirement is ambiguous, ask one focused question rather than
    inventing a consequential product or religious decision.
11. Never fabricate Quran text, translations, Hadith text, Hadith
    numbers, authenticity grades, scholarly opinions, or citations.
12. Never present AI output as a Fatwa or as a substitute for a
    qualified scholar.
13. Maintain a `docs/IMPLEMENTATION_STATUS.md` file and update it at the
    end of every phase.
14. Maintain `docs/DECISIONS.md` for architecture and product decisions.
15. At the end of every phase, provide:
    -   completed work;
    -   files changed;
    -   commands executed;
    -   test results;
    -   known limitations;
    -   exact next step.

### Suggested Claude workflow

Use Claude Code from the repository root. Give Claude the **Phase 0
prompt**, review its output, then give the next phase prompt only after
the previous phase passes its acceptance criteria.

------------------------------------------------------------------------

# 1. Product Definition

## 1.1 Product name

**Deen Companion**

## 1.2 Product vision

A private, multilingual Islamic learning and daily accountability app
that helps one initial user build sustainable Islamic habits through
small daily tasks, Salah tracking, Quran and Hadith learning, Zikr,
reflections, and source-grounded AI assistance.

The first release is a **personal MVP**. The architecture should support
future multi-user expansion, but avoid premature enterprise complexity.

## 1.3 Product decisions

  -----------------------------------------------------------------------
  Area                                Decision
  ----------------------------------- -----------------------------------
  Product                             Deen Companion

  Initial audience                    One personal user

  Platforms                           Android and iOS

  Mobile framework                    Flutter

  Backend                             ASP.NET Core 10 Web API

  Main database                       Microsoft SQL Server

  Offline database                    SQLite via Drift

  AI service                          Python FastAPI

  AI pattern                          Retrieval-Augmented Generation
                                      (RAG)

  Languages                           Bangla (`bn`), Arabic (`ar`),
                                      English (`en`)

  Initial location                    Dhaka, Bangladesh

  Time zone                           `Asia/Dhaka`

  Data model                          Cloud + offline

  Backend architecture                Modular monolith

  API style                           REST, `/api/v1`

  Authentication                      ASP.NET Core Identity or equivalent
                                      secure implementation

  Mobile state management             Riverpod

  Mobile navigation                   GoRouter
  -----------------------------------------------------------------------

## 1.4 Main MVP modules

1.  Authentication and profile.
2.  Language and preferences.
3.  Prayer-time configuration and Salah tracking.
4.  Home dashboard.
5.  Daily task engine.
6.  Quran reader, bookmarks and reading sessions.
7.  Quran comprehension quiz.
8.  Hadith library, references and grading.
9.  Hadith comprehension quiz.
10. Zikr library and Tasbeeh counter.
11. AI Companion with source citations.
12. Progress and daily reflection.
13. Offline storage and cloud synchronization.
14. Notifications.

## 1.5 Explicitly out of scope for the first MVP

-   Social feed, public profiles or leaderboards.
-   AI Fatwa generation.
-   AI-generated Quran or Hadith source text.
-   Continuous microphone monitoring.
-   Intrusive detection of when the user is free.
-   Iman score or spiritual-worth score.
-   Voice conversation and recitation assessment (future phase).
-   Commercial subscription and payment system.
-   Admin portal, unless required for content operations later.

------------------------------------------------------------------------

# 2. Non-Negotiable Product and Religious Content Rules

These rules apply to every phase.

## 2.1 Quran

-   Quran Arabic text must come from a verified, legally usable source.
-   Never generate, paraphrase or reconstruct Arabic Quran text with an
    LLM.
-   Store Surah number and Ayah number with every verse.
-   Record translation language, translator, source and version.
-   Record Tafsir author/scholar, source and version.
-   Preserve the exact source text. Do not silently edit it.
-   Keep content provenance and version history.

## 2.2 Hadith

Every Hadith entry must preserve, where available:

-   collection;
-   book;
-   hadith number;
-   Arabic text;
-   narrator;
-   translation source;
-   grading;
-   grading scholar or authority;
-   edition or source reference.

Do not label a Hadith Sahih based on an AI model's guess. If grading is
disputed, represent the source-specific grading and disagreement
accurately.

## 2.3 AI boundaries

The AI may explain approved material, create learning questions from
approved material, suggest tasks from reviewed templates, and encourage
the user.

The AI must not:

-   invent a Quran verse or Hadith;
-   invent source references;
-   issue definitive personal Fatwas;
-   claim scholarly authority;
-   represent a disputed matter as unanimous;
-   judge the user's faith;
-   claim it has verified an action it cannot observe.

If the approved knowledge base does not contain enough evidence, the AI
must say so and recommend a qualified scholar for complex rulings.

## 2.4 Verification honesty

The application must distinguish:

-   self-reported completion;
-   app-recorded reading activity;
-   quiz performance;
-   optional future audio assessment.

A quiz can test understanding. It cannot prove that a person read
attentively or establish their spiritual state.

## 2.5 User wellbeing

-   Use gentle, respectful reminders.
-   Do not shame users for missed tasks.
-   Do not create an Iman score.
-   Allow the user to pause reminders and reduce task load.
-   Missed tasks should not accumulate into an overwhelming backlog.

------------------------------------------------------------------------

# 3. Repository and Project Structure

Create a repository with this structure. Adjust only when there is a
clear technical reason and record the decision.

``` text
deen-companion/
├── README.md
├── .gitignore
├── docs/
│   ├── PRODUCT_REQUIREMENTS.md
│   ├── ARCHITECTURE.md
│   ├── DATABASE_DESIGN.md
│   ├── API_SPECIFICATION.md
│   ├── SECURITY_AND_PRIVACY.md
│   ├── CONTENT_GOVERNANCE.md
│   ├── TEST_STRATEGY.md
│   ├── IMPLEMENTATION_STATUS.md
│   └── DECISIONS.md
├── mobile/
│   └── deen_companion/
├── backend/
│   └── DeenCompanion.sln
├── ai-service/
│   ├── app/
│   ├── tests/
│   └── pyproject.toml
├── database/
│   ├── seed/
│   └── scripts/
└── infrastructure/
    ├── docker/
    └── deployment/
```

## 3.1 Backend project structure

``` text
backend/
├── DeenCompanion.sln
└── src/
    ├── DeenCompanion.API/
    ├── DeenCompanion.Application/
    ├── DeenCompanion.Domain/
    ├── DeenCompanion.Infrastructure/
    └── Modules/
        ├── Identity/
        ├── UserProfile/
        ├── Prayer/
        ├── Tasks/
        ├── Quran/
        ├── Hadith/
        ├── Zikr/
        ├── AICompanion/
        ├── Progress/
        └── Notifications/
```

Use a modular monolith. Do not create separate deployable microservices
for every module in the MVP.

------------------------------------------------------------------------

# 4. Technical Standards

## 4.1 Flutter

Recommended choices:

-   Flutter stable channel.
-   Dart version compatible with selected Flutter SDK.
-   Riverpod for state management.
-   GoRouter for navigation.
-   Dio for HTTP.
-   Drift/SQLite for local persistence.
-   `flutter_secure_storage` for secrets/tokens.
-   `flutter_local_notifications` for local notifications.
-   Firebase Cloud Messaging for remote push, with APNs configured for
    iOS.
-   Flutter localization (`gen_l10n`) for `bn`, `ar`, `en`.

Use packages only after checking current compatibility and maintenance
status.

## 4.2 ASP.NET Core

-   ASP.NET Core 10 Web API.
-   Entity Framework Core.
-   SQL Server provider.
-   OpenAPI/Swagger.
-   FluentValidation or equivalent request validation.
-   Structured logging.
-   Central exception handling.
-   API versioning.
-   Dependency injection.
-   Health checks.
-   Background jobs using a suitable hosted service or Hangfire if
    justified.

## 4.3 Python AI service

-   Python stable version compatible with selected AI dependencies.
-   FastAPI.
-   Pydantic models.
-   Typed service interfaces.
-   Unit tests.
-   Retrieval and citation validation separated from LLM prompting.
-   Provider/model configuration via environment variables.
-   No API key committed to source control.

## 4.4 Engineering standards

-   Nullable reference types enabled in .NET.
-   Async I/O where appropriate.
-   Cancellation tokens for long-running backend operations.
-   DTOs at API boundaries.
-   No EF entities returned directly from APIs.
-   Database migrations committed to source control.
-   Unit and integration tests.
-   No hardcoded credentials.
-   UTC timestamps for event storage.
-   Store the user's time zone and explicit prayer calculation
    configuration.
-   Use decimal/numeric types for scores and counts where appropriate.
-   Use GUID identifiers for synchronization-friendly records.

------------------------------------------------------------------------

# 5. Phase-by-Phase Development Plan

## Phase 0 --- Repository Inspection, Planning and Technical Baseline

### Goal

Prepare the repository and produce implementation documents before
feature coding.

### Claude prompt

> Read `CLAUDE_DEVELOPMENT_PLAN.md` completely. Inspect the current
> repository, installed SDKs and existing code. Do not implement product
> features yet.
>
> Create the repository structure described in the plan. Create or
> complete: - `README.md` - `docs/PRODUCT_REQUIREMENTS.md` -
> `docs/ARCHITECTURE.md` - `docs/DATABASE_DESIGN.md` -
> `docs/API_SPECIFICATION.md` - `docs/SECURITY_AND_PRIVACY.md` -
> `docs/CONTENT_GOVERNANCE.md` - `docs/TEST_STRATEGY.md` -
> `docs/IMPLEMENTATION_STATUS.md` - `docs/DECISIONS.md`
>
> Record the selected stack and all important assumptions. Identify any
> SDK or package compatibility issues. Do not invent content providers
> or API credentials.
>
> At the end, show the repository tree, prerequisites, setup commands
> and Phase 0 acceptance results.

### Acceptance criteria

-   [ ] Repository structure exists.
-   [ ] Product and architecture documents exist.
-   [ ] Decisions and assumptions are recorded.
-   [ ] SDK prerequisites are documented.
-   [ ] No secrets are committed.
-   [ ] No product feature has been falsely marked complete.

------------------------------------------------------------------------

## Phase 1 --- Flutter and .NET Project Foundation

### Goal

Create runnable mobile and backend skeletons.

### Claude prompt

> Implement Phase 1 only.
>
> Create: 1. Flutter application in `mobile/deen_companion`. 2. ASP.NET
> Core 10 solution in `backend`. 3. Python FastAPI skeleton in
> `ai-service`. 4. Shared development configuration examples.
>
> Flutter requirements: - Riverpod setup. - GoRouter setup. - Dio client
> abstraction. - Theme foundation. - Localization for Bangla, Arabic and
> English. - Light and dark theme. - A minimal splash screen and
> placeholder home screen. - Correct Arabic RTL text support.
>
> Backend requirements: - API project and layered project references. -
> `/api/v1/health` endpoint. - Swagger/OpenAPI in development. - Global
> exception handling. - Structured logging. - Configuration via
> environment variables.
>
> AI service requirements: - FastAPI application. - `/health`
> endpoint. - Pydantic request/response conventions. - Environment
> configuration.
>
> Do not implement authentication or business modules yet. Run the
> mobile app, backend and AI service. Add exact run instructions to
> README.

### Acceptance criteria

-   [ ] Flutter app builds and opens.
-   [ ] .NET API runs and health endpoint works.
-   [ ] FastAPI service runs and health endpoint works.
-   [ ] Bangla, Arabic and English locale switching works in a basic
    test.
-   [ ] No secrets are committed.
-   [ ] Build/run commands are documented.

------------------------------------------------------------------------

## Phase 2 --- Database, Identity and User Profile

### Goal

Implement SQL Server persistence, authentication and profile management.

### Required entities

-   Users.
-   UserProfiles.
-   UserPreferences.
-   UserDevices.
-   RefreshTokens or equivalent session records.

### Claude prompt

> Implement Phase 2 only.
>
> Configure SQL Server and EF Core. Create domain entities,
> configurations, DbContext, initial migration and development seed
> data. Implement secure registration, login, refresh, logout,
> current-user and profile/preferences APIs.
>
> Security requirements: - Use ASP.NET Core Identity or a properly
> reviewed equivalent. - Never store plaintext passwords. - Use secure
> password hashing. - Use short-lived access tokens and rotating refresh
> tokens. - Validate authorization on every user-owned resource. - Do
> not trust UserId supplied by the client when the authenticated
> identity can determine it. - Rate-limit authentication endpoints.
>
> Add endpoints: - `POST /api/v1/auth/register` -
> `POST /api/v1/auth/login` - `POST /api/v1/auth/refresh` -
> `POST /api/v1/auth/logout` - `GET /api/v1/users/me` -
> `PUT /api/v1/users/me/profile` - `PUT /api/v1/users/me/preferences`
>
> Implement Flutter login, registration, secure token storage,
> authenticated Dio requests, logout and profile setup screens.
>
> Add unit and integration tests, including cross-user access denial. Do
> not proceed to prayer or task modules.

### Acceptance criteria

-   [ ] Registration and login work.
-   [ ] Passwords are securely hashed.
-   [ ] Refresh token rotation works.
-   [ ] Logout revokes the relevant session.
-   [ ] User A cannot read or modify User B's data.
-   [ ] Profile and preferences persist.
-   [ ] Flutter can authenticate against the backend.

------------------------------------------------------------------------

## Phase 3 --- Design System, Navigation and Onboarding

### Goal

Build the reusable UI foundation.

### Claude prompt

> Implement Phase 3 only.
>
> Create the app design system: - Deep emerald primary. - Warm ivory
> background. - Soft gold accent. - Light and dark themes. - Noto Sans
> Bengali-compatible Bangla display. - Noto Naskh Arabic-compatible
> Arabic display. - Inter or system-compatible English display. -
> Reusable buttons, cards, fields, dialogs, loading states and error
> states.
>
> Implement onboarding: - Language selection: Bangla, Arabic, English. -
> Location selection with Dhaka, Bangladesh as initial default. - Time
> zone `Asia/Dhaka`. - Learning level. - Daily task capacity and
> preferred task duration. - Notification preference explanation and
> permission request at an appropriate point.
>
> Build bottom navigation: - Home - Quran - Tasks - AI Companion -
> Profile
>
> Keep the UI accessible and responsive. Do not request notification
> permission before explaining why it is needed. Do not assume location
> permission is mandatory; allow manual location selection.
>
> Add widget tests for key reusable components and navigation.

### Acceptance criteria

-   [ ] Three languages can be selected.
-   [ ] Arabic text direction is correct.
-   [ ] Bangla text renders correctly.
-   [ ] Onboarding values persist.
-   [ ] Navigation works.
-   [ ] Light and dark themes work.
-   [ ] App remains usable if location permission is denied.

------------------------------------------------------------------------

## Phase 4 --- Prayer Times and Salah Tracking

### Goal

Implement configurable prayer calculations and prayer accountability.

### Important product rule

Prayer times depend on calculation method, location, date, time zone and
adjustments. Do not hardcode sample times as production values.

### Claude prompt

> Implement Phase 4 only.
>
> Build the Prayer module.
>
> Requirements: - User-configurable latitude and longitude. - Dhaka,
> Bangladesh as initial location. - `Asia/Dhaka` time zone. -
> Configurable recognized calculation method. - Configurable Asr
> juristic method. - Configurable high-latitude rule where relevant. -
> Per-prayer manual minute adjustments. - Daily prayer time calculation
> using a reliable maintained library or provider. - Store the
> calculation configuration and generated date with results. - Never
> treat illustrative prayer times as production data.
>
> Implement: - PrayerConfigurations. - PrayerTimes. - PrayerLogs. - APIs
> to read prayer times, update configuration, mark prayer status and
> retrieve history. - Salah dashboard and monthly history UI.
>
> Prayer statuses: `NotMarked`, `Completed`, `Missed`, `Excused`,
> `CompletedLate`.
>
> Keep user-reported prayer completion clearly identified as
> self-reported.
>
> Add tests for date boundaries, Dhaka time zone, calculation settings,
> duplicate prayer logs and authorization.

### Acceptance criteria

-   [ ] Prayer times are generated using the selected configuration.
-   [ ] User can change location and calculation method.
-   [ ] All five prayers can be tracked.
-   [ ] Duplicate daily prayer records are prevented.
-   [ ] Monthly history works.
-   [ ] No fabricated prayer times are used.

------------------------------------------------------------------------

## Phase 5 --- Daily Task Engine

### Goal

Create small, manageable daily Islamic tasks.

### Initial task categories

-   Salah.
-   Quran.
-   Hadith.
-   Zikr.
-   Dua.
-   Islamic knowledge.
-   Character.
-   Family responsibilities.
-   Reflection.

### Claude prompt

> Implement Phase 5 only.
>
> Build a template-driven Daily Task Engine. Do not let an LLM freely
> invent religious tasks.
>
> Entities: - TaskTemplates. - TaskTemplateTranslations. - DailyTasks. -
> TaskCompletions. - TaskVerifications.
>
> Task fields must include category, task type, estimated duration,
> difficulty, scheduled window, content reference, instructions, status,
> template version and generation source.
>
> Implement: - Daily task assignment from approved templates. -
> User-configurable daily task limit. - Small task duration defaults. -
> Task list, task details, start, complete, skip and history APIs. -
> Completion methods: self-reported, in-app reading, quiz-based,
> counter-based. - Verification status distinct from completion
> status. - Gentle missed-task recovery with no growing backlog.
>
> For the first version, seed only generic non-controversial task
> templates. Mark religious content requiring review as `Draft` until
> reviewed.
>
> Build Flutter task list, task details, completion and history screens.
>
> Add tests for task generation idempotency, daily limits, missed-task
> recovery and user authorization.

### Acceptance criteria

-   [ ] Daily tasks are generated once per user/date.
-   [ ] User can complete or skip a task.
-   [ ] Completion and verification are separate.
-   [ ] Missed tasks do not create an overwhelming backlog.
-   [ ] Task language follows user preference.
-   [ ] Draft religious content is not assigned.

------------------------------------------------------------------------

## Phase 6 --- Quran Content, Reader and Bookmarks

### Goal

Build a reliable Quran reading experience.

### Claude prompt

> Implement Phase 6 only.
>
> Build the Quran module with strict content provenance.
>
> Before importing content, identify a verified and legally usable Quran
> Arabic text source, Bangla translation source and English translation
> source. Document licenses, attribution requirements, source URLs,
> edition/version and import method in `docs/CONTENT_GOVERNANCE.md`.
>
> Do not scrape or redistribute content unless its terms permit it. Do
> not generate Quran Arabic or translations with an LLM. If a source has
> not been approved, build the importer interface and sample test
> fixtures only; clearly label fixtures as non-production.
>
> Implement: - QuranSurahs. - QuranAyahs. - QuranTranslations. -
> QuranTafsir (only if a verified source is approved). -
> QuranBookmarks. - QuranReadingSessions. - ContentVersions.
>
> APIs: - Surah list/details. - Ayah range retrieval. - Translation
> retrieval. - Tafsir retrieval where available. - Bookmark
> create/list/delete. - Reading session create/update.
>
> Flutter: - Surah list. - Reader with Arabic and selected
> translations. - Ayah navigation. - Font controls. - Bookmark. - Last
> reading position. - Downloaded/offline content indicator.
>
> Ensure correct Arabic shaping, RTL text direction, verse numbering and
> stable references. Add tests for Surah/Ayah boundaries and content
> import integrity.

### Acceptance criteria

-   [ ] Only approved source content is presented as production Quran
    content.
-   [ ] Arabic text and verse references are intact.
-   [ ] Translation attribution is visible.
-   [ ] Reader navigation works.
-   [ ] Bookmarks persist.
-   [ ] Reading sessions are recorded.
-   [ ] Content version is traceable.

------------------------------------------------------------------------

## Phase 7 --- Quran Quiz and Task Verification

### Goal

Assess comprehension of assigned Quran verses.

### Claude prompt

> Implement Phase 7 only.
>
> Build a Quran quiz engine tied to exact assigned Surah/Ayah ranges and
> approved translation/Tafsir sources.
>
> Entities: - QuranQuizQuestions. - QuranQuizOptions. -
> QuranQuizAttempts. - QuranQuizAnswers.
>
> Question types for MVP: - Multiple choice. - Short answer, with
> cautious evaluation. - Meaning comprehension. - Main lesson
> identification. - Practical reflection.
>
> Start with a reviewed question bank. If AI question generation is
> implemented, it must use only the assigned approved content and pass
> validation. Store source references, content version, review status
> and question provenance.
>
> Do not claim the quiz proves that the user read attentively. Record
> reading activity, self-report and quiz result separately.
>
> Implement quiz generation/retrieval, submission, scoring and task
> verification APIs. Build quiz screens and result review in Flutter.
>
> For short answers, allow manual or rubric-assisted evaluation; do not
> pretend subjective religious reflection has one universally correct
> wording.
>
> Add tests for correct scoring, question-to-verse mapping, duplicate
> submission and invalid question content.

### Acceptance criteria

-   [ ] Quiz is linked to exact assigned verses.
-   [ ] Question source and version are stored.
-   [ ] Score is reproducible.
-   [ ] Quiz result does not claim to prove reading.
-   [ ] Task verification records the actual verification method.

------------------------------------------------------------------------

## Phase 8 --- Hadith Library and Quiz

### Goal

Implement source-traceable Hadith learning.

### Claude prompt

> Implement Phase 8 only.
>
> First identify verified and legally usable Hadith datasets or licensed
> content sources. Document source, edition, numbering scheme,
> translation attribution, grading provenance and licensing in
> `docs/CONTENT_GOVERNANCE.md`.
>
> Never fabricate Hadith text, numbering, narrator, grading or
> reference. Do not use an LLM to determine authenticity.
>
> Implement: - HadithCollections. - Hadiths. - HadithTranslations. -
> HadithGradings. - HadithReadingSessions. - HadithQuizQuestions. -
> HadithQuizOptions. - HadithQuizAttempts.
>
> APIs: - Collection list. - Daily Hadith from reviewed content. -
> Hadith details and search. - Reading session. - Quiz
> retrieval/generation from approved content. - Quiz submission.
>
> Display collection, book, Hadith number, narrator, translation source
> and grading authority where available. If grading differs, show the
> source-specific grading rather than flattening it into one universal
> label.
>
> Build Hadith library, detail and quiz screens.
>
> If no approved production dataset is available, build the module with
> clearly marked test fixtures and keep production content disabled.

### Acceptance criteria

-   [ ] Every production Hadith has traceable source metadata.
-   [ ] Grading provenance is visible.
-   [ ] No AI-inferred authenticity is stored.
-   [ ] Quiz references the selected Hadith.
-   [ ] Test fixtures are not presented as verified production content.

------------------------------------------------------------------------

## Phase 9 --- Zikr Library and Tasbeeh

### Goal

Provide a simple offline-capable Zikr experience.

### Claude prompt

> Implement Phase 9 only.
>
> Build: - ZikrItems. - ZikrTranslations. - ZikrSessions.
>
> Each production Zikr item must have source/reference metadata. Do not
> invent recommended counts. If a count is not supported by an approved
> source, allow a user-selected personal target and label it as
> personal.
>
> Implement: - Zikr library. - Arabic text, transliteration and
> Bangla/English meanings. - Tap counter. - Optional vibration and
> sound. - Target counter. - Reset confirmation. - Session history. -
> Offline persistence and later synchronization.
>
> Build a quick Tasbeeh action on Home.
>
> Add tests for counter persistence, app restart, offline use, duplicate
> sync and accessibility.

### Acceptance criteria

-   [ ] Tasbeeh works without internet.
-   [ ] Counter persists after app restart.
-   [ ] User can select a personal target.
-   [ ] Source-backed counts are distinguished from personal targets.
-   [ ] Sessions synchronize without duplication.

------------------------------------------------------------------------

## Phase 10 --- AI Companion and RAG

### Goal

Add a safe, source-grounded multilingual AI companion.

### Claude prompt

> Implement Phase 10 only.
>
> Build the AI service in FastAPI and connect it to the .NET backend
> through authenticated internal communication.
>
> Supported languages: Bangla, Arabic and English.
>
> AI capabilities: - Explain approved Quran content. - Explain approved
> Hadith content. - Explain assigned tasks. - Answer general Islamic
> learning questions from approved sources. - Generate quiz candidates
> from assigned approved content. - Recommend reviewed daily task
> templates. - Provide gentle encouragement and daily reflection
> support.
>
> RAG requirements: - Separate source collections by content type. -
> Store source ID, edition/version, language and review status. -
> Retrieve before generation. - Return citations in structured form. -
> Validate citations against retrieved source records. - If retrieval is
> insufficient, state that evidence is insufficient. - Distinguish Quran
> translation, Tafsir, Hadith and general explanation.
>
> Guardrails: - No invented Quran or Hadith. - No fabricated
> citations. - No definitive personal Fatwa. - No claims of scholarly
> authority. - No Iman scoring. - Escalate complex rulings to a
> qualified scholar. - Do not expose private user data to model
> providers unnecessarily.
>
> Implement: - AIConversations. - AIConversationMessages. -
> AIMessageSources. - AIUsageLogs. - `POST /api/v1/ai/chat`. -
> Conversation list/detail/delete. - Explain-content endpoint. - Task
> recommendation endpoint.
>
> Use provider abstraction so the model provider can be changed without
> rewriting the app. Add prompt-injection tests, unsupported-question
> tests, citation validation tests and multilingual tests.
>
> Do not enable production AI answers until the source retrieval and
> citation checks pass.

### Acceptance criteria

-   [ ] AI supports Bangla, Arabic and English input/output.
-   [ ] Answers include structured source references when applicable.
-   [ ] Invalid citations are rejected or removed.
-   [ ] Insufficient evidence is acknowledged.
-   [ ] Fatwa boundary is enforced.
-   [ ] AI API keys are server-side only.
-   [ ] Usage and errors are logged without unnecessarily storing
    sensitive data.

------------------------------------------------------------------------

## Phase 11 --- Dashboard, Progress and Reflection

### Goal

Bring the modules together into a useful daily experience.

### Claude prompt

> Implement Phase 11 only.
>
> Build the Home Dashboard using real backend data: - Greeting and local
> date. - Next prayer and prayer schedule. - Five prayer status
> indicators. - Today's tasks. - Quran reading shortcut. - Daily Hadith
> shortcut. - Zikr quick action. - AI Companion entry point. - Activity
> summary.
>
> Implement progress views for task completion, prayer logs, Quran
> reading, Hadith learning, quiz results and Zikr sessions.
>
> Do not create an Iman score or present activity metrics as a measure
> of spiritual worth.
>
> Implement optional Daily Reflection with private user notes. Ensure
> the user can edit and delete their reflections.
>
> Add empty, loading, error and offline states for every dashboard
> section.

### Acceptance criteria

-   [ ] Dashboard uses real persisted data.
-   [ ] Empty states are helpful.
-   [ ] Progress labels are factual and non-judgmental.
-   [ ] Reflection is private and editable.
-   [ ] Offline dashboard shows cached data and sync state.

------------------------------------------------------------------------

## Phase 12 --- Notifications and Scheduling

### Goal

Implement user-controlled reminders that work reliably within OS limits.

### Claude prompt

> Implement Phase 12 only.
>
> Use local notifications for predictable prayer and task reminders. Use
> Firebase Cloud Messaging for remote notifications where appropriate,
> with APNs configuration for iOS.
>
> Requirements: - User-controlled notification categories. - Per-prayer
> toggles. - Task reminders. - Zikr reminders. - Quiet hours. -
> Time-zone-aware scheduling. - Reschedule after prayer configuration or
> location changes. - Avoid duplicate notifications. - Explain
> notification permission clearly. - Do not imply the app can always run
> continuously in the background.
>
> Use respectful, configurable reminder language. Do not send
> guilt-inducing reminders.
>
> Test Android notification channels, iOS permission states,
> daylight/date transitions, device restart behavior and denied
> permissions.

### Acceptance criteria

-   [ ] User can control reminder categories.
-   [ ] Prayer reminders update when settings change.
-   [ ] Quiet hours are respected.
-   [ ] Duplicate reminders are prevented.
-   [ ] App remains usable when notifications are denied.

------------------------------------------------------------------------

## Phase 13 --- Offline Database and Cloud Synchronization

### Goal

Make core app features usable offline and synchronize safely.

### Claude prompt

> Implement Phase 13 only.
>
> Add Drift/SQLite local persistence and a synchronization queue.
>
> Cache: - User preferences. - Today's tasks. - Prayer configuration and
> prayer logs. - Downloaded Quran content and translations. - Downloaded
> Hadith content. - Bookmarks. - Cached quiz questions. - Zikr library
> and sessions. - Pending local changes.
>
> Offline behavior: - Prayer logs can be recorded. - Cached tasks can be
> completed. - Downloaded Quran and Hadith can be read. - Cached quizzes
> can be attempted. - Tasbeeh works. - AI chat requires connectivity in
> MVP.
>
> Sync requirements: - Client-generated OperationId. - Idempotent push
> API. - Pull by server cursor or reliable updated timestamp. - Retry
> with exponential backoff. - Per-operation sync state. - Conflict
> policy per entity. - No duplicate prayer, reading, quiz or Zikr
> records after retries.
>
> Conflict rules: - Prayer log: latest valid user update, with audit
> trail if needed. - Zikr sessions: append-only. - Reading sessions:
> append-only. - Bookmarks: merge by user/content identity. -
> Reflections: optimistic concurrency; preserve conflicting versions. -
> Submitted quiz attempts: immutable.
>
> Add tests for airplane mode, app restart, interrupted upload, repeated
> upload, two-device edits and conflict resolution.

### Acceptance criteria

-   [ ] Core offline features work.
-   [ ] Pending operations survive app restart.
-   [ ] Repeated sync does not duplicate records.
-   [ ] Conflicts follow documented entity-specific rules.
-   [ ] User can see sync status.
-   [ ] Offline content is clearly distinguished from unavailable
    content.

------------------------------------------------------------------------

## Phase 14 --- Security, QA, Performance and Beta Release

### Goal

Prepare a safe personal beta.

### Claude prompt

> Implement Phase 14 only.
>
> Perform a full code and security review across Flutter, .NET, SQL
> Server and FastAPI.
>
> Test: - Authentication and session revocation. - Cross-user
> authorization. - Input validation. - SQL injection resistance through
> parameterized ORM/data access. - Rate limiting. - Secrets handling. -
> Sensitive log redaction. - Offline sync and duplicate handling. -
> Arabic RTL and Bangla rendering. - Notification permission handling. -
> AI prompt injection and citation correctness. - Quran and Hadith
> content provenance. - Android and iOS builds.
>
> Add automated tests for critical flows. Create a manual QA checklist
> and bug report template.
>
> Create staging configuration and build instructions. Do not publish to
> public app stores without explicit approval.
>
> Produce a release report with passed tests, failed tests, known
> issues, build artifacts and rollback steps.

### Acceptance criteria

-   [ ] Critical user journeys pass.
-   [ ] No unresolved critical/high security issue.
-   [ ] Content source review is documented.
-   [ ] Android build succeeds.
-   [ ] iOS build succeeds on a supported macOS/Xcode environment.
-   [ ] Staging environment is documented.
-   [ ] Release limitations are clearly stated.

------------------------------------------------------------------------

# 6. Database Design Checklist

Implement the following logical tables. Claude may refine names and
normalization, but must preserve the business concepts and
relationships.

## Identity

-   Users
-   UserProfiles
-   UserPreferences
-   UserDevices
-   RefreshTokens or equivalent

## Prayer

-   PrayerConfigurations
-   PrayerTimes
-   PrayerLogs

## Tasks

-   TaskTemplates
-   TaskTemplateTranslations
-   DailyTasks
-   TaskCompletions
-   TaskVerifications

## Quran

-   QuranSurahs
-   QuranAyahs
-   QuranTranslations
-   QuranTafsir
-   QuranReadingSessions
-   QuranBookmarks
-   QuranQuizQuestions
-   QuranQuizOptions
-   QuranQuizAttempts
-   QuranQuizAnswers

## Hadith

-   HadithCollections
-   Hadiths
-   HadithTranslations
-   HadithGradings
-   HadithReadingSessions
-   HadithQuizQuestions
-   HadithQuizOptions
-   HadithQuizAttempts

## Zikr

-   ZikrItems
-   ZikrTranslations
-   ZikrSessions

## AI

-   AIConversations
-   AIConversationMessages
-   AIMessageSources
-   AIUsageLogs

## Progress and Sync

-   DailyReflections
-   SyncOperations
-   ContentVersions

### Database implementation rules

-   Use foreign keys.
-   Add unique constraints for natural uniqueness.
-   Index user/date queries.
-   Use UTC event timestamps.
-   Store local date separately when business logic depends on the
    user's calendar date.
-   Use optimistic concurrency for mutable synchronized entities.
-   Use migrations; do not rely on manual production schema edits.
-   Avoid storing large Quran/Hadith text repeatedly in user activity
    records. Store stable content references and content versions.

------------------------------------------------------------------------

# 7. API Contract Checklist

Base route: `/api/v1`

All protected endpoints require authentication.

## Authentication

-   `POST /auth/register`
-   `POST /auth/login`
-   `POST /auth/refresh`
-   `POST /auth/logout`
-   `GET /users/me`
-   `PUT /users/me/profile`
-   `PUT /users/me/preferences`

## Dashboard

-   `GET /dashboard/today`
-   `GET /dashboard/summary`
-   `GET /dashboard/calendar`
-   `GET /dashboard/reflection`
-   `POST /dashboard/reflection`
-   `PUT /dashboard/reflection/{id}`
-   `DELETE /dashboard/reflection/{id}`

## Prayer

-   `GET /prayer/times`
-   `PUT /prayer/configuration`
-   `GET /prayer/logs`
-   `POST /prayer/logs`
-   `PUT /prayer/logs/{id}`
-   `GET /prayer/monthly-summary`

## Tasks

-   `GET /tasks/today`
-   `GET /tasks/{id}`
-   `POST /tasks/generate`
-   `POST /tasks/{id}/start`
-   `POST /tasks/{id}/complete`
-   `POST /tasks/{id}/skip`
-   `GET /tasks/history`
-   `GET /tasks/calendar`

## Quran

-   `GET /quran/surahs`
-   `GET /quran/surahs/{number}`
-   `GET /quran/ayahs`
-   `GET /quran/ayahs/{id}`
-   `GET /quran/translation`
-   `GET /quran/tafsir`
-   `GET /quran/bookmarks`
-   `POST /quran/bookmarks`
-   `DELETE /quran/bookmarks/{id}`
-   `POST /quran/reading-sessions`
-   `POST /quran/quiz/generate`
-   `POST /quran/quiz/submit`

## Hadith

-   `GET /hadith/collections`
-   `GET /hadith/daily`
-   `GET /hadith/{id}`
-   `GET /hadith/search`
-   `POST /hadith/reading-sessions`
-   `POST /hadith/quiz/generate`
-   `POST /hadith/quiz/submit`

## Zikr

-   `GET /zikr/library`
-   `GET /zikr/daily`
-   `POST /zikr/sessions`
-   `GET /zikr/history`
-   `GET /zikr/statistics`

## AI

-   `POST /ai/chat`
-   `GET /ai/conversations`
-   `GET /ai/conversations/{id}`
-   `DELETE /ai/conversations/{id}`
-   `POST /ai/task-recommendations`
-   `POST /ai/explain-content`

## Sync

-   `GET /sync/bootstrap`
-   `POST /sync/push`
-   `GET /sync/pull`
-   `GET /sync/status`
-   `POST /sync/resolve-conflict`

Claude must publish request and response DTOs in OpenAPI and add example
payloads. Do not implement endpoints as empty placeholders and mark them
complete.

------------------------------------------------------------------------

# 8. UI Screen Inventory

## Onboarding and account

1.  Splash.
2.  Welcome/onboarding.
3.  Language selection.
4.  Register.
5.  Login.
6.  Profile setup.
7.  Prayer location and calculation setup.
8.  Notification explanation and preferences.

## Main application

9.  Home dashboard.
10. Daily tasks.
11. Task details.
12. Task completion/verification.
13. Prayer dashboard.
14. Prayer history/calendar.
15. Quran Surah list.
16. Quran reader.
17. Quran Tafsir.
18. Quran quiz.
19. Quran quiz result.
20. Hadith collections.
21. Hadith details.
22. Hadith quiz.
23. Hadith quiz result.
24. Zikr library.
25. Tasbeeh counter.
26. AI Companion chat.
27. AI source references.
28. Progress dashboard.
29. Daily reflection.
30. Profile and settings.
31. Offline downloads.
32. Sync status.

Every screen must include loading, empty, error and offline states where
relevant.

------------------------------------------------------------------------

# 9. Content Governance and Source Approval

Before enabling production Quran, Hadith or Tafsir content, create a
source register.

Suggested columns:

  Field             Meaning
  ----------------- ----------------------------------------------
  ContentType       Quran / Translation / Tafsir / Hadith / Zikr
  Provider          Publisher or data provider
  SourceName        Dataset/book/source name
  Edition           Edition or release
  Language          Content language
  License           License or usage permission
  Attribution       Required attribution
  ReferenceScheme   Surah/Ayah or collection/book/number
  Reviewer          Qualified reviewer, where required
  ReviewStatus      Draft / Reviewed / Approved
  Version           Imported content version
  ImportedAtUtc     Import timestamp

Do not ship content with unknown redistribution rights. Use local test
fixtures only until source permission and accuracy are established.

------------------------------------------------------------------------

# 10. Testing Strategy

## Unit tests

-   Domain rules.
-   Task scheduling.
-   Prayer configuration validation.
-   Quiz scoring.
-   Sync operation handling.
-   AI citation validation.

## Integration tests

-   API/database persistence.
-   Authentication.
-   User authorization.
-   Task completion transaction.
-   Quran/Hadith retrieval.
-   Sync idempotency.

## Flutter tests

-   Widget tests.
-   Navigation tests.
-   Localization tests.
-   Arabic RTL tests.
-   Offline persistence tests.

## AI tests

-   Correct source retrieval.
-   Citation integrity.
-   Unsupported question response.
-   No invented religious reference.
-   Prompt injection resistance.
-   Bangla, Arabic and English behavior.
-   Fatwa boundary.

## Manual QA

-   Android real device.
-   iPhone real device.
-   Low network.
-   No network.
-   App killed/restarted.
-   Notification permission denied.
-   Font scaling.
-   Dark mode.
-   Time-zone and date transitions.

------------------------------------------------------------------------

# 11. Environment Variables and Secrets

Create example files only. Never commit actual credentials.

Example backend configuration:

``` text
ASPNETCORE_ENVIRONMENT=Development
ConnectionStrings__DefaultConnection=REPLACE_ME
Jwt__Issuer=REPLACE_ME
Jwt__Audience=REPLACE_ME
Jwt__SigningKey=REPLACE_WITH_SECRET
AiService__BaseUrl=http://localhost:8001
AiService__InternalApiKey=REPLACE_WITH_SECRET
```

Example AI configuration:

``` text
APP_ENV=development
AI_PROVIDER=REPLACE_ME
AI_MODEL=REPLACE_ME
AI_API_KEY=REPLACE_WITH_SECRET
DATABASE_OR_RETRIEVAL_CONFIG=REPLACE_ME
INTERNAL_API_KEY=REPLACE_WITH_SECRET
```

Use local secret stores, environment variables or a managed secret
manager. Do not put API keys in Flutter code.

------------------------------------------------------------------------

# 12. Definition of Done

A feature is complete only when all applicable items are satisfied:

-   [ ] Requirements implemented.
-   [ ] UI connected to real backend/local data.
-   [ ] API validation implemented.
-   [ ] Authorization implemented.
-   [ ] Database migration included.
-   [ ] Loading/empty/error/offline states included.
-   [ ] Unit tests added.
-   [ ] Integration or widget tests added where relevant.
-   [ ] Localization checked.
-   [ ] Logging does not leak secrets or sensitive content.
-   [ ] Documentation updated.
-   [ ] Build succeeds.
-   [ ] Tests actually executed and results reported.
-   [ ] Known limitations documented.

A screen with static sample data is not a completed feature unless
explicitly identified as a prototype.

------------------------------------------------------------------------

# 13. Claude Session Handoff Template

At the end of every Claude session, update
`docs/IMPLEMENTATION_STATUS.md` using this structure:

``` markdown
# Implementation Status

## Current Phase
Phase X — Name

## Completed
- ...

## Files Created/Modified
- ...

## Commands Run
- ...

## Test Results
- Passed:
- Failed:
- Not run:

## Known Issues
- ...

## Decisions Made
- ...

## Next Step
- Exact next phase and task.

## Git Status
- Branch:
- Commit:
- Uncommitted changes:
```

When starting a new Claude session, use this prompt:

> Read `CLAUDE_DEVELOPMENT_PLAN.md`, `docs/IMPLEMENTATION_STATUS.md` and
> `docs/DECISIONS.md`. Inspect the repository and current git status.
> Continue from the exact next incomplete phase. Do not repeat completed
> work. First summarize the current state and proposed work, then
> implement only the next phase.

------------------------------------------------------------------------

# 14. Master Prompt for Claude

Use this once after adding this document to the repository:

> You are the lead software architect and implementation engineer for
> Deen Companion.
>
> Your source of truth is `CLAUDE_DEVELOPMENT_PLAN.md` and the documents
> under `docs/`.
>
> Build the application sequentially according to the phases in the
> plan. Do not skip acceptance criteria. Do not implement multiple major
> phases in one uncontrolled change.
>
> Stack: - Flutter mobile app for Android and iOS. - ASP.NET Core 10 Web
> API. - Microsoft SQL Server. - SQLite offline storage using Drift. -
> Python FastAPI AI service. - RAG over approved Islamic content.
>
> The app supports Bangla, Arabic and English. Initial prayer location
> is Dhaka, Bangladesh and time zone is `Asia/Dhaka`.
>
> Prioritize security, data integrity, accessibility, offline
> reliability and source accuracy. Do not fabricate Quran, Hadith,
> translations, grading or scholarly citations. AI must not issue Fatwas
> or score Iman.
>
> At the beginning of each phase, inspect existing code and explain the
> planned changes. At the end, run tests, report real results, update
> implementation status and identify the next phase.
>
> Start with Phase 0 only. Wait for review before proceeding to Phase 1.

------------------------------------------------------------------------

# 15. Final Product Success Criteria

The personal MVP is successful when the user can:

1.  Use the app on Android and iPhone.
2.  Use Bangla, Arabic and English interfaces.
3.  Configure prayer location and calculation preferences.
4.  View configured prayer times and record Salah.
5.  Receive user-controlled reminders.
6.  Receive small daily tasks.
7.  Read approved Quran content and translations.
8.  Answer Quran comprehension quizzes linked to assigned verses.
9.  Read approved Hadith with source and grading information.
10. Answer Hadith comprehension quizzes.
11. Use Tasbeeh offline.
12. Ask the AI Companion questions and see source references.
13. Review daily activity without an Iman score.
14. Use downloaded learning content offline.
15. Synchronize local changes safely when online.
16. Export or delete personal data.

**Build a trustworthy companion first. Add advanced AI only when it
improves learning without compromising religious accuracy, privacy or
user wellbeing.**
