import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { usePreferences } from '../state/preferences';
import { tasksApi } from './tasksApi';
import type { DailyTask, TodayTasks } from './types';

/** Task text is language-specific, so the language is part of every cache key. */
export const taskKeys = {
  today: (language: string) => ['tasks', 'today', language] as const,
  task: (id: string, language: string) => ['tasks', 'task', id, language] as const,
  history: (from: string, to: string, language: string) => ['tasks', 'history', from, to, language] as const,
  all: ['tasks'] as const,
};

const useLanguage = () => usePreferences((s) => s.language);

export function useTodayTasks() {
  const language = useLanguage();
  return useQuery({ queryKey: taskKeys.today(language), queryFn: tasksApi.getToday });
}

export function useTask(id: string) {
  const language = useLanguage();
  return useQuery({ queryKey: taskKeys.task(id, language), queryFn: () => tasksApi.getTask(id) });
}

export function useTaskHistory(from: string, to: string) {
  const language = useLanguage();
  return useQuery({ queryKey: taskKeys.history(from, to, language), queryFn: () => tasksApi.getHistory(from, to) });
}

type Action = { id: string; action: 'start' } | { id: string; action: 'skip' } | { id: string; action: 'complete'; note?: string | null };

/** Start / complete / skip a task; updates the cached lists with the server's answer. */
export function useTaskAction() {
  const client = useQueryClient();
  const language = useLanguage();
  return useMutation({
    mutationFn: (input: Action): Promise<DailyTask> => {
      switch (input.action) {
        case 'start':
          return tasksApi.start(input.id);
        case 'skip':
          return tasksApi.skip(input.id);
        case 'complete':
          return tasksApi.complete(input.id, input.note?.trim() || null);
      }
    },
    onSuccess: (task) => {
      client.setQueryData(taskKeys.task(task.id, language), task);
      client.setQueryData<TodayTasks>(taskKeys.today(language), (today) =>
        today ? { ...today, tasks: today.tasks.map((t) => (t.id === task.id ? task : t)) } : today,
      );
    },
    onSettled: () => void client.invalidateQueries({ queryKey: taskKeys.all }),
  });
}
