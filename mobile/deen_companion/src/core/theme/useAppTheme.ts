import { useColorScheme } from 'react-native';

import { usePreferences, type ThemeMode } from '../state/preferences';
import { fontFamily, lineHeightFor, scriptForLanguage, type FontWeightName, type Script } from './fonts';
import { darkTheme, lightTheme, type AppTheme } from './theme';

export function resolveTheme(mode: ThemeMode, systemScheme: string | null | undefined): AppTheme {
  const effective = mode === 'system' ? systemScheme : mode;
  return effective === 'dark' ? darkTheme : lightTheme;
}

export function useAppTheme(): AppTheme {
  const mode = usePreferences((s) => s.themeMode);
  const systemScheme = useColorScheme();
  return resolveTheme(mode, systemScheme);
}

/** Font helpers for the current UI language. */
export function useTypography() {
  const language = usePreferences((s) => s.language);
  const script = scriptForLanguage(language);
  return {
    script,
    font: (weight: FontWeightName = 'regular', override?: Script) => fontFamily(override ?? script, weight),
    lineHeight: (fontSize: number, override?: Script) => lineHeightFor(override ?? script, fontSize),
  };
}
