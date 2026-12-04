# Implementation Status

## Current Phase
Phase 7 — Quran Quiz and Task Verification
(**complete, awaiting owner review**; Phase 8 not started)

History (all 2026-12-04): Phase 0 docs · 1 foundations (Expo, D-019) ·
2 SQL Server, identity, profile · 3 design system, navigation, onboarding ·
4 prayer times and Salah tracking (no default method, D-043) ·
5 daily task engine (D-048–D-052) · 6 Quran content, reader, bookmarks
(Tanzil + QuranEnc, D-053–D-059).

## Completed
**Quiz tied to exact verses (D-060, D-061)**
- A quiz covers 1–10 ayahs of one surah: either a task's assigned range or
  a range the user chooses from the reader.
- Quran task templates can assign an exact passage (`quran:next-passage:5`
  → stored on the task as e.g. `quran:2:6-10`, continuing from the user's
  last position). New template `quran.read-passage-quiz` is **Draft** (Q3),
  so no Quran task is assigned in production yet.
- **No new religious content**: questions are built from the approved text
  and translation only:
  - meaning comprehension (pick the approved translation of an ayah);
  - multiple choice (which ayah comes next);
  - short answer in your own words (never auto-scored; compared afterwards
    with the approved translation and self-assessed);
  - private practical reflection (never scored).
- Every generated question is validated against the source before use.
- Main-lesson questions (interpretation) only from a reviewed bank, which
  stays empty until a qualified reviewer approves questions (D-062).
- Each question stores range, content versions, provenance, generator or bank
  key + version and review status.

**Scoring and submission (D-063)**: one point per correct choice; written
answers never scored; versioned pure scoring, reproducible from stored
answers; submitted once (identical repeat → same result, different → 409);
answers hidden until submission.

**Task verification (D-064)**: a task's quiz completes it (`QuizBased`) with
verification `QuizCompleted` storing score, the app's reading record for the
assigned ayahs that day and the user's optional self-report as separate
facts, with the statement that none of them shows attentive reading.

**Backend**: domain `QuranRange`, `QuranQuiz` (questions, options, attempts,
answers, scoring), `DailyTask.ContentReference` + `CompleteWithQuiz`;
migration `20261204170541_AddQuranQuiz`; `Modules/Quran/Quiz`
(`QuizGenerator`, `QuizBankSeeder`, `QuizEndpoints`, contracts); task passage
assignment in `TaskService`; `DailyTaskDto.Verification`.

**Mobile**: "Quiz yourself" in the reader → choose range → quiz screen
(Arabic in the Quran font, translation options in their language's font,
submit enabled when every choice is answered, optional "I read these ayahs")
→ result review (score, disclaimer, correct answers with references, your
written answers next to the approved translation, self-assessment); quiz
history (Quran tab → Quizzes); task detail shows assigned ayahs, "Read the
ayahs", "Take/Open the quiz" and the verification evidence.

**Follow-up (owner request)**: quizzes in **Bangla or English** regardless
of the app language (D-067), and an **explanation** for every question after
submission: the approved translation of the relevant ayahs with the
translator's own notes (verbatim) and which ayah a wrong choice came from, or
a reviewer's explanation for reviewed questions (D-068). No explanation text
is written by the app or an AI.

**Bug fix found in E2E (D-065)**: a rate-limited (429) or failed (5xx)
token refresh signed the user out and deleted the session; now only an
explicit rejection does, and start-up restore retries.

## Files Created/Modified
- Backend new: `Domain/Quran/{QuranRange,QuranQuiz}.cs`,
  `Infrastructure/Persistence/Configurations/QuranQuizConfigurations.cs`,
  `Migrations/20261204170541_AddQuranQuiz*.cs`,
  `Modules/Quran/Quiz/{QuizGenerator,QuizBankSeeder,QuizContracts,QuizEndpoints}.cs`,
  tests `UnitTests/QuranQuizUnitTests.cs`, `IntegrationTests/QuranQuizTests.cs`
- Backend modified: `Domain/Tasks/{DailyTask,TaskEnums}.cs`, `TaskConfigurations.cs`,
  `AppDbContext.cs`, `Modules/Tasks/{TaskService,TaskContracts}.cs`,
  `Modules/Quran/DeenCompanion.Modules.Quran.csproj`, `Program.cs`, `Startup/DatabaseInitializer.cs`
- Seed: `database/seed/quran-quiz-questions.json` (new, empty bank),
  `database/seed/task-templates.json` (+ `quran.read-passage-quiz`, Draft)
- Mobile new: `src/core/quran/{quizTypes,quizApi,quizHooks}.ts`,
  `src/features/quiz/{QuizScreen,QuizSetupAndHistory}.tsx`,
  routes `src/app/(app)/quiz/{_layout,[id],new,history}.tsx`, test `__tests__/quiz.test.tsx`
- Mobile modified: `src/features/tasks/TaskDetailScreen.tsx`, `src/features/quran/{ReaderScreen,QuranHomeScreen}.tsx`,
  `src/core/tasks/types.ts`, `src/core/auth/session.ts` (D-065), locales,
  `__tests__/{tasks,session}.test.ts(x)`
- Docs: DECISIONS (D-060–D-066), API_SPECIFICATION, DATABASE_DESIGN,
  CONTENT_GOVERNANCE (quiz rules, template register), README, IMPLEMENTATION_STATUS
- Follow-up: migration `*_AddQuizExplanation`; `QuranQuiz.cs`, `QuizBankSeeder.cs`,
  `QuizContracts.cs`, `QuizEndpoints.cs`; mobile `quizTypes.ts`, `quizHooks.ts`,
  `QuizScreen.tsx`, `QuizSetupAndHistory.tsx`, `TaskDetailScreen.tsx`, locales; tests

