import { apiClient } from '../api/client';
import type { DailyTask, TodayTasks } from './types';

export const tasksApi = {
  /** Today's tasks; the server generates them once per local day if needed. */
  getToday: async () => (await apiClient.get<TodayTasks>('/tasks/today')).data,
  getTask: async (id: string) => (await apiClient.get<DailyTask>(`/tasks/${id}`)).data,
  start: async (id: string) => (await apiClient.post<DailyTask>(`/tasks/${id}/start`)).data,
  complete: async (id: string, note: string | null) => (await apiClient.post<DailyTask>(`/tasks/${id}/complete`, { note })).data,
  skip: async (id: string) => (await apiClient.post<DailyTask>(`/tasks/${id}/skip`)).data,
  getHistory: async (from: string, to: string) =>
    (await apiClient.get<DailyTask[]>('/tasks/history', { params: { from, to } })).data,
};
