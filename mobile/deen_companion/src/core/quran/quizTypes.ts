import type { ContentSource } from './types';

/** DTOs mirroring DeenCompanion.Modules.Quran.Quiz. */
export type QuizQuestionType = 'MultipleChoice' | 'ShortAnswer' | 'MeaningComprehension' | 'MainLesson' | 'PracticalReflection';
export type QuizProvenance = 'ReviewedBank' | 'SourceDerived';
export type QuizStatus = 'Open' | 'Submitted';
export type SelfAssessment = 'Matches' | 'Partly' | 'NotYet';
export type PromptKey = 'meaning-of-ayah' | 'next-ayah' | 'own-words' | 'reflection';

export interface QuizOption {
  id: string;
  text: string;
  /** Only after submission. */
  reference: string | null;
  /** Only after submission. */
  isCorrect: boolean | null;
}

export interface QuizAyah {
  surah: number;
  ayah: number;
  reference: string;
  text: string;
}

export interface QuizAnswer {
  selectedOptionId: string | null;
  text: string | null;
  /** Null for written answers: never auto-scored. */
  isCorrect: boolean | null;
  selfAssessment: SelfAssessment | null;
}

/** One ayah in an explanation: verbatim Arabic, approved translation and the translator's own notes. */
export interface ExplanationAyah {
  reference: string;
  arabic: string;
  translation: string;
  footnotes: string | null;
}

/**
 * After submission. Never written by the app or an AI: 'source' = approved
 * translation + translator's notes (verbatim); 'reviewed' = a qualified
 * reviewer's explanation (bank questions).
 */
export interface QuizExplanation {
  kind: 'source' | 'reviewed';
  ayahs: ExplanationAyah[];
  /** For a wrong choice: the ayah whose text was picked. */
  chosenReference: string | null;
  reviewedText: string | null;
  reviewedBy: string | null;
  attribution: string;
}

export interface QuizQuestion {
  id: string;
  position: number;
  type: QuizQuestionType;
  provenance: QuizProvenance;
  reference: string;
  promptKey: PromptKey | null;
  promptText: string | null;
  shownAyahs: QuizAyah[];
  /** 'translation' (approved translation), 'quran' (Arabic ayah text) or 'text' (reviewed bank text). */
  optionKind: 'translation' | 'quran' | 'text';
  language: string;
  scored: boolean;
  options: QuizOption[];
  answer: QuizAnswer | null;
  referenceAnswer: string | null;
  explanation: QuizExplanation | null;
}

export interface QuizScore {
  correct: number;
  scored: number;
  written: number;
  scoringVersion: number;
}

export interface QuizTaskLink {
  taskId: string;
  completed: boolean;
  readingRecorded: boolean | null;
}

export interface Quiz {
  id: string;
  surah: number;
  fromAyah: number;
  toAyah: number;
  reference: string;
  language: string;
  status: QuizStatus;
  questions: QuizQuestion[];
  score: QuizScore | null;
  selfReportedReading: boolean | null;
  task: QuizTaskLink | null;
  text: ContentSource;
  translation: ContentSource;
  generatorVersion: number;
  disclaimer: string;
  createdAtUtc: string;
  submittedAtUtc: string | null;
}

export interface QuizSummary {
  id: string;
  reference: string;
  surah: number;
  fromAyah: number;
  toAyah: number;
  status: QuizStatus;
  correct: number | null;
  scored: number | null;
  dailyTaskId: string | null;
  createdAtUtc: string;
  submittedAtUtc: string | null;
}

/** Quiz languages = approved translation languages. */
export const QUIZ_LANGUAGES = ['bn', 'en'] as const;
export type QuizLanguage = (typeof QUIZ_LANGUAGES)[number];

export type CreateQuizInput = ({ dailyTaskId: string } | { surah: number; fromAyah: number; toAyah: number }) & { language?: QuizLanguage };

export interface SubmittedAnswer {
  questionId: string;
  optionId: string | null;
  text: string | null;
}

export const MAX_QUIZ_AYAHS = 10;

/** Parses a task's exact assignment, e.g. "quran:112:1-4". */
export function parseQuranReference(reference: string | null): { surah: number; from: number; to: number } | null {
  const match = reference ? /^quran:(\d+):(\d+)(?:-(\d+))?$/.exec(reference) : null;
  if (!match) return null;
  const surah = Number(match[1]);
  const from = Number(match[2]);
  const to = Number(match[3] ?? match[2]);
  return surah >= 1 && surah <= 114 && from >= 1 && to >= from ? { surah, from, to } : null;
}