## Commands Run
- `dotnet build`; `dotnet ef migrations add AddQuranQuiz`; `dotnet test` (unit, integration)
- `npx tsc --noEmit`; `npx expo lint`; `npx jest` (twice)
- API restarted (migration applied; "Reviewed quiz questions added: 0")
- E2E in headless Chrome (twice) + Phase 6 E2E regression; `sqlcmd` checks
  (API temporarily run with a higher auth rate limit for the reload-heavy E2E,
  then restarted with the normal configuration); secret scan

## Test Results
- **Passed**
  - Backend unit **153/153** (+55; + reviewed-explanation rules): range parsing, next passage
    (continue, surah end, 114 → 1), overlap; generator determinism, question
    types, **every option verbatim and mapped to the quiz verses** (50
    seeds), repeated ayahs never distractors, weak questions skipped,
    tampered option / wrong correct answer rejected, **generation validated
    against the real approved files for all 114 surahs**; invalid question
    content (two/no correct options, duplicates, too few options, missing
    reference, options on written questions, generated main lesson, invalid
    range, approval without reviewer, drafts/retired not servable); scoring,
    unanswered, **reproducible score**, single submission and duplicate
    recognition, answer/question mismatches, self-assessment; task passage
    requirement, quiz evidence recorded separately, finished/past tasks;
    bank validation and the shipped bank file.
  - Backend integration **107/107** (+18; + explanations verbatim from the approved Bangla translation and notes): quiz on exact verses with answers
    hidden and verbatim text; stored provenance and versions; correct and
    reproducible score; **duplicate submission (concurrent + retry) →
    same result, different answers → 409**; self-assessment rules; Bangla
    translation; invalid ranges/requests; invalid answers; privacy and auth;
    task quiz uses assigned ayahs, idempotent per task, **verification
    evidence (score, reading record, self-report)**; no-reading case;
    finished and other users' tasks; next passage from reading position;
    reviewed bank (invalid file refused atomically, versioning, range and
    language filtering).
  - Mobile **158/158** (+23, two consecutive runs; placeholder content only; + Bangla quiz from an English app, reader-language default, explanations, reviewer explanations, hidden before submission):
    quiz taking and submission payload, Quran font, Bangla font, attribution,
    result review and disclaimer, self-assessment, task link, load error,
    range setup, task quiz flow and evidence, history, reference parsing,
    **session kept on 429/503 and restore retry (D-065)**.
  - `tsc` clean · `expo lint` clean · AI service 4/4 · secret scan clean.
  - **E2E** (Chrome ↔ API ↔ SQL Server, two runs): reader → quiz on 112:1–4;
    **every shown ayah identical to the Tanzil file and every option verbatim
    from the approved text/translation**; result with disclaimer and correct
    answers; DB: stored score = recomputation from stored answers,
    questions `SourceDerived/AutoValidated/source-derived v1`,
    self-assessment saved; task quiz on assigned 103:1–3 after reading in
    the app → task done, `QuizCompleted|QuizBased`, reading recorded;
    history lists both quizzes; no page errors. Phase 6 E2E still passes.
    Follow-up E2E: English app, reader set to Bangla → quiz defaults to
    Bangla, questions in Bangla; after submission 8 explanation
    translations identical to the reader's approved Bangla text, 4
    translator notes, "your choice is the translation of …" lines.
    (The E2E used a clearly labelled, Retired fixture template + task in
    the dev DB, removed afterwards.)
- **Failed:** none outstanding.
- **Not run:** native Android/iOS.

## Phase 7 Acceptance Criteria
- [x] Quiz is linked to exact assigned verses (range on task and quiz; every question inside it).
- [x] Question source and version are stored (provenance, generator/bank key + version, content versions).
- [x] Score is reproducible (pure versioned scoring; recomputed in unit, integration and E2E).
- [x] Quiz result does not claim to prove reading (disclaimer in API and UI; evidence kept separate).
- [x] Task verification records the actual verification method (`QuizBased`, `QuizCompleted` + evidence).

## Known Issues
- **Q3 open**: the passage-quiz task template is Draft (not assigned) and the
  reviewed bank is empty, so there are no main-lesson questions yet. Quizzes
  are available as practice from the reader.
- Small surahs give overlapping option sets (e.g. 112 has 4 ayahs), and a
  short-answer ayah's translation may appear as an option elsewhere in the
  same quiz; written answers are self-assessed only, so this does not affect
  the score.
- Translation options include QuranEnc's footnote markers (e.g. "[2011]")
  because text is shown verbatim.
- Auth rate limit (10/min) can still refuse a refresh after many rapid
  reloads; the session is now kept and restored later (D-065).
- Bangla/Arabic UI strings need native-speaker review. Native devices untested.

## Decisions Made
- D-060 exact assigned passages · D-061 source-derived questions ·
  D-062 reviewed bank · D-063 scoring, duplicates, reproducibility ·
  D-064 quiz-based verification · D-065 session kept on temporary failures ·
  D-066 quiz API shape · D-067 quiz language · D-068 explanations

## Next Step
- Owner reviews Phase 7 (Quran tab → a surah → "Quiz yourself"; Quizzes list).
- Naming a qualified reviewer (Q3) would allow approving Quran task
  templates and adding reviewed main-lesson questions.
- Then **Phase 8 — Hadith Library and Quiz**: needs Q2 first (Hadith
  datasets, numbering scheme, grading authorities, licences). Candidates will
  be researched and presented for approval before anything is downloaded.

## Git Status
- Branch: `main`
- Commit: none (owner chose not to commit yet)
- Uncommitted changes: all Phase 0–7 files (untracked)
