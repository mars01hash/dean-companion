import { apiClient } from '../api/client';
import type { AyahRange, Bookmark, QuranSources, ReadingSession, SurahList } from './types';

export interface ReadingSessionInput {
  id: string;
  startSurah: number;
  startAyah: number;
  endSurah: number;
  endAyah: number;
  durationSeconds: number;
}

export const quranApi = {
  getSources: async () => (await apiClient.get<QuranSources>('/quran/sources')).data,
  getSurahs: async () => (await apiClient.get<SurahList>('/quran/surahs')).data,
  getSurah: async (surah: number, languages: string[]) =>
    (await apiClient.get<AyahRange>(`/quran/surahs/${surah}`, { params: { translations: languages.join(',') } })).data,
  getBookmarks: async () => (await apiClient.get<Bookmark[]>('/quran/bookmarks')).data,
  addBookmark: async (surah: number, ayah: number) => (await apiClient.post<Bookmark>('/quran/bookmarks', { surah, ayah })).data,
  removeBookmark: async (id: string) => {
    await apiClient.delete(`/quran/bookmarks/${id}`);
  },
  recordSession: async (input: ReadingSessionInput) => (await apiClient.post<ReadingSession>('/quran/reading-sessions', input)).data,
  /** Last reading position; null when the user has not read yet (204). */
  getLatestSession: async () => {
    const response = await apiClient.get<ReadingSession | ''>('/quran/reading-sessions/latest');
    return response.status === 204 || !response.data ? null : response.data;
  },
};
