import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Switch, View } from 'react-native';

import type { LearningLevel, UpdatePreferencesRequest } from '../../core/api/types';
import { themeToDto, useSession } from '../../core/auth/session';
import { LANGUAGE_NATIVE_NAMES, SUPPORTED_LANGUAGES } from '../../core/i18n/languages';
import { requestNotificationPermission } from '../../core/notifications/permissions';
import { usePreferences, type ThemeMode } from '../../core/state/preferences';
import { useAppTheme } from '../../core/theme/useAppTheme';
import {
  AppText,
  Button,
  Card,
  Chip,
  ChipRow,
  ConfirmDialog,
  FormError,
  Notice,
  Screen,
  Section,
  Stepper,
  TextField,
} from '../../core/ui';
import { LocationPicker, useLocationLabel } from '../location/LocationPicker';
import { DURATION_CHOICES, LEVELS } from '../onboarding/OnboardingScreen';

const THEMES: { mode: ThemeMode; labelKey: string }[] = [
  { mode: 'system', labelKey: 'home.themeSystem' },
  { mode: 'light', labelKey: 'home.themeLight' },
  { mode: 'dark', labelKey: 'home.themeDark' },
];

/** Profile tab: everything chosen during onboarding can be changed here. */
export function ProfileScreen() {
  const { t } = useTranslation();
  const theme = useAppTheme();
  const me = useSession((s) => s.me);
  const updateProfile = useSession((s) => s.updateProfile);
  const savePreferences = useSession((s) => s.savePreferences);
  const signOut = useSession((s) => s.signOut);
  const { language, themeMode } = usePreferences();
  const locationLabel = useLocationLabel();

  const [displayName, setDisplayName] = useState(me?.profile.displayName ?? '');
  const [level, setLevel] = useState<LearningLevel | null>(me?.profile.learningLevel ?? null);
  const [busy, setBusy] = useState(false);
  const [saved, setSaved] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [editingLocation, setEditingLocation] = useState(false);
  const [confirmSignOut, setConfirmSignOut] = useState(false);

  if (!me) return null;
  const prefs = me.preferences;

  const change = (changes: Partial<UpdatePreferencesRequest>) => {
    setError(null);
    savePreferences(changes).catch(() => setError(t('profile.saveError')));
  };

  const saveProfile = async () => {
    setBusy(true);
    setError(null);
    setSaved(false);
    try {
      await updateProfile({ displayName: displayName.trim() || null, learningLevel: level });
      setSaved(true);
    } catch {
      setError(t('profile.saveError'));
    } finally {
      setBusy(false);
    }
  };

  const toggleReminders = async (enable: boolean) => {
    setNotice(null);
    if (!enable) {
      change({ notificationsEnabled: false });
      return;
    }
    const permission = await requestNotificationPermission();
    if (permission === 'granted') change({ notificationsEnabled: true });
    else setNotice(t(permission === 'denied' ? 'onboarding.remindersDenied' : 'onboarding.remindersUnavailable'));
  };

  return (
    <Screen testID="profile-screen">
      <AppText variant="title">{t('profile.title')}</AppText>
      <AppText tone="muted">{me.email}</AppText>
      <FormError message={error} />
      {notice ? <Notice message={notice} testID="profile-notice" /> : null}

      <Card>
        <TextField testID="profile-name" label={t('auth.displayName')} value={displayName} onChangeText={setDisplayName} maxLength={100} />
        <Section title={t('profile.learningLevel')}>
          <ChipRow label={t('profile.learningLevel')}>
            {LEVELS.map(({ value, labelKey }) => (
              <Chip
                key={value}
                testID={`level-${value}`}
                label={t(labelKey)}
                selected={level === value}
                onPress={() => setLevel(level === value ? null : value)}
              />
            ))}
          </ChipRow>
        </Section>
        <Button testID="profile-save" label={busy ? t('common.saving') : t('common.save')} onPress={() => void saveProfile()} busy={busy} />
        {saved ? <AppText tone="success">{t('common.saved')}</AppText> : null}
      </Card>

      <Section title={t('profile.appearance')}>
        <ChipRow label={t('home.language')}>
          {SUPPORTED_LANGUAGES.map((code) => (
            <Chip
              key={code}
              testID={`profile-language-${code}`}
              label={LANGUAGE_NATIVE_NAMES[code]}
              selected={language === code}
              onPress={() => change({ language: code })}
            />
          ))}
        </ChipRow>
        <ChipRow label={t('home.theme')}>
          {THEMES.map(({ mode, labelKey }) => (
            <Chip
              key={mode}
              testID={`profile-theme-${mode}`}
              label={t(labelKey)}
              selected={themeMode === mode}
              onPress={() => change({ themeMode: themeToDto(mode) })}
            />
          ))}
        </ChipRow>
      </Section>

      <Section title={t('profile.location')}>
        <Card>
          <AppText testID="profile-location">{locationLabel(prefs.location)}</AppText>
          <AppText variant="caption" tone="muted">
            {`${t('profile.timeZone')}: ${prefs.timeZoneId}`}
          </AppText>
          <Button
            testID="profile-change-location"
            variant="secondary"
            icon={editingLocation ? 'close-outline' : 'create-outline'}
            label={editingLocation ? t('common.cancel') : t('profile.location')}
            onPress={() => setEditingLocation(!editingLocation)}
          />
          {editingLocation ? (
            <LocationPicker
              value={prefs.location}
              onChange={(location) => {
                change({ location });
                setEditingLocation(false);
              }}
            />
          ) : null}
        </Card>
      </Section>

      <Section title={t('profile.dailyTasks')}>
        <Card>
          <Stepper
            testID="profile-task-limit"
            label={t('onboarding.taskCount')}
            value={prefs.dailyTaskLimit}
            min={1}
            max={10}
            onChange={(n) => change({ dailyTaskLimit: n })}
            formatValue={(n) => t('onboarding.taskCountValue', { count: n })}
            decreaseLabel={t('common.decrease')}
            increaseLabel={t('common.increase')}
          />
          <ChipRow label={t('onboarding.taskDuration')}>
            {DURATION_CHOICES.map((minutes) => (
              <Chip
                key={minutes}
                testID={`profile-duration-${minutes}`}
                label={t('common.minutes', { count: minutes })}
                selected={prefs.preferredTaskDurationMinutes === minutes}
                onPress={() => change({ preferredTaskDurationMinutes: minutes })}
              />
            ))}
          </ChipRow>
        </Card>
      </Section>

      <Section title={t('profile.notifications')}>
        <Card>
          <View style={{ flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: theme.spacing(2) }}>
            <AppText style={{ flex: 1 }}>
              {prefs.notificationsEnabled ? t('profile.notificationsOn') : t('profile.notificationsOff')}
            </AppText>
            <Switch
              testID="profile-reminders-switch"
              accessibilityLabel={t('profile.notifications')}
              value={prefs.notificationsEnabled}
              onValueChange={(value) => void toggleReminders(value)}
              trackColor={{ true: theme.colors.primary, false: theme.colors.border }}
            />
          </View>
        </Card>
      </Section>

      <Section title={t('profile.account')}>
        <Button testID="sign-out" variant="danger" icon="log-out-outline" label={t('auth.signOut')} onPress={() => setConfirmSignOut(true)} />
      </Section>

      <ConfirmDialog
        visible={confirmSignOut}
        title={t('auth.signOutConfirmTitle')}
        message={t('auth.signOutConfirmMessage')}
        confirmLabel={t('auth.signOut')}
        cancelLabel={t('common.cancel')}
        destructive
        onCancel={() => setConfirmSignOut(false)}
        onConfirm={() => {
          setConfirmSignOut(false);
          void signOut();
        }}
      />
    </Screen>
  );
}
