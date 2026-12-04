import AsyncStorage from '@react-native-async-storage/async-storage';

import type { AyahRange, SurahList } from './types';

/**
 * Device copy of Quran content the user has opened, so it can be read
 * offline. Content is stored exactly as received from the server (verbatim,
 * with its source/version/attribution) and keyed by text + translation
 * versions so an updated source never mixes with an older copy.
 * Full offline download management arrives in Phase 13.
 */
const PREFIX = 'dc.quran.';
const INDEX_KEY = `${PREFIX}downloaded`;

const surahKey = (surah: number, languages: string[]) => `${PREFIX}surah.${surah}.${[...languages].sort().join('-') || 'none'}`;

async function readJson<T>(key: string): Promise<T | null> {
  try {
    const raw = await AsyncStorage.getItem(key);
    return raw ? (JSON.parse(raw) as T) : null;
  } catch {
    return null;
  }
}

export const quranCache = {
  saveList: async (list: SurahList) => {
    await AsyncStorage.setItem(`${PREFIX}surahs`, JSON.stringify(list)).catch(() => undefined);
  },
  loadList: () => readJson<SurahList>(`${PREFIX}surahs`),

  saveSurah: async (surah: number, languages: string[], range: AyahRange) => {
    try {
      await AsyncStorage.setItem(surahKey(surah, languages), JSON.stringify(range));
      const index = new Set((await readJson<number[]>(INDEX_KEY)) ?? []);
      index.add(surah);
      await AsyncStorage.setItem(INDEX_KEY, JSON.stringify([...index]));
    } catch {
      // Storage full or unavailable: reading still works online.
    }
  },
  loadSurah: (surah: number, languages: string[]) => readJson<AyahRange>(surahKey(surah, languages)),

  /** Surah numbers with at least one copy on this device. */
  downloaded: async () => new Set((await readJson<number[]>(INDEX_KEY)) ?? []),
};
