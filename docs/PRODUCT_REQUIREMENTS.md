# Product Requirements — Deen Companion (Personal MVP)

Source of truth: `CLAUDE_DEEN_COMPANION_DEVELOPMENT_PLAN.md` §1–2, §8, §15.
This document restates them as testable requirements. Requirement IDs are
referenced by later phases and tests.

## 1. Vision

A private, multilingual Islamic learning and daily accountability app that
helps one initial user build sustainable habits through small daily tasks,
Salah tracking, Quran and Hadith learning, Zikr, reflections and
source-grounded AI assistance. Architecture must allow later multi-user
expansion without premature enterprise complexity.

## 2. Users and context

| Item | Value |
|---|---|
| Initial audience | One personal user (the owner) |
| Platforms | Android, iOS |
| UI languages | Bangla `bn`, Arabic `ar` (RTL), English `en` |
| Initial location | Dhaka, Bangladesh (user-changeable) |
| Time zone | `Asia/Dhaka` (stored per user, not hardcoded in logic) |
| Data model | Cloud (SQL Server) + offline (SQLite/Drift) |

## 3. MVP modules and requirements

| ID | Module | Key requirements | Phase |
|---|---|---|---|
| R-AUTH | Authentication & profile | Register, login, rotating refresh tokens, logout revokes session, profile, cross-user isolation | 2 |
| R-PREF | Language & preferences | `bn`/`ar`/`en`, correct RTL, persisted preferences, light/dark theme | 1, 3 |
| R-ONB | Onboarding | Language, location (manual allowed), time zone, learning level, task capacity/duration, notification explanation before permission | 3 |
| R-PRAY | Prayer & Salah | Configurable coordinates, calculation method, Asr method, high-latitude rule, per-prayer adjustments; statuses `NotMarked`/`Completed`/`Missed`/`Excused`/`CompletedLate`; self-reported label; one record per prayer per day; monthly history | 4 |
| R-HOME | Home dashboard | Real data: greeting, local date, next prayer, prayer status, today's tasks, shortcuts, activity summary | 11 |
| R-TASK | Daily task engine | Template-driven only; per-user daily limit; generated once per user/date; start/complete/skip; completion ≠ verification; no growing backlog; Draft content never assigned | 5 |
| R-QURAN | Quran reader | Approved sources only; Surah/Ayah references; translation attribution visible; bookmarks; last position; reading sessions; content version traceable | 6 |
| R-QQUIZ | Quran quiz | Linked to exact assigned verses; question provenance/version; reproducible score; does not claim to prove reading | 7 |
| R-HADITH | Hadith library & quiz | Full source metadata; source-specific grading with provenance; no AI-inferred authenticity; fixtures clearly non-production | 8 |
| R-ZIKR | Zikr & Tasbeeh | Offline counter, persists across restart, personal targets labelled as personal, source-backed counts only with reference, sync without duplicates | 9 |
| R-AI | AI Companion | RAG over approved content, structured citations validated against retrieved records, insufficient-evidence response, Fatwa boundary, keys server-side only | 10 |
| R-PROG | Progress & reflection | Factual, non-judgmental progress; private, editable, deletable reflections; no Iman score | 11 |
| R-SYNC | Offline & sync | Client OperationId, idempotent push, cursor pull, per-entity conflict policy, visible sync status | 13 |
| R-NOTIF | Notifications | User-controlled categories, per-prayer toggles, quiet hours, time-zone aware, reschedule on config change, no duplicates, works when denied | 12 |
| R-DATA | Data rights | User can export and delete personal data | 14 (design from 2) |

## 4. Non-negotiable content and wellbeing rules

1. Quran Arabic text only from a verified, legally usable source; never
   generated, paraphrased or reconstructed by an LLM; exact text preserved.
2. Every verse stores Surah and Ayah numbers; translations and Tafsir record
   language, author/translator, source and version.
3. Every Hadith preserves, where available: collection, book, number, Arabic
   text, narrator, translation source, grading, grading authority, edition.
4. No Hadith is labelled with a grade from an AI guess; disputed gradings are
   shown per source.
5. AI must not invent verses/Hadith/references, issue personal Fatwas, claim
   scholarly authority, present disputed matters as unanimous, judge faith,
   or claim to have verified unobservable actions.
6. The app distinguishes: self-reported completion, app-recorded reading
   activity, quiz performance, (future) audio assessment.
7. Gentle reminders; no shaming; no Iman score; reminders can be paused and
   task load reduced; missed tasks do not accumulate.

## 5. Out of scope for the MVP

Social feed/profiles/leaderboards; AI Fatwa; AI-generated source text;
continuous microphone monitoring; detecting when the user is free; Iman or
spiritual-worth score; voice conversation and recitation assessment;
payments/subscriptions; admin portal.

## 6. Screen inventory

Listed in the plan §8 (32 screens). Every screen includes loading, empty,
error and offline states where relevant. A screen backed by static sample
data is a prototype, not a completed feature.

## 7. Success criteria

The MVP succeeds when the user can do all 16 items in plan §15 (use on
Android and iPhone; three languages; prayer config and Salah logging;
reminders; daily tasks; approved Quran with quizzes; approved Hadith with
grading info and quizzes; offline Tasbeeh; AI with source references;
activity review without Iman score; offline downloaded content; safe sync;
export/delete personal data).

## 8. Open product questions (to resolve before the phase that needs them)

| # | Question | Needed by |
|---|---|---|
| Q1 | ~~Which Quran Arabic text edition and which Bangla/English translations are approved?~~ **Resolved: Tanzil Uthmani 1.1; QuranEnc english_saheeh 1.1.2 and bengali_rwwad 1.1.4 (D-053).** | Phase 6 |
| Q2 | Which Hadith dataset(s) and grading authorities are approved? | Phase 8 |
| Q3 | Who acts as qualified content reviewer for task templates, Zikr and quiz banks? | Phase 5 |
| Q4 | ~~Default prayer calculation method and Asr method for Dhaka.~~ **Resolved 2026-12-04: no default — the user must choose (D-043).** | Phase 4 |
| Q7 | Should numbers be shown in Bangla digits (১২৩) / Arabic-Indic digits (١٢٣) in those UIs? Currently Western digits. | Phase 11 |
| Q5 | AI model provider and data-processing terms acceptable to the user. | Phase 10 |
| Q6 | Hosting target for the backend/DB/AI service for beta (local, VPS, Azure…). | Phase 14 |
