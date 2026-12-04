import { router } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { View } from 'react-native';

import type { DayTimes, TimedPrayer } from '../../core/prayer/calculator';
import { nextPrayer } from '../../core/prayer/calculator';
import { useNow, usePrayerConfiguration, usePrayerLogs, useSetPrayerStatus, useTodayPrayerTimes } from '../../core/prayer/hooks';
import { formatLocalDate, formatTime } from '../../core/prayer/time';
import { DAILY_PRAYERS, type DailyPrayer, type PrayerLog, type PrayerStatus } from '../../core/prayer/types';
import { usePreferences } from '../../core/state/preferences';
import { useAppTheme } from '../../core/theme/useAppTheme';
import {
  AppText,
  Button,
  Card,
  Chip,
  ChipRow,
  EmptyState,
  ErrorState,
  FormError,
  LoadingState,
  Screen,
  ScreenHeader,
} from '../../core/ui';
import { MARKABLE_STATUSES, usePrayerLabels } from './labels';

const TIME_KEY: Record<DailyPrayer, keyof Omit<DayTimes, 'date' | 'appliedHighLatitudeRule' | 'sunrise'>> = {
  Fajr: 'fajr',
  Dhuhr: 'dhuhr',
  Asr: 'asr',
  Maghrib: 'maghrib',
  Isha: 'isha',
};

/** Salah dashboard: today's calculated times and the user's self-reported status for each prayer. */
export function SalahScreen() {
  const { t } = useTranslation();
  const theme = useAppTheme();
  const labels = usePrayerLabels();
  const language = usePreferences((s) => s.language);
  const now = useNow();
  const config = usePrayerConfiguration();
  const { date, day, timeZoneId } = useTodayPrayerTimes(config.data, now);
  const logs = usePrayerLogs(date, date);
  const setStatus = useSetPrayerStatus();

  const header = <ScreenHeader title={t('prayer.title')} backLabel={t('common.back')} onBack={() => router.back()} />;

  if (config.isPending) {
    return (
      <Screen testID="salah-screen">
        {header}
        <LoadingState label={t('common.loading')} />
      </Screen>
    );
  }

  if (config.isError) {
    return (
      <Screen testID="salah-screen">
        {header}
        <ErrorState title={t('prayer.loadError')} retryLabel={t('common.retry')} onRetry={() => void config.refetch()} />
      </Screen>
    );
  }

  if (!config.data || !day || !timeZoneId || !date) {
    return (
      <Screen testID="salah-screen">
        {header}
        <EmptyState
          testID="prayer-not-configured"
          icon="time-outline"
          title={t('prayer.notConfiguredTitle')}
          message={t('prayer.notConfiguredMessage')}
          actionLabel={t('prayer.setUp')}
          onAction={() => router.push('/prayer/setup')}
        />
      </Screen>
    );
  }

  const fmt = (instant: Date) => formatTime(instant, timeZoneId, language);
  const next = nextPrayer(day, now);
  const logFor = (prayer: DailyPrayer) => logs.data?.find((l) => l.prayer === prayer);

  const mark = (prayer: DailyPrayer, status: PrayerStatus, existing?: PrayerLog) => {
    // Tapping the selected status again clears it (back to "not marked").
    const next = existing?.status === status ? 'NotMarked' : status;
    setStatus.mutate({ date, prayer, status: next, existing });
  };

  return (
    <Screen testID="salah-screen">
      {header}
      <AppText variant="heading" testID="salah-date">
        {formatLocalDate(date, language)}
      </AppText>
      <AppText variant="caption" tone="muted" testID="salah-config">
        {`${t('prayer.calculatedWith', { method: labels.methodName(config.data.method), asr: labels.asr(config.data.asrMethod) })} · ${t('prayer.timesIn', { zone: timeZoneId })}`}
      </AppText>

      <Card tone="soft" testID="next-prayer">
        <AppText weight="semibold">
          {next ? t('prayer.next', { prayer: labels.prayer(next.prayer as TimedPrayer), time: fmt(next.at) }) : t('prayer.allPassed')}
        </AppText>
        <AppText variant="caption" tone="muted">
          {`${labels.prayer('Sunrise')}: ${fmt(day.sunrise)}`}
        </AppText>
      </Card>

      <FormError message={setStatus.isError ? t('prayer.saveError') : null} />

      {DAILY_PRAYERS.map((prayer) => {
        const at = day[TIME_KEY[prayer]];
        const started = at.getTime() <= now.getTime();
        const log = logFor(prayer);
        const current = log?.status ?? 'NotMarked';
        return (
          <Card key={prayer} testID={`prayer-${prayer}`}>
            <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
              <AppText variant="heading">{labels.prayer(prayer)}</AppText>
              <AppText variant="heading" tone="primary" testID={`prayer-${prayer}-time`}>
                {fmt(at)}
              </AppText>
            </View>
            <AppText variant="caption" tone="muted" testID={`prayer-${prayer}-status`}>
              {labels.status(current)}
            </AppText>
            {started ? (
              <ChipRow label={labels.prayer(prayer)}>
                {MARKABLE_STATUSES.map((status) => (
                  <Chip
                    key={status}
                    testID={`mark-${prayer}-${status}`}
                    label={labels.status(status)}
                    selected={current === status}
                    onPress={() => mark(prayer, status, log)}
                  />
                ))}
              </ChipRow>
            ) : null}
          </Card>
        );
      })}

      <AppText variant="caption" tone="muted" testID="self-reported-note">
        {t('prayer.selfReported')}
      </AppText>

      <View style={{ gap: theme.spacing(1) }}>
        <Button testID="open-prayer-history" variant="secondary" icon="calendar-outline" label={t('prayer.history')} onPress={() => router.push('/prayer/history')} />
        <Button testID="open-prayer-settings" variant="ghost" icon="settings-outline" label={t('prayer.settings')} onPress={() => router.push('/prayer/settings')} />
      </View>
    </Screen>
  );
}
