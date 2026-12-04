# Database Design — Deen Companion

Status: **Identity and profile tables implemented (Phase 2)** — migrations
`InitialIdentityAndProfile`, `AddLocationAndOnboarding` (Phase 3), `AddPrayer` (Phase 4), `AddTasks` (Phase 5), `AddQuran` (Phase 6) and `AddQuranQuiz` (Phase 7). Other modules are logical design only; their
physical columns are finalised in the phase that implements them.

## 1. Conventions

| Concern | Rule |
|---|---|
| Engine | Microsoft SQL Server (dev: SQL Server 2022 Linux container) via EF Core 10 |
| Offline | SQLite via `expo-sqlite` on device (replaces Drift, D-019); mirrors only the subset needed offline |
| Keys | `uniqueidentifier` (GUID) PKs for user and synchronised data; small reference tables (e.g. Surah 1–114) may use natural int keys |
| Schemas | Per module: `identity`, `profile`, `prayer`, `tasks`, `quran`, `hadith`, `zikr`, `ai`, `progress`, `sync`, `content` |
| Time | `datetimeoffset` columns suffixed `Utc`, always written as UTC (+00:00) via `TimeProvider`; `date` columns `LocalDate` when logic depends on the user's day; user's IANA time zone stored in preferences |
| Concurrency | `rowversion` on mutable synchronised entities |
| Numbers | `decimal(5,2)` for scores/percentages; `int` for counts |
| Soft delete | Only where sync/audit needs it (`DeletedAtUtc`); otherwise hard delete. Data export/delete (R-DATA) must cover all user tables |
| Integrity | Foreign keys everywhere; unique constraints for natural uniqueness; indexes on `(UserId, LocalDate)` |
| Migrations | EF Core migrations committed to source control; no manual production edits |
| Content | Activity rows store content references + `ContentVersionId`, never copied Quran/Hadith text |

## 2. Logical tables by module

### Identity and profile — **implemented (Phase 2)**
| Table | Columns / constraints |
|---|---|
| `identity.Users` (+ Identity `Roles`, `UserRoles`, `UserClaims`, `UserLogins`, `UserTokens`, `RoleClaims`) | ASP.NET Core Identity user, GUID `Id`, unique normalised email/user name, `PasswordHash` (Identity v3 PBKDF2), lockout fields, `CreatedAtUtc` |
| `profile.UserProfiles` | PK/FK `UserId` (1:1, cascade delete), `DisplayName` nvarchar(100) null, `LearningLevel` (string enum) null, `OnboardingCompletedAtUtc` null (Phase 3), `CreatedAtUtc`, `UpdatedAtUtc`, `RowVersion` rowversion |
| `profile.UserPreferences` | PK/FK `UserId` (1:1, cascade), `Language` varchar(5) CHECK IN ('bn','ar','en'), `ThemeMode`, `TimeZoneId` varchar(64) (IANA), `DailyTaskLimit` CHECK 1–10, `PreferredTaskDurationMinutes` CHECK 1–60, `NotificationsEnabled`, `QuietHoursStart`/`QuietHoursEnd` time null (CHECK both-or-neither), `LocationName` nvarchar(100), `Latitude`/`Longitude` decimal(9,6) with CHECK ranges, `LocationSource` (Default/Preset/Device/Manual) — Phase 3, D-036; `UpdatedAtUtc`, `RowVersion` |
| `identity.UserDevices` | PK `Id`, FK `UserId` (cascade), `InstallId` varchar(100), `Platform` (Android/Ios/Web), `Name` null, `CreatedAtUtc`, `LastSeenAtUtc`; **unique (UserId, InstallId)**. Push token column added in Phase 12 |
| `identity.RefreshTokens` | PK `Id`, FK `UserId` (cascade), `FamilyId` (= session id `sid`, indexed), `DeviceId` FK null (no action), `TokenHash` char(64) SHA-256 hex **unique** (token itself never stored), `CreatedAtUtc`, `ExpiresAtUtc`, `RevokedAtUtc` null, `RevokedReason` (Rotated/Logout/ReuseDetected), `ReplacedByTokenId`, `RowVersion` |

Enums are stored as strings (max 32). Deleting a user cascades to profile,
preferences, devices and refresh tokens (supports R-DATA account deletion).

