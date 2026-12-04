/**
 * Design tokens: deep emerald primary, warm ivory background, soft gold accent.
 * Text/background pairs meet WCAG AA (≥ 4.5:1) in both themes — see
 * __tests__/theme.test.ts. Gold is decorative only (not used for body text).
 */
export interface AppTheme {
  dark: boolean;
  colors: {
    primary: string;
    onPrimary: string;
    primarySoft: string;
    accent: string;
    accentSoft: string;
    background: string;
    surface: string;
    surfaceAlt: string;
    text: string;
    textMuted: string;
    border: string;
    success: string;
    danger: string;
    dangerSoft: string;
    overlay: string;
  };
  /** Type scale in px; line heights come from the active script (fonts.ts). */
  typography: { display: number; title: number; heading: number; body: number; label: number; caption: number };
  spacing: (multiplier: number) => number;
  radius: { sm: number; md: number; lg: number; pill: number };
  /** Minimum touch target (Android 48dp / iOS 44pt). */
  touchTarget: number;
  maxContentWidth: number;
}

const shared = {
  typography: { display: 30, title: 24, heading: 19, body: 16, label: 14, caption: 13 },
  spacing: (multiplier: number) => multiplier * 8,
  radius: { sm: 8, md: 14, lg: 20, pill: 999 },
  touchTarget: 48,
  maxContentWidth: 560,
};

export const lightTheme: AppTheme = {
  dark: false,
  colors: {
    primary: '#0B5D46',
    onPrimary: '#FFFFFF',
    primarySoft: '#E3F0EA',
    accent: '#B8913A',
    accentSoft: '#F5ECD7',
    background: '#FBF7EE',
    surface: '#FFFFFF',
    surfaceAlt: '#F4EEE1',
    text: '#1C2421',
    textMuted: '#55615C',
    border: '#E4DCCB',
    success: '#1D6E45',
    danger: '#A8261E',
    dangerSoft: '#FBEAE9',
    overlay: 'rgba(15, 21, 19, 0.45)',
  },
  ...shared,
};

export const darkTheme: AppTheme = {
  dark: true,
  colors: {
    primary: '#4FBF98',
    onPrimary: '#04281D',
    primarySoft: '#173A30',
    accent: '#D9B565',
    accentSoft: '#3A3120',
    background: '#0F1513',
    surface: '#18211E',
    surfaceAlt: '#1F2A26',
    text: '#ECEFEA',
    textMuted: '#A3B0AA',
    border: '#2A3531',
    success: '#6BD39C',
    danger: '#F2B8B5',
    dangerSoft: '#3A1F1E',
    overlay: 'rgba(0, 0, 0, 0.6)',
  },
  ...shared,
};
