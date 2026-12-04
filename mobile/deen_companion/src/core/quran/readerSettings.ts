import AsyncStorage from '@react-native-async-storage/async-storage';
import { create } from 'zustand';
import { createJSONStorage, persist } from 'zustand/middleware';

export const QURAN_FONT_SIZES = { min: 22, max: 44, step: 3, default: 30 } as const;
export const TRANSLATION_FONT_SIZES = { min: 14, max: 24, step: 2, default: 16 } as const;

export interface LastPosition {
  surah: number;
  ayah: number;
}

interface ReaderSettings {
  quranFontSize: number;
  translationFontSize: number;
  /** Translation languages shown under the Arabic (subset of en, bn); null = follow the UI language. */
  translationLanguages: string[] | null;
  /** Last position read on this device (works offline). */
  lastPosition: LastPosition | null;
  setQuranFontSize: (size: number) => void;
  setTranslationFontSize: (size: number) => void;
  setTranslationLanguages: (languages: string[]) => void;
  setLastPosition: (position: LastPosition) => void;
}

const clamp = (value: number, range: { min: number; max: number }) => Math.min(range.max, Math.max(range.min, value));

/** Reader preferences kept on the device (font sizes, translations, last position). */
export const useReaderSettings = create<ReaderSettings>()(
  persist(
    (set) => ({
      quranFontSize: QURAN_FONT_SIZES.default,
      translationFontSize: TRANSLATION_FONT_SIZES.default,
      translationLanguages: null,
      lastPosition: null,
      setQuranFontSize: (size) => set({ quranFontSize: clamp(size, QURAN_FONT_SIZES) }),
      setTranslationFontSize: (size) => set({ translationFontSize: clamp(size, TRANSLATION_FONT_SIZES) }),
      setTranslationLanguages: (translationLanguages) => set({ translationLanguages }),
      setLastPosition: (lastPosition) => set({ lastPosition }),
    }),
    { name: 'dc.quranReader', version: 1, storage: createJSONStorage(() => AsyncStorage) },
  ),
);

/** Default translation under the Arabic: the UI language, or English for an Arabic UI. */
export function defaultTranslationLanguages(uiLanguage: string): string[] {
  return [uiLanguage === 'ar' ? 'en' : uiLanguage];
}
