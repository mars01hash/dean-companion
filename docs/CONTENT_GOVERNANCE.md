# Content Governance — Deen Companion

Status: **no content source is approved.** The register below is empty by
design. No Quran, translation, Tafsir, Hadith, grading or Zikr content may be
imported as production content until a row is completed and marked
`Approved`.

## 1. Rules

1. Quran Arabic text, translations, Tafsir, Hadith text, Hadith numbers,
   gradings and Zikr references are **never generated, paraphrased or
   reconstructed by an LLM** (including by the coding assistant building this
   app).
2. Source text is imported verbatim by a scripted, repeatable importer that
   records a checksum and `ContentVersion`. Corrections create a new version;
   no silent edits.
3. Content with unknown redistribution rights is not shipped. Scraping is
   not allowed unless the source's terms permit it.
4. Until a source is approved, only **test fixtures** are used. Fixtures:
   * live under a `fixtures/` or `test` path, never in production seed;
   * carry `IsFixture = true` / `ReviewStatus = Draft`;
   * are visibly labelled "TEST CONTENT — NOT FOR RELIGIOUS USE" in any UI;
   * use placeholder strings, not real verses or Hadith typed from memory.
5. Hadith grading is stored per grading authority; disagreement is shown, not
   flattened. No AI-inferred grading is stored.
6. Zikr counts are shown as source-backed only with a reference; otherwise the
   user sets a target labelled "personal".
7. Task templates and quiz banks with religious content start as `Draft` and
   require review before assignment.
8. The AI may only cite records present in the approved retrieval index;
   citations are validated before display.

## 2. Review workflow

`Draft` → (accuracy + licence checked by reviewer) → `Reviewed` → (owner
approves for release) → `Approved`. Only `Approved` content is served as
production content. Reviewer identity (Q3 in PRODUCT_REQUIREMENTS) is open.

## 3. Source register

| ContentType | Provider | SourceName | Edition | Language | License | Attribution | ReferenceScheme | Reviewer | ReviewStatus | Version | ImportedAtUtc |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Quran (Arabic text) | Tanzil Project | Tanzil Quran Text (Uthmani) | Uthmani/Hafs; site-default options (pause marks, sajdah, superscript alef, tatweel); metadata quran-data.xml | ar | CC BY 3.0; verbatim only, no changes | "Quran text: Tanzil Project (tanzil.net), Uthmani v1.1, CC BY 3.0" + copyright block | surah:ayah, 114 / 6236 | Owner (source selection); text verified by Tanzil | Approved | 1.1 | 2026-12-04 (dev DB) |
| Translation | QuranEnc.com | English translation, Noor International Center (`english_saheeh`) | CSV v1.1.2-csv.1, last update 2025-06-24 | en | QuranEnc terms: unmodified, credit publisher + QuranEnc, state version, keep info block, keep updated | "English translation: Noor International Center, via QuranEnc.com (version 1.1.2)" | surah:ayah (6236) | Owner (source selection) | Approved | 1.1.2 | 2026-12-04 |
| Translation | QuranEnc.com | Bengali translation, Rowwad Translation Center (`bengali_rwwad`) | CSV v1.1.4-csv.1, last update 2026-11-23 | bn | QuranEnc terms (as above) | "Bengali translation: Rowwad Translation Center…, via QuranEnc.com (version 1.1.4)" | surah:ayah (6236) | Owner (source selection) | Approved | 1.1.4 | 2026-12-04 |
| Tafsir | — | none approved | — | — | — | — | — | — | — | — | — |
| Hadith | — | none yet (Phase 8, Q2) | — | — | — | — | — | — | — | — | — |

Files, checksums and full metadata: `database/content/*/manifest.json`
(D-053, D-054). Before any public or commercial release, obtain written
confirmation from Tanzil, QuranEnc and the translation publishers. Check the
publishers' update URLs periodically (QuranEnc requires keeping
translations up to date): a new version is imported as a new
`ContentVersion`, never by editing existing text.

## 4. Task templates (Phase 5)

Source of truth: `database/seed/task-templates.json` (versioned; loaded at
API start-up). Rules (D-048): only `Approved` templates are assigned;
`Religious` templates need a named qualified reviewer before approval
(database CHECK). Current state:

| Kind | Status | Count | Notes |
|---|---|---|---|
| Generic | Approved (generic baseline) | 11 | No religious text, reward claims or rulings. Written by the development assistant; **not scholar-reviewed**; the owner may retire any. |
| Religious | Draft | 5 | Quran reading, Quran passage + quiz (Phase 7, `quran:next-passage:5`), Zikr, Dua, Hadith. Never assigned until reviewed (Q3). |

Bangla/Arabic template text needs native-speaker review.

## 5. Quran quiz questions (Phase 7)

* **Source-derived** questions (D-061) contain only verbatim approved text
  and translation of the quiz's exact ayahs; correctness follows from the
  source itself; each is validated against the source before use and stores
  its range, content versions, generator key and version.
* **Interpretation** (main lesson) only from the reviewed bank
  `database/seed/quran-quiz-questions.json` (D-062): Approved only with a
  named qualified reviewer; currently **empty** (Q3).
* Written answers are never auto-scored; the user compares them with the
  approved translation.
* **Explanations** (D-068) are only the approved translation and the
  translator's own footnotes (verbatim), or a reviewer's explanation with
  the reviewer's name. The app and AI never write explanations; Tafsir only
  from an approved Tafsir source.
* No AI-generated questions. If added later they must use only the assigned
  approved content and pass the same validation.

## 6. Open decisions

* ~~Q1 Quran Arabic edition and Bangla/English translations~~ resolved (D-053).
* Q2 Hadith datasets, numbering scheme and grading authorities (Phase 8).
* Q3 Qualified reviewer for religious content.
* Whether Tafsir is included in the MVP (only if an approved source exists).
