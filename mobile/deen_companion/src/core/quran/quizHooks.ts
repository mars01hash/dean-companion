import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { taskKeys } from '../tasks/hooks';
import { quranKeys, useTranslationLanguages } from './hooks';
import { quizApi } from './quizApi';
import { QUIZ_LANGUAGES, type CreateQuizInput, type Quiz, type QuizLanguage, type SelfAssessment, type SubmittedAnswer } from './quizTypes';

export const quizKeys = {
  quiz: (id: string) => ['quran', 'quiz', id] as const,
  list: ['quran', 'quizzes'] as const,
};

const isQuizLanguage = (l: string): l is QuizLanguage => (QUIZ_LANGUAGES as readonly string[]).includes(l);

/** Default quiz language: the reader's first chosen translation, else the UI language (English for an Arabic UI). */
export function useDefaultQuizLanguage(): QuizLanguage {
  const languages = useTranslationLanguages();
  return languages.find(isQuizLanguage) ?? 'en';
}

export function useQuiz(id: string) {
  return useQuery({ queryKey: quizKeys.quiz(id), queryFn: () => quizApi.get(id) });
}

export function useQuizHistory() {
  return useQuery({ queryKey: quizKeys.list, queryFn: quizApi.list });
}

/** Starts a quiz (for a task, the server returns the task's existing quiz if there is one). */
export function useCreateQuiz() {
  const client = useQueryClient();
  return useMutation({
    mutationFn: (input: CreateQuizInput) => quizApi.create(input),
    onSuccess: (quiz) => {
      client.setQueryData(quizKeys.quiz(quiz.id), quiz);
      void client.invalidateQueries({ queryKey: quizKeys.list });
    },
  });
}

function useStoreQuiz() {
  const client = useQueryClient();
  return (quiz: Quiz) => {
    client.setQueryData(quizKeys.quiz(quiz.id), quiz);
    void client.invalidateQueries({ queryKey: quizKeys.list });
    void client.invalidateQueries({ queryKey: quranKeys.latest });
    if (quiz.task) void client.invalidateQueries({ queryKey: taskKeys.all });
  };
}

export function useSubmitQuiz(id: string) {
  const store = useStoreQuiz();
  return useMutation({
    mutationFn: ({ answers, selfReportedReading }: { answers: SubmittedAnswer[]; selfReportedReading: boolean | null }) =>
      quizApi.submit(id, answers, selfReportedReading),
    onSuccess: store,
  });
}

export function useSelfAssess(id: string) {
  const store = useStoreQuiz();
  return useMutation({
    mutationFn: ({ questionId, assessment }: { questionId: string; assessment: SelfAssessment }) => quizApi.selfAssess(id, questionId, assessment),
    onSuccess: store,
  });
}
