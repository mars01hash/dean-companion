import { Platform } from 'react-native';

import { isRtlLanguage, type AppLanguage } from './languages';

export type LayoutDirection = 'ltr' | 'rtl';

export function directionFor(language: AppLanguage): LayoutDirection {
  return isRtlLanguage(language) ? 'rtl' : 'ltr';
}

/**
 * Applies document-level direction and language on web (screen readers, text
 * selection, browser behaviour). On native, the root view's `direction` style
 * flips layout immediately; switching the platform-wide I18nManager RTL flag
 * (which requires an app reload) is handled in Phase 3 with onboarding.
 */
export function applyDocumentDirection(language: AppLanguage): void {
  if (Platform.OS !== 'web' || typeof document === 'undefined') return;
  document.documentElement.dir = directionFor(language);
  document.documentElement.lang = language;
}