### Prayer — **implemented (Phase 4, D-044/D-045)**
| Table | Columns / constraints |
|---|---|
| `prayer.PrayerConfigurations` | PK/FK `UserId` (cascade); `Method`, `AsrMethod`, `HighLatitudeRule` (string enums); `FajrAdjustment`…`IshaAdjustment` int CHECK −30..30; `Version` CHECK ≥ 1; `CreatedAtUtc`, `UpdatedAtUtc`, `RowVersion`. No row = not configured (no default, D-043). Location/time zone come from `profile.UserPreferences` |
| `prayer.PrayerTimes` | PK `Id`; FK `UserId` (cascade); `LocalDate` date; `FajrUtc`, `SunriseUtc`, `DhuhrUtc`, `AsrUtc`, `MaghribUtc`, `IshaUtc` datetimeoffset (CHECK strictly increasing); inputs: `Method`, `AsrMethod`, applied `HighLatitudeRule`, six adjustments, `Latitude`/`Longitude` decimal(9,6), `TimeZoneId`, `ConfigurationVersion`, `Engine` (e.g. "adhan-js 4.4.6"), `GeneratedAtUtc`, `UpdatedAtUtc`; **unique (UserId, LocalDate)** |
| `prayer.PrayerLogs` | PK `Id`; FK `UserId` (cascade); `LocalDate` date; `Prayer` (Fajr…Isha); `Status` (NotMarked/Completed/Missed/Excused/CompletedLate); `Source` (SelfReported); `CreatedAtUtc`, `UpdatedAtUtc`, `RowVersion`; **unique (UserId, LocalDate, Prayer)** |

### Tasks: **implemented (Phase 5, D-048 to D-051)**
| Table | Columns / constraints |
|---|---|
| `tasks.TaskTemplates` | PK `Id`; `Key` unique; `Category`, `TaskType`, `CompletionMethod`, `DurationMinutes` (CHECK 1-60), `Difficulty`, `ScheduledWindow`, `ContentReference`, `ContentKind` (Generic/Religious), `ReviewStatus` (Draft/Reviewed/Approved/Retired), `ReviewedBy`, `ReviewNote`, `Version`; CHECK: Religious + Approved requires `ReviewedBy` |
| `tasks.TaskTemplateTranslations` | PK (`TemplateId`, `Language`); `Title` (max 120), `Instructions` (max 600) |
| `tasks.DailyTasks` | PK `Id`; FK `UserId` (cascade), FK `TemplateId` (restrict); `LocalDate`; `TemplateVersion`; snapshot `Category`, `DurationMinutes`, `CompletionMethod`; `SortOrder`; `GentleRestart`; `Status` (Pending/InProgress/Completed/Skipped); `GenerationSource`; `StartedAtUtc`; `RowVersion`; **unique (UserId, LocalDate, TemplateId)** |
| `tasks.TaskCompletions` | PK `Id`; FK `DailyTaskId` unique (cascade); `Method`; `Note` (max 500, private); `CompletedAtUtc` |
| `tasks.TaskVerifications` | PK `Id`; FK `DailyTaskId` unique (cascade); `Status` (SelfReported/Verified/NotVerified); `Method`; `RecordedAtUtc` |

