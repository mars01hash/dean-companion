import type { ReactNode } from 'react';
import { Text, type TextProps, type TextStyle } from 'react-native';

import type { FontWeightName, Script } from '../theme/fonts';
import { useAppTheme, useTypography } from '../theme/useAppTheme';

export type TextVariant = 'display' | 'title' | 'heading' | 'body' | 'label' | 'caption';
export type TextTone = 'default' | 'muted' | 'primary' | 'danger' | 'success' | 'onPrimary';

const WEIGHTS: Record<TextVariant, FontWeightName> = {
  display: 'bold',
  title: 'bold',
  heading: 'semibold',
  body: 'regular',
  label: 'semibold',
  caption: 'regular',
};

export interface AppTextProps extends Omit<TextProps, 'children'> {
  children: ReactNode;
  variant?: TextVariant;
  tone?: TextTone;
  weight?: FontWeightName;
  /**
   * Force a script, e.g. `arabic` for Arabic source text shown inside a
   * Bangla or English UI: uses Noto Naskh Arabic and right-to-left writing.
   */
  script?: Script;
  align?: TextStyle['textAlign'];
}

/**
 * All app text goes through this component so the font family follows the UI
 * language (Inter / Noto Sans Bengali / Noto Naskh Arabic) and line heights
 * leave room for Bengali and Arabic marks. Respects system font scaling.
 */
export function AppText({ children, variant = 'body', tone = 'default', weight, script, align, style, ...rest }: AppTextProps) {
  const theme = useAppTheme();
  const typography = useTypography();
  const size = theme.typography[variant];
  const color = {
    default: theme.colors.text,
    muted: theme.colors.textMuted,
    primary: theme.colors.primary,
    danger: theme.colors.danger,
    success: theme.colors.success,
    onPrimary: theme.colors.onPrimary,
  }[tone];

  return (
    <Text
      accessibilityRole={variant === 'display' || variant === 'title' || variant === 'heading' ? 'header' : undefined}
      maxFontSizeMultiplier={2}
      {...rest}
      style={[
        {
          color,
          fontSize: size,
          lineHeight: typography.lineHeight(size, script),
          fontFamily: typography.font(weight ?? WEIGHTS[variant], script),
          textAlign: align ?? 'auto',
          ...(script === 'arabic' || script === 'quran' ? { writingDirection: 'rtl' as const } : null),
        },
        style,
      ]}
    >
      {children}
    </Text>
  );
}
