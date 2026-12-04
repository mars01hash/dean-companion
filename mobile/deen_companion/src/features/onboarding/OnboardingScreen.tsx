import { router } from 'expo-router';
import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { View } from 'react-native';

import type { LearningLevel, LocationDto } from '../../core/api/types';
import { useSession } from '../../core/auth/session';
import { deviceTimeZone } from '../../core/location/deviceLocation';
import { presetToLocation, LOCATION_PRESETS } from '../../core/location/presets';
import { requestNotificationPermission, type NotificationPermission } from '../../core/notifications/permissions';
import { usePreferences } from '../../core/state/preferences';
import { useAppTheme } from '../../core/theme/useAppTheme';
import {
  AppText,
  Button,
  Card,
  Chip,
  ChipRow,
  FormError,
  Notice,
  OptionRow,
  Screen,
  Section,
  Stepper,
  TextField,
} from '../../core/ui';
import { LocationPicker } from '../location/LocationPicker';

const DHAKA_TIME_ZONE = 'Asia/Dhaka';
const TOTAL_STEPS = 4;
export const DURATION_CHOICES = [2, 5, 10, 15, 20, 30] as const;
export const LEVELS: { value: LearningLevel; labelKey: string }[] = [
  { value: 'Beginner', labelKey: 'profile.levelBeginner' },
  { value: 'Intermediate', labelKey: 'profile.levelIntermediate' },
  { value: 'Advanced', labelKey: 'profile.levelAdvanced' },
];

type ReminderChoice = { asked: false } | { asked: true; result: NotificationPermission | 'declined' };

/**
 * Onboarding after the first sign-in (the language was chosen on the welcome
 * screen): 1 location & time zone · 2 about you · 3 daily tasks · 4 reminders.
 * Nothing is sent until "Finish"; then all answers are saved in one request.
 */
