import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import * as Crypto from 'expo-crypto';
import { useEffect, useRef } from 'react';
import { AppState } from 'react-native';

import { ApiError } from '../api/client';
import { usePreferences } from '../state/preferences';
import { quranCache } from './offlineCache';
import { quranApi } from './quranApi';
import { defaultTranslationLanguages, useReaderSettings } from './readerSettings';
import type { AyahRange, Bookmark, SurahList, WithOrigin } from './types';

export const quranKeys = {
  sources: ['quran', 'sources'] as const,
  surahs: ['quran', 'surahs'] as const,
  surah: (n: number, languages: string[]) => ['quran', 'surah', n, ...languages] as const,
  bookmarks: ['quran', 'bookmarks'] as const,
  latest: ['quran', 'latest'] as const,
  downloaded: ['quran', 'downloaded'] as const,
};

const isOffline = (error: unknown) => error instanceof ApiError && (error.kind === 'network' || error.kind === 'timeout');

/** Online first; when the network is unavailable, fall back to the device copy. */
async function withOfflineFallback<T>(online: () => Promise<T>, save: (data: T) => Promise<void>, load: () => Promise<T | null>): Promise<WithOrigin<T>> {
  try {
    const data = await online();
    await save(data);
    return { data, fromCache: false };
  } catch (error) {
    if (isOffline(error)) {
      const cached = await load();
      if (cached) return { data: cached, fromCache: true };
    }
    throw error;
  }
}

export function useQuranSources() {
  return useQuery({ queryKey: quranKeys.sources, queryFn: quranApi.getSources });
}

export function useSurahList() {
  return useQuery<WithOrigin<SurahList>>({
    queryKey: quranKeys.surahs,
    queryFn: () => withOfflineFallback(quranApi.getSurahs, quranCache.saveList, quranCache.loadList),
  });
}

export function useTranslationLanguages() {
  const chosen = useReaderSettings((s) => s.translationLanguages);
  const uiLanguage = usePreferences((s) => s.language);
  return chosen ?? defaultTranslationLanguages(uiLanguage);
}

export function useSurah(surah: number) {
  const languages = useTranslationLanguages();
  const client = useQueryClient();
  return useQuery<WithOrigin<AyahRange>>({
    queryKey: quranKeys.surah(surah, languages),
    // Keep showing the same surah while a different translation choice loads (no blank flash).
    placeholderData: (previous) => (previous?.data.surah.number === surah ? previous : undefined),
    queryFn: async () => {
      const result = await withOfflineFallback(
        () => quranApi.getSurah(surah, languages),
        (data) => quranCache.saveSurah(surah, languages, data),
        () => quranCache.loadSurah(surah, languages),
      );
      void client.invalidateQueries({ queryKey: quranKeys.downloaded });
      return result;
    },
  });
}

export function useDownloadedSurahs() {
  return useQuery({ queryKey: quranKeys.downloaded, queryFn: quranCache.downloaded });
}

export function useBookmarks() {
  return useQuery({ queryKey: quranKeys.bookmarks, queryFn: quranApi.getBookmarks });
}

/** Adds or removes the bookmark on one ayah. */
export function useToggleBookmark() {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async ({ surah, ayah, existing }: { surah: number; ayah: number; existing?: Bookmark }) => {
      if (existing) await quranApi.removeBookmark(existing.id);
      else await quranApi.addBookmark(surah, ayah);
    },
    onSettled: () => void client.invalidateQueries({ queryKey: quranKeys.bookmarks }),
  });
}

export function useLatestReadingSession() {
  return useQuery({ queryKey: quranKeys.latest, queryFn: quranApi.getLatestSession });
}

export const SESSION_FLUSH_MS = 30_000;

/**
 * Records app-observed reading of a surah: which ayahs were on screen and for
 * how long the reader was in the foreground. Sent as soon as the reader shows
 * its first ayahs (so the position survives a killed app or closed tab), then
 * every 30 s, when the app goes to the background and when the reader closes;
 * the client-generated id
 * makes retries idempotent. This records activity — it does not claim that
 * the user read attentively (plan §2.4).
 */
export function useReadingSession(surah: number) {
  const client = useQueryClient();
  const setLastPosition = useReaderSettings((s) => s.setLastPosition);
  // Created in the effect (not during render): a fresh session per opened surah.
  const state = useRef<{ id: string; first: number | null; last: number | null; activeMs: number; resumedAt: number; sentMs: number } | null>(null);
  const flushRef = useRef<() => void>(() => undefined);

  useEffect(() => {
    const s = { id: Crypto.randomUUID(), first: null as number | null, last: null as number | null, activeMs: 0, resumedAt: Date.now(), sentMs: -1 };
    state.current = s;
    const elapsed = () => s.activeMs + (s.resumedAt ? Date.now() - s.resumedAt : 0);
    const flush = () => {
      if (s.first === null || s.last === null) return;
      const duration = Math.round(elapsed() / 1000);
      if (duration === s.sentMs) return;
      s.sentMs = duration;
      void quranApi
        .recordSession({ id: s.id, startSurah: surah, startAyah: s.first, endSurah: surah, endAyah: s.last, durationSeconds: duration })
        .then(() => client.invalidateQueries({ queryKey: quranKeys.latest }))
        .catch(() => undefined); // offline: the local last position still works
    };

    flushRef.current = flush;
    const timer = setInterval(flush, SESSION_FLUSH_MS);
    const sub = AppState.addEventListener('change', (next) => {
      if (next === 'active') {
        s.resumedAt = Date.now();
      } else if (s.resumedAt) {
        s.activeMs += Date.now() - s.resumedAt;
        s.resumedAt = 0;
        flush();
      }
    });
    return () => {
      clearInterval(timer);
      sub.remove();
      flush();
    };
  }, [surah, client]);

  /** Call with the ayah numbers currently visible. */
  return (visibleAyahs: number[]) => {
    const s = state.current;
    if (visibleAyahs.length === 0 || !s) return;
    const low = Math.min(...visibleAyahs);
    const high = Math.max(...visibleAyahs);
    const isFirstSighting = s.first === null;
    s.first = s.first === null ? low : Math.min(s.first, low);
    s.last = s.last === null ? high : Math.max(s.last, high);
    setLastPosition({ surah, ayah: low });
    if (isFirstSighting) flushRef.current(); // record the session start immediately
  };
}
