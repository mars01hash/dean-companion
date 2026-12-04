/** DTOs mirroring DeenCompanion.Modules.Tasks. */
export type TaskCategory =
  | 'Salah'
  | 'Quran'
  | 'Hadith'
  | 'Zikr'
  | 'Dua'
  | 'IslamicKnowledge'
  | 'Character'
  | 'Family'
  | 'Reflection';

export type TaskDisplayStatus = 'Pending' | 'InProgress' | 'Completed' | 'Skipped' | 'NotDone';
export type VerificationStatus = 'SelfReported' | 'Verified' | 'NotVerified' | 'QuizCompleted';
export type CompletionMethod = 'SelfReported' | 'InAppReading' | 'QuizBased' | 'CounterBased';

/** How completion was verified; for a quiz, the score, the app's reading record and the self-report are separate facts. */
export interface TaskVerification {
  status: VerificationStatus;
  method: CompletionMethod;
  recordedAtUtc: string;
  quizAttemptId: string | null;
  quizCorrect: number | null;
  quizScored: number | null;
  readingRecorded: boolean | null;
  selfReportedReading: boolean | null;
}
export type ScheduledWindow = 'Anytime' | 'Morning' | 'Afternoon' | 'Evening';

export interface DailyTask {
  id: string;
  localDate: string;
  templateKey: string;
  templateVersion: number;
  category: TaskCategory;
  taskType: 'Action' | 'Reading' | 'Reflection' | 'Counter' | 'Quiz';
  completionMethod: CompletionMethod;
  durationMinutes: number;
  difficulty: 'Easy' | 'Moderate';
  scheduledWindow: ScheduledWindow;
  contentReference: string | null;
  title: string;
  instructions: string;
  language: string;
  status: TaskDisplayStatus;
  verificationStatus: VerificationStatus | null;
  generationSource: 'TemplateEngine';
  startedAtUtc: string | null;
  completedAtUtc: string | null;
  completionNote: string | null;
  verification: TaskVerification | null;
}

export interface TodayTasks {
  localDate: string;
  gentleRestart: boolean;
  dailyTaskLimit: number;
  tasks: DailyTask[];
}

export const isOpen = (task: DailyTask) => task.status === 'Pending' || task.status === 'InProgress';