export function OnboardingScreen() {
  const { t } = useTranslation();
  const theme = useAppTheme();
  const me = useSession((s) => s.me);
  const completeOnboarding = useSession((s) => s.completeOnboarding);
  const language = usePreferences((s) => s.language);

  const [step, setStep] = useState(0);
  const [location, setLocation] = useState<LocationDto>(
    me?.preferences.location ?? presetToLocation(LOCATION_PRESETS[0]!),
  );
  const [timeZoneId, setTimeZoneId] = useState(me?.preferences.timeZoneId ?? DHAKA_TIME_ZONE);
  const [displayName, setDisplayName] = useState(me?.profile.displayName ?? '');
  const [level, setLevel] = useState<LearningLevel | null>(me?.profile.learningLevel ?? null);
  const [taskLimit, setTaskLimit] = useState(me?.preferences.dailyTaskLimit ?? 3);
  const [duration, setDuration] = useState(me?.preferences.preferredTaskDurationMinutes ?? 5);
  const [reminders, setReminders] = useState<ReminderChoice>({ asked: false });
  const [askingPermission, setAskingPermission] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const deviceZone = useMemo(() => deviceTimeZone(), []);
  const timeZoneOptions = useMemo(() => {
    const options = [{ id: DHAKA_TIME_ZONE, label: `${t('onboarding.timeZoneDhaka')} (${DHAKA_TIME_ZONE})` }];
    if (deviceZone && deviceZone !== DHAKA_TIME_ZONE) {
      options.push({ id: deviceZone, label: `${t('onboarding.timeZoneDevice')} (${deviceZone})` });
    }
    return options;
  }, [deviceZone, t]);

  const turnOnReminders = async () => {
    // The explanation is on screen before this is called — never on app start.
    setAskingPermission(true);
    const result = await requestNotificationPermission();
    setAskingPermission(false);
    setReminders({ asked: true, result });
  };

  const finish = async () => {
    setSaving(true);
    setError(null);
    try {
      await completeOnboarding({
        displayName: displayName.trim() || null,
        learningLevel: level,
        language,
        timeZoneId,
        location,
        dailyTaskLimit: taskLimit,
        preferredTaskDurationMinutes: duration,
        notificationsEnabled: reminders.asked && reminders.result === 'granted',
      });
      router.replace('/home');
    } catch {
      setError(t('onboarding.saveError'));
    } finally {
      setSaving(false);
    }
  };

  const reminderNotice =
    reminders.asked &&
    {
      granted: t('onboarding.remindersOn'),
      denied: t('onboarding.remindersDenied'),
      unavailable: t('onboarding.remindersUnavailable'),
      declined: null,
    }[reminders.result];

  const isLast = step === TOTAL_STEPS - 1;
  const footer = (
    <View style={{ flexDirection: 'row', gap: theme.spacing(1) }}>
      {step > 0 ? (
        <View style={{ flex: 1 }}>
          <Button testID="onboarding-back" variant="secondary" label={t('common.back')} onPress={() => setStep(step - 1)} />
        </View>
      ) : null}
      <View style={{ flex: 2 }}>
        {isLast ? (
          <Button
            testID="onboarding-finish"
            label={saving ? t('common.saving') : t('onboarding.finish')}
            onPress={() => void finish()}
            busy={saving}
            disabled={!reminders.asked}
          />
        ) : (
          <Button testID="onboarding-next" label={t('common.next')} onPress={() => setStep(step + 1)} />
        )}
      </View>
    </View>
  );

  return (
    <Screen testID="onboarding-screen" footer={footer}>
      <AppText variant="caption" tone="muted" testID="onboarding-progress">
        {t('common.stepOf', { current: step + 1, total: TOTAL_STEPS })}
      </AppText>
      <FormError message={error} />

      {step === 0 ? (
        <View testID="onboarding-step-location" style={{ gap: theme.spacing(2) }}>
          <AppText variant="title">{t('onboarding.locationTitle')}</AppText>
          <AppText tone="muted">{t('onboarding.locationIntro')}</AppText>
          <LocationPicker value={location} onChange={setLocation} />
          <Section title={t('onboarding.timeZoneTitle')}>
            <AppText variant="caption" tone="muted">
              {t('onboarding.timeZoneIntro')}
            </AppText>
            {timeZoneOptions.map((option) => (
              <OptionRow
                key={option.id}
                testID={`timezone-${option.id}`}
                title={option.label}
                selected={timeZoneId === option.id}
                onPress={() => setTimeZoneId(option.id)}
              />
            ))}
          </Section>
        </View>
      ) : null}

      {step === 1 ? (
        <View testID="onboarding-step-about" style={{ gap: theme.spacing(2) }}>
          <AppText variant="title">{t('onboarding.aboutTitle')}</AppText>
          <AppText tone="muted">{t('onboarding.aboutIntro')}</AppText>
          <TextField
            testID="onboarding-name"
            label={`${t('auth.displayName')} (${t('common.optional')})`}
            value={displayName}
            onChangeText={setDisplayName}
            maxLength={100}
            autoComplete="name"
          />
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
        </View>
      ) : null}

      {step === 2 ? (
        <View testID="onboarding-step-tasks" style={{ gap: theme.spacing(2) }}>
          <AppText variant="title">{t('onboarding.tasksTitle')}</AppText>
          <AppText tone="muted">{t('onboarding.tasksIntro')}</AppText>
          <Section title={t('onboarding.taskCount')}>
            <Stepper
              testID="task-limit"
              label={t('onboarding.taskCount')}
              value={taskLimit}
              min={1}
              max={10}
              onChange={setTaskLimit}
              formatValue={(n) => t('onboarding.taskCountValue', { count: n })}
              decreaseLabel={t('common.decrease')}
              increaseLabel={t('common.increase')}
            />
          </Section>
          <Section title={t('onboarding.taskDuration')}>
            <ChipRow label={t('onboarding.taskDuration')}>
              {DURATION_CHOICES.map((minutes) => (
                <Chip
                  key={minutes}
                  testID={`duration-${minutes}`}
                  label={t('common.minutes', { count: minutes })}
                  selected={duration === minutes}
                  onPress={() => setDuration(minutes)}
                />
              ))}
            </ChipRow>
          </Section>
        </View>
      ) : null}

      {step === 3 ? (
        <View testID="onboarding-step-reminders" style={{ gap: theme.spacing(2) }}>
          <AppText variant="title">{t('onboarding.remindersTitle')}</AppText>
          <Card tone="soft">
            <AppText>{t('onboarding.remindersIntro')}</AppText>
            {(['remindersPoint1', 'remindersPoint2', 'remindersPoint3'] as const).map((key) => (
              <AppText key={key}>{`• ${t(`onboarding.${key}`)}`}</AppText>
            ))}
            <AppText variant="caption" tone="muted">
              {t('onboarding.remindersPermissionNote')}
            </AppText>
          </Card>
          {!reminders.asked ? (
            <>
              <Button
                testID="reminders-on"
                icon="notifications-outline"
                label={t('onboarding.turnOnReminders')}
                busy={askingPermission}
                onPress={() => void turnOnReminders()}
              />
              <Button
                testID="reminders-not-now"
                variant="ghost"
                label={t('onboarding.notNow')}
                onPress={() => setReminders({ asked: true, result: 'declined' })}
              />
            </>
          ) : reminderNotice ? (
            <Notice message={reminderNotice} testID="reminders-notice" />
          ) : null}
        </View>
      ) : null}
    </Screen>
  );
}
