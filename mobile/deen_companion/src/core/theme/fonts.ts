import { AmiriQuran_400Regular } from '@expo-google-fonts/amiri-quran';
import { Inter_400Regular, Inter_600SemiBold, Inter_700Bold } from '@expo-google-fonts/inter';
import {
  NotoNaskhArabic_400Regular,
  NotoNaskhArabic_600SemiBold,
  NotoNaskhArabic_700Bold,
} from '@expo-google-fonts/noto-naskh-arabic';
import {
  NotoSansBengali_400Regular,
  NotoSansBengali_600SemiBold,
  NotoSansBengali_700Bold,
} from '@expo-google-fonts/noto-sans-bengali';

import type { AppLanguage } from '../i18n/languages';

/**
 * Bundled fonts (SIL Open Font License 1.1, D-035):
 * - Bangla UI: Noto Sans Bengali
 * - Arabic UI and Arabic content: Noto Naskh Arabic
 * - English UI: Inter
 * Custom fonts need one family per weight on Android/iOS, so weights map to families.
 */
export const FONT_ASSETS = {
  Inter_400Regular,
  Inter_600SemiBold,
  Inter_700Bold,
  NotoSansBengali_400Regular,
  NotoSansBengali_600SemiBold,
  NotoSansBengali_700Bold,
  NotoNaskhArabic_400Regular,
  NotoNaskhArabic_600SemiBold,
  NotoNaskhArabic_700Bold,
  AmiriQuran_400Regular,
};

export type FontWeightName = 'regular' | 'semibold' | 'bold';
export type Script = 'latin' | 'bengali' | 'arabic' | 'quran';

const FAMILIES: Record<Script, Record<FontWeightName, keyof typeof FONT_ASSETS>> = {
  latin: { regular: 'Inter_400Regular', semibold: 'Inter_600SemiBold', bold: 'Inter_700Bold' },
  bengali: {
    regular: 'NotoSansBengali_400Regular',
    semibold: 'NotoSansBengali_600SemiBold',
    bold: 'NotoSansBengali_700Bold',
  },
  arabic: {
    regular: 'NotoNaskhArabic_400Regular',
    semibold: 'NotoNaskhArabic_600SemiBold',
    bold: 'NotoNaskhArabic_700Bold',
  },
  // One weight: the Quran text is never bolded or restyled.
  quran: { regular: 'AmiriQuran_400Regular', semibold: 'AmiriQuran_400Regular', bold: 'AmiriQuran_400Regular' },
};

export function scriptForLanguage(language: AppLanguage): Script {
  return language === 'bn' ? 'bengali' : language === 'ar' ? 'arabic' : 'latin';
}

export function fontFamily(script: Script, weight: FontWeightName = 'regular'): string {
  return FAMILIES[script][weight];
}

/**
 * Bengali and Arabic glyphs need more vertical room than Latin to avoid clipped
 * marks (Bengali vowel signs, Arabic diacritics).
 */
export function lineHeightFor(script: Script, fontSize: number): number {
  const factor = script === 'latin' ? 1.4 : script === 'bengali' ? 1.6 : script === 'arabic' ? 1.75 : 2.1;
  return Math.round(fontSize * factor);
}
