import type { ReactNode } from 'react';
import Ionicons from '@expo/vector-icons/Ionicons';
import { Pressable, ScrollView, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';

import { isRtlLanguage } from '../i18n/languages';
import { usePreferences } from '../state/preferences';
import { useAppTheme } from '../theme/useAppTheme';
import { AppText } from './AppText';

/** Scrollable, safe-area screen with a readable maximum width on tablets/web. */
export function Screen({ children, testID, footer }: { children: ReactNode; testID?: string; footer?: ReactNode }) {
  const theme = useAppTheme();
  return (
    <SafeAreaView edges={['top', 'left', 'right']} style={{ flex: 1, backgroundColor: theme.colors.background }} testID={testID}>
      <ScrollView
        keyboardShouldPersistTaps="handled"
        contentContainerStyle={{
          padding: theme.spacing(3),
          gap: theme.spacing(2),
          width: '100%',
          maxWidth: theme.maxContentWidth,
          alignSelf: 'center',
        }}
      >
        {children}
      </ScrollView>
      {footer ? (
        <View
          style={{
            padding: theme.spacing(2),
            borderTopWidth: 1,
            borderTopColor: theme.colors.border,
            backgroundColor: theme.colors.background,
            width: '100%',
            maxWidth: theme.maxContentWidth,
            alignSelf: 'center',
          }}
        >
          {footer}
        </View>
      ) : null}
    </SafeAreaView>
  );
}

/** Title row with an accessible back button for screens pushed on top of the tabs. */
export function ScreenHeader({ title, backLabel, onBack }: { title: string; backLabel: string; onBack: () => void }) {
  const theme = useAppTheme();
  const rtl = isRtlLanguage(usePreferences((s) => s.language));
  return (
    <View style={{ flexDirection: 'row', alignItems: 'center', gap: theme.spacing(1) }}>
      <Pressable
        testID="screen-back"
        onPress={onBack}
        accessibilityRole="button"
        accessibilityLabel={backLabel}
        style={{ width: theme.touchTarget, height: theme.touchTarget, alignItems: 'center', justifyContent: 'center' }}
      >
        {/* the chevron points the other way in right-to-left languages */}
        <Ionicons name="chevron-back" size={26} color={theme.colors.primary} style={{ transform: [{ scaleX: rtl ? -1 : 1 }] }} />
      </Pressable>
      <AppText variant="title" style={{ flex: 1 }}>
        {title}
      </AppText>
    </View>
  );
}

export function Card({ children, testID, tone = 'surface' }: { children: ReactNode; testID?: string; tone?: 'surface' | 'soft' }) {
  const theme = useAppTheme();
  return (
    <View
      testID={testID}
      style={{
        backgroundColor: tone === 'soft' ? theme.colors.primarySoft : theme.colors.surface,
        borderRadius: theme.radius.md,
        borderWidth: 1,
        borderColor: tone === 'soft' ? theme.colors.primarySoft : theme.colors.border,
        padding: theme.spacing(2),
        gap: theme.spacing(1),
      }}
    >
      {children}
    </View>
  );
}

export function Section({ title, children }: { title: string; children: ReactNode }) {
  const theme = useAppTheme();
  return (
    <View style={{ gap: theme.spacing(1) }}>
      <AppText variant="label" tone="muted">
        {title}
      </AppText>
      {children}
    </View>
  );
}

export function FormError({ message }: { message: string | null | undefined }) {
  const theme = useAppTheme();
  if (!message) return null;
  return (
    <View
      accessibilityRole="alert"
      accessibilityLiveRegion="assertive"
      testID="form-error"
      style={{ borderRadius: theme.radius.sm, padding: theme.spacing(1.5), backgroundColor: theme.colors.dangerSoft }}
    >
      <AppText tone="danger">{message}</AppText>
    </View>
  );
}

/** Neutral information banner (e.g. "location permission was not given"). */
export function Notice({ message, testID }: { message: string; testID?: string }) {
  const theme = useAppTheme();
  return (
    <View
      accessibilityLiveRegion="polite"
      testID={testID}
      style={{ borderRadius: theme.radius.sm, padding: theme.spacing(1.5), backgroundColor: theme.colors.accentSoft }}
    >
      <AppText>{message}</AppText>
    </View>
  );
}
