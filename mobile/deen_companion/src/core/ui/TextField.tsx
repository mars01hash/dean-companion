import { TextInput, View, type TextInputProps } from 'react-native';

import { useAppTheme, useTypography } from '../theme/useAppTheme';
import { AppText } from './AppText';

export type TextFieldProps = Omit<TextInputProps, 'style'> & {
  label: string;
  error?: string | null;
  hint?: string;
};

export function TextField({ label, error, hint, testID, ...input }: TextFieldProps) {
  const theme = useAppTheme();
  const typography = useTypography();
  const describedBy = error ?? hint;

  return (
    <View style={{ gap: theme.spacing(0.5) }}>
      <AppText variant="label">{label}</AppText>
      <TextInput
        testID={testID}
        accessibilityLabel={label}
        accessibilityHint={describedBy ?? undefined}
        aria-invalid={!!error}
        placeholderTextColor={theme.colors.textMuted}
        maxFontSizeMultiplier={2}
        style={{
          minHeight: theme.touchTarget,
          borderWidth: error ? 2 : 1,
          borderRadius: theme.radius.sm,
          borderColor: error ? theme.colors.danger : theme.colors.border,
          backgroundColor: theme.colors.surface,
          color: theme.colors.text,
          paddingHorizontal: theme.spacing(1.5),
          fontSize: theme.typography.body,
          fontFamily: typography.font('regular'),
          textAlign: 'auto',
        }}
        {...input}
      />
      {error ? (
        <AppText variant="caption" tone="danger" accessibilityLiveRegion="polite" testID={testID ? `${testID}-error` : undefined}>
          {error}
        </AppText>
      ) : hint ? (
        <AppText variant="caption" tone="muted">
          {hint}
        </AppText>
      ) : null}
    </View>
  );
}
