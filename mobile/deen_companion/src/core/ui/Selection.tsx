import Ionicons from '@expo/vector-icons/Ionicons';
import type { ReactNode } from 'react';
import { Pressable, View } from 'react-native';

import { useAppTheme } from '../theme/useAppTheme';
import { AppText } from './AppText';

export function Chip(props: { label: string; selected: boolean; onPress: () => void; testID?: string }) {
  const { label, selected, onPress, testID } = props;
  const theme = useAppTheme();
  return (
    <Pressable
      testID={testID}
      onPress={onPress}
      accessibilityRole="radio"
      accessibilityLabel={label}
      accessibilityState={{ selected, checked: selected }}
      style={({ pressed }) => ({
        minHeight: theme.touchTarget,
        paddingHorizontal: theme.spacing(2),
        justifyContent: 'center',
        borderRadius: theme.radius.pill,
        borderWidth: 1,
        borderColor: selected ? theme.colors.primary : theme.colors.border,
        backgroundColor: selected ? theme.colors.primary : theme.colors.surface,
        opacity: pressed ? 0.85 : 1,
      })}
    >
      <AppText tone={selected ? 'onPrimary' : 'default'}>{label}</AppText>
    </Pressable>
  );
}

export function ChipRow({ children, label }: { children: ReactNode; label?: string }) {
  const theme = useAppTheme();
  return (
    <View
      accessibilityRole="radiogroup"
      accessibilityLabel={label}
      style={{ flexDirection: 'row', flexWrap: 'wrap', gap: theme.spacing(1) }}
    >
      {children}
    </View>
  );
}

/** Full-width radio option with an optional description (e.g. a city). */
export function OptionRow(props: {
  title: string;
  description?: string;
  selected: boolean;
  onPress: () => void;
  testID?: string;
}) {
  const { title, description, selected, onPress, testID } = props;
  const theme = useAppTheme();
  return (
    <Pressable
      testID={testID}
      onPress={onPress}
      accessibilityRole="radio"
      accessibilityLabel={description ? `${title}, ${description}` : title}
      accessibilityState={{ selected, checked: selected }}
      style={({ pressed }) => ({
        minHeight: theme.touchTarget,
        flexDirection: 'row',
        alignItems: 'center',
        gap: theme.spacing(1.5),
        paddingVertical: theme.spacing(1.25),
        paddingHorizontal: theme.spacing(1.5),
        borderRadius: theme.radius.sm,
        borderWidth: 1,
        borderColor: selected ? theme.colors.primary : theme.colors.border,
        backgroundColor: selected ? theme.colors.primarySoft : theme.colors.surface,
        opacity: pressed ? 0.85 : 1,
      })}
    >
      <Ionicons
        name={selected ? 'radio-button-on' : 'radio-button-off'}
        size={22}
        color={selected ? theme.colors.primary : theme.colors.textMuted}
        accessibilityElementsHidden
        importantForAccessibility="no"
      />
      <View style={{ flex: 1 }}>
        <AppText weight={selected ? 'semibold' : 'regular'}>{title}</AppText>
        {description ? (
          <AppText variant="caption" tone="muted">
            {description}
          </AppText>
        ) : null}
      </View>
    </Pressable>
  );
}

/** Accessible number stepper (screen readers can adjust it with swipe up/down). */
export function Stepper(props: {
  label: string;
  value: number;
  min: number;
  max: number;
  onChange: (value: number) => void;
  formatValue?: (value: number) => string;
  /** Amount added/removed per press (default 1). */
  step?: number;
  decreaseLabel: string;
  increaseLabel: string;
  testID?: string;
}) {
  const { label, value, min, max, onChange, formatValue = String, step = 1, decreaseLabel, increaseLabel, testID } = props;
  const theme = useAppTheme();
  const change = (direction: number) => onChange(Math.min(max, Math.max(min, value + direction * step)));

  return (
    <View
      testID={testID}
      accessible
      accessibilityRole="adjustable"
      accessibilityLabel={label}
      accessibilityValue={{ min, max, now: value, text: formatValue(value) }}
      accessibilityActions={[{ name: 'increment' }, { name: 'decrement' }]}
      onAccessibilityAction={(e) => change(e.nativeEvent.actionName === 'increment' ? 1 : -1)}
      style={{ flexDirection: 'row', alignItems: 'center', gap: theme.spacing(2) }}
    >
      <StepButton testID={testID} icon="remove" label={decreaseLabel} disabled={value <= min} onPress={() => change(-1)} />
      <AppText variant="heading" testID={testID ? `${testID}-value` : undefined} style={{ minWidth: 96, textAlign: 'center' }}>
        {formatValue(value)}
      </AppText>
      <StepButton testID={testID} icon="add" label={increaseLabel} disabled={value >= max} onPress={() => change(1)} />
    </View>
  );
}

function StepButton(props: { icon: 'remove' | 'add'; label: string; disabled: boolean; onPress: () => void; testID?: string }) {
  const { icon, label, disabled, onPress, testID } = props;
  const theme = useAppTheme();
  return (
    <Pressable
      testID={testID ? `${testID}-${icon === 'add' ? 'increase' : 'decrease'}` : undefined}
      onPress={onPress}
      disabled={disabled}
      accessibilityRole="button"
      accessibilityLabel={label}
      accessibilityState={{ disabled }}
      style={{
        width: theme.touchTarget,
        height: theme.touchTarget,
        borderRadius: theme.radius.pill,
        borderWidth: 1,
        borderColor: theme.colors.border,
        backgroundColor: theme.colors.surface,
        alignItems: 'center',
        justifyContent: 'center',
        opacity: disabled ? 0.4 : 1,
      }}
    >
      <Ionicons name={icon} size={22} color={theme.colors.primary} />
    </Pressable>
  );
}
