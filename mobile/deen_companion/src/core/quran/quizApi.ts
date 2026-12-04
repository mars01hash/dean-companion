import { apiClient } from '../api/client';
import type { CreateQuizInput, Quiz, QuizSummary, SelfAssessment, SubmittedAnswer } from './quizTypes';

export const quizApi = {
  create: async (input: CreateQuizInput) => (await apiClient.post<Quiz>('/quran/quizzes', input)).data,
  get: async (id: string) => (await apiClient.get<Quiz>(`/quran/quizzes/${id}`)).data,
  list: async () => (await apiClient.get<QuizSummary[]>('/quran/quizzes')).data,
  submit: async (id: string, answers: SubmittedAnswer[], selfReportedReading: boolean | null) =>
    (await apiClient.post<Quiz>(`/quran/quizzes/${id}/submit`, { answers, selfReportedReading })).data,
  selfAssess: async (id: string, questionId: string, assessment: SelfAssessment) =>
    (await apiClient.put<Quiz>(`/quran/quizzes/${id}/answers/${questionId}/self-assessment`, { assessment })).data,
};
