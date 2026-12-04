import AsyncStorage from '@react-native-async-storage/async-storage';
import { getLocales } from 'expo-localization';
import { I18nManager, Platform } from 'react-native';
import { create } from 'zustand';
import { createJSONStorage, persist } from 'zustand/middleware';

import { i18n } from '../i18n';
import { isRtlLanguage, isSupportedLanguage, pickDeviceLanguage, type AppLanguage } from '../i18n/languages';

export type ThemeMode = 'system' | 'light' | 'dark';

interface PreferencesState {
  language: AppLanguage;
  themeMode: ThemeMode;
  /** True once the user has picked a language on the welcome screen (first launch). */
  languageChosen: boolean;
  setLanguage: (language: AppLanguage) => void;
  setThemeMode: (mode: ThemeMode) => void;
  markLanguageChosen: () => void;
}

function deviceLanguage(): AppLanguage {
  try {
    return pickDeviceLanguage(getLocales().map((l) => l.languageCode));
  } catch {
    return pickDeviceLanguage([]);
  }
}

/**
 * Native platform layout direction (system components such as navigation
 * gestures). Takes full effect after the next app start; the app's own layout
 * flips immediately via the root view direction (D-037).
 */
function syncNativeDirection(language: AppLanguage) {
  if (Platform.OS === 'web') return;
  const rtl = isRtlLanguage(language);
  I18nManager.allowRTL(true);
  if (I18nManager.isRTL !== rtl) I18nManager.forceRTL(rtl);
}

function applyLanguage(language: AppLanguage) {
  void i18n.changeLanguage(language);
  syncNativeDirection(language);
}

const initialLanguage = deviceLanguage();
applyLanguage(initialLanguage);

/**
 * UI preferences kept on the device (so the welcome language and theme work
 * before sign-in). Once signed in, the server preferences are applied on top.
 */
export const usePreferences = create<PreferencesState>()(
  persist(
    (set) => ({
      language: initialLanguage,
      themeMode: 'system',
      languageChosen: false,
      setLanguage: (language) => {
        applyLanguage(language);
        set({ language });
      },
      setThemeMode: (themeMode) => set({ themeMode }),
      markLanguageChosen: () => set({ languageChosen: true }),
    }),
    {
      name: 'dc.preferences',
      version: 1,
      storage: createJSONStorage(() => AsyncStorage),
      partialize: ({ language, themeMode, languageChosen }) => ({ language, themeMode, languageChosen }),
      onRehydrateStorage: () => (state) => {
        if (state && isSupportedLanguage(state.language)) applyLanguage(state.language);
      },
    },
  ),
);
