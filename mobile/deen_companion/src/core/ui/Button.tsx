import Ionicons from '@expo/vector-icons/Ionicons';
import type { ComponentProps } from 'react';
import { ActivityIndicator, Pressable, View } from 'react-native';

import { useAppTheme } from '../theme/useAppTheme';
import { AppText } from './AppText';

export type ButtonVariant = 'primary' | 'secondary' | 'ghost' | 'danger';

export interface ButtonProps {
  label: string;
  onPress: () => void;
  variant?: ButtonVariant;
  busy?: boolean;
  disabled?: boolean;
  icon?: ComponentProps<typeof Ionicons>['name'];
  /** Extra context for screen readers when the label alone is ambiguous. */
  accessibilityHint?: string;
  testID?: string;
  fullWidth?: boolean;
}

export function Button({
  label,
  onPress,
  variant = 'primary',
  busy,
  disabled,
  icon,
  accessibilityHint,
  testID,
  fullWidth = true,
}: ButtonProps) {
  const theme = useAppTheme();
  const inactive = !!disabled || !!busy;
  const palette = {
    primary: { bg: theme.colors.primary, fg: theme.colors.onPrimary, border: theme.colors.primary },
    secondary: { bg: theme.colors.surface, fg: theme.colors.primary, border: theme.colors.border },
    ghost: { bg: 'transparent', fg: theme.colors.primary, border: 'transparent' },
    danger: { bg: theme.colors.dangerSoft, fg: theme.colors.danger, border: theme.colors.dangerSoft },
  }[variant];

  return (
    <Pressable
      testID={testID}
      onPress={onPress}
      disabled={inactive}
      accessibilityRole="button"
      accessibilityLabel={label}
      accessibilityHint={accessibilityHint}
      accessibilityState={{ disabled: inactive, busy: !!busy }}
      style={({ pressed }) => ({
        minHeight: theme.touchTarget,
        alignSelf: fullWidth ? 'stretch' : 'flex-start',
        borderRadius: theme.radius.md,
        borderWidth: 1,
        borderColor: palette.border,
        backgroundColor: palette.bg,
        paddingHorizontal: theme.spacing(2.5),
        justifyContent: 'center',
        opacity: inactive ? 0.55 : pressed ? 0.85 : 1,
      })}
    >
      <View style={{ flexDirection: 'row', alignItems: 'center', justifyContent: 'center', gap: theme.spacing(1) }}>
        {busy ? (
          <ActivityIndicator color={palette.fg} />
        ) : icon ? (
          <Ionicons name={icon} size={20} color={palette.fg} accessibilityElementsHidden importantForAccessibility="no" />
        ) : null}
        <AppText variant="body" weight="semibold" style={{ color: palette.fg }}>
          {label}
        </AppText>
      </View>
    </Pressable>
  );
}
