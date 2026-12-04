import { createInstance } from 'i18next';
import { initReactI18next } from 'react-i18next';

import { DEFAULT_LANGUAGE, SUPPORTED_LANGUAGES } from './languages';
import ar from './locales/ar.json';
import bn from './locales/bn.json';
import en from './locales/en.json';

export const resources = {
  en: { translation: en },
  bn: { translation: bn },
  ar: { translation: ar },
} as const;

// App-owned instance (not the i18next global singleton), initialised once,
// synchronously, when this module is first imported, so it is always ready
// before any component or store uses it. The active language is owned by the
// preferences store (src/core/state/preferences.ts).
const i18n = createInstance();
void i18n.use(initReactI18next).init({
  resources,
  lng: DEFAULT_LANGUAGE,
  fallbackLng: DEFAULT_LANGUAGE,
  supportedLngs: [...SUPPORTED_LANGUAGES],
  interpolation: { escapeValue: false }, // React already escapes output
  initAsync: false, // resources are bundled, so init synchronously
  returnNull: false,
});

export { i18n };
