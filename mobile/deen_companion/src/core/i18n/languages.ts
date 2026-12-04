export const SUPPORTED_LANGUAGES = ['bn', 'ar', 'en'] as const;
export type AppLanguage = (typeof SUPPORTED_LANGUAGES)[number];

export const DEFAULT_LANGUAGE: AppLanguage = 'en';

/** Native names, shown the same way regardless of the current UI language. */
export const LANGUAGE_NATIVE_NAMES: Record<AppLanguage, string> = {
  bn: 'বাংলা',
  ar: 'العربية',
  en: 'English',
};

export function isRtlLanguage(language: AppLanguage): boolean {
  return language === 'ar';
}

export function isSupportedLanguage(value: string | null | undefined): value is AppLanguage {
  return SUPPORTED_LANGUAGES.includes(value as AppLanguage);
}

/** Picks the first supported language from the device's preferred language codes. */
export function pickDeviceLanguage(deviceLanguageCodes: (string | null | undefined)[]): AppLanguage {
  return deviceLanguageCodes.find(isSupportedLanguage) ?? DEFAULT_LANGUAGE;
}
