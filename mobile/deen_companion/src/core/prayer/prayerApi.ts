import { ApiError, apiClient } from '../api/client';
import type { LocalDate } from './time';
import type {
  DailyPrayer,
  MonthlySummary,
  PrayerConfiguration,
  PrayerLog,
  PrayerStatus,
  SubmitPrayerTimesRequest,
  UpdatePrayerConfigurationRequest,
} from './types';

export const prayerApi = {
  /** Returns null when the user has not chosen a calculation method yet (404). */
  getConfiguration: async (): Promise<PrayerConfiguration | null> => {
    try {
      return (await apiClient.get<PrayerConfiguration>('/prayer/configuration')).data;
    } catch (error) {
      if (error instanceof ApiError && error.status === 404) return null;
      throw error;
    }
  },
  updateConfiguration: async (body: UpdatePrayerConfigurationRequest) =>
    (await apiClient.put<PrayerConfiguration>('/prayer/configuration', body)).data,
  submitTimes: async (date: LocalDate, body: SubmitPrayerTimesRequest) => {
    await apiClient.put(`/prayer/times/${date}`, body);
  },
  getLogs: async (from: LocalDate, to: LocalDate) =>
    (await apiClient.get<PrayerLog[]>('/prayer/logs', { params: { from, to } })).data,
  createLog: async (localDate: LocalDate, prayer: DailyPrayer, status: PrayerStatus) =>
    (await apiClient.post<PrayerLog>('/prayer/logs', { localDate, prayer, status })).data,
  updateLog: async (id: string, status: PrayerStatus) =>
    (await apiClient.put<PrayerLog>(`/prayer/logs/${id}`, { status })).data,
  getMonthlySummary: async (year: number, month: number) =>
    (await apiClient.get<MonthlySummary>('/prayer/monthly-summary', { params: { year, month } })).data,
};