### Content register and Quran: **implemented (Phase 6, D-053/D-054)**
| Table | Columns / constraints |
|---|---|
| `content.ContentVersions` | PK `Id`; `ContentType` (QuranText/QuranTranslation/…); `SourceKey` + `Version` **unique**; provider, source name, edition, language, licence, licence URL, attribution, source/updates/download URLs, reference scheme, `Checksum` (SHA-256), `SourceNotice` (verbatim), `ReviewStatus`, `ApprovedBy`, `ApprovalNote`, `IsFixture`, `IsActive`, `ImportedAtUtc` |
| `quran.QuranSurahs` | PK (`TextVersionId`, `Number`); CHECK 1-114; Arabic/transliterated/English names, `AyahCount`, `RevelationType`, `RevelationOrder` (from Tanzil metadata) |
| `quran.QuranAyahs` | PK (`TextVersionId`, `SurahNumber`, `AyahNumber`); `Text` nvarchar(max) verbatim; `Bismillah` (source's separate line) |
| `quran.QuranTranslations` | PK (`TranslationVersionId`, `SurahNumber`, `AyahNumber`); `Text`, `Footnotes` verbatim |
| `quran.QuranBookmarks` | PK `Id`; FK `UserId`; `SurahNumber`, `AyahNumber` (version-independent), `Note`; **unique (UserId, Surah, Ayah)** |
| `quran.QuranReadingSessions` | PK `Id` (client-generated); FK `UserId`, `TextVersionId`; `LocalDate`; start/end surah+ayah; `DurationSeconds` (CHECK 0-21600); `StartedAtUtc`, `LastActivityAtUtc`; `RowVersion` |

### Quran quiz: **implemented (Phase 7, D-060 to D-064)**
| Table | Columns / constraints |
|---|---|
| `quran.QuranQuizQuestions` | PK `Id`; `Provenance` (ReviewedBank/SourceDerived); `Type`; `Status` (Draft/Approved/Retired/AutoValidated); exact range `Surah`, `AyahFrom`, `AyahTo` (CHECK); FK `TextVersionId`, `TranslationVersionId`; `Language`; `PromptKey` or reviewed `PromptText`; `ReferenceAnswer`; `SourceKey` + `SourceVersion` (bank key or generator); `ReviewedBy` (CHECK: Approved ⇒ reviewer); `Explanation` (reviewed bank text, ≤2000; migration `AddQuizExplanation`) |
| `quran.QuranQuizOptions` | PK `Id`; FK `QuestionId` (cascade); `Position` (unique per question); `Text` (verbatim copy); `IsCorrect`; `SourceSurah`, `SourceAyah` |
| `quran.QuranQuizAttempts` | PK `Id`; FK `UserId`; FK `DailyTaskId` (**unique when not null**); exact range (CHECK ≤ 10 ayahs); `Language`; FK text/translation versions; `GeneratorVersion`; `ScoringVersionUsed`; `Status`; `CorrectCount`/`ScoredCount` (CHECK); `SelfReportedReading`; `LocalDate`; `CreatedAtUtc`, `SubmittedAtUtc`; `RowVersion` |
| `quran.QuranQuizAnswers` | PK (`AttemptId`, `QuestionId`); `Position` (unique per attempt); `SelectedOptionId`; `TextAnswer` (≤1000, private); `IsCorrect` (null for written); `SelfAssessment`; `AnsweredAtUtc` |

Phase 7 also added `tasks.DailyTasks.ContentReference` (exact assigned
range, e.g. `quran:2:6-10`) and quiz evidence columns on
`tasks.TaskVerifications` (`QuizAttemptId`, `QuizCorrect`, `QuizScored`,
`ReadingRecorded`, `SelfReportedReading`; status `QuizCompleted`).
No Tafsir table (no approved source, D-056).

### Hadith (Phase 8)
HadithCollections · Hadiths (collection, book, number per numbering scheme,
Arabic text, narrator) · HadithTranslations · HadithGradings (one row per
grading authority/source — never a single flattened grade) ·
HadithReadingSessions · HadithQuizQuestions · HadithQuizOptions ·
HadithQuizAttempts.

### Zikr (Phase 9)
ZikrItems (Arabic, transliteration, source reference, source-backed count
nullable) · ZikrTranslations · ZikrSessions (append-only; client
`OperationId` unique; `TargetType = SourceBacked/Personal`).

### AI (Phase 10)
AIConversations · AIConversationMessages · AIMessageSources (validated
citation → content id + version) · AIUsageLogs (tokens, latency, error code;
no prompt text by default).

### Progress, sync and content (Phases 6, 11, 13)
DailyReflections (private, editable, rowversion; conflicting versions
preserved) · SyncOperations (unique `OperationId`, entity, status, server
cursor) · ContentVersions (content type, source register id, edition,
checksum, imported at, review status).

## 3. Sync conflict policies (Phase 13)

| Entity | Policy |
|---|---|
| PrayerLogs | Latest valid user update wins; audit trail if needed |
| ZikrSessions, Reading sessions | Append-only, dedupe by OperationId |
| Bookmarks | Merge by (user, content identity) |
| DailyReflections | Optimistic concurrency; preserve conflicting versions |
| Quiz attempts | Immutable once submitted |

## 4. Seed data policy

Development seed (Phase 2): an optional seed user created at API start-up in
Development only when `DevSeed:Email` and `DevSeed:Password` are set via
user-secrets — no credentials in source. Migrations are applied at start-up
only when `Database:ApplyMigrationsOnStartup` is true (Development default).

`database/seed/` will contain only: development user fixtures (no real
credentials), generic non-controversial task templates marked by review
status, and **clearly labelled non-production** content fixtures until a
source is approved in `CONTENT_GOVERNANCE.md`.
