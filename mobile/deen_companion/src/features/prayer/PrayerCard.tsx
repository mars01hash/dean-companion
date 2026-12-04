import { router } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { View } from 'react-native';

import { nextPrayer } from '../../core/prayer/calculator';
import { useNow, usePrayerConfiguration, usePrayerLogs, useTodayPrayerTimes } from '../../core/prayer/hooks';
import { formatTime } from '../../core/prayer/time';
import { DAILY_PRAYERS } from '../../core/prayer/types';
import { usePreferences } from '../../core/state/preferences';
import { useAppTheme } from '../../core/theme/useAppTheme';
import { AppText, Button, Card, ErrorState, LoadingState } from '../../core/ui';
import { usePrayerLabels } from './labels';

/** Home summary: next prayer and today's five self-reported statuses. */
export function PrayerCard() {
  const { t } = useTranslation();
  const theme = useAppTheme();
  const labels = usePrayerLabels();
  const language = usePreferences((s) => s.language);
  const now = useNow();
  const config = usePrayerConfiguration();
  const { date, day, timeZoneId } = useTodayPrayerTimes(config.data, now);
  const logs = usePrayerLogs(day ? date : null, day ? date : null);

  return (
    <Card testID="home-prayer-card">
      <AppText variant="heading">{t('prayer.todayTitle')}</AppText>
      {config.isPending ? (
        <LoadingState label={t('common.loading')} />
      ) : config.isError ? (
        <ErrorState title={t('prayer.loadError')} retryLabel={t('common.retry')} onRetry={() => void config.refetch()} />
      ) : !config.data || !day || !timeZoneId ? (
        <>
          <AppText tone="muted">{t('prayer.notConfiguredMessage')}</AppText>
          <Button testID="home-prayer-setup" icon="time-outline" label={t('prayer.setUp')} onPress={() => router.push('/prayer/setup')} />
        </>
      ) : (
        <>
          <AppText weight="semibold" testID="home-next-prayer">
            {(() => {
              const next = nextPrayer(day, now);
              return next
                ? t('prayer.next', { prayer: labels.prayer(next.prayer), time: formatTime(next.at, timeZoneId, language) })
                : t('prayer.allPassed');
            })()}
          </AppText>
          <View style={{ gap: theme.spacing(0.5) }}>
            {DAILY_PRAYERS.map((prayer) => (
              <View key={prayer} style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
                <AppText>{labels.prayer(prayer)}</AppText>
                <AppText tone="muted" testID={`home-status-${prayer}`}>
                  {labels.status(logs.data?.find((l) => l.prayer === prayer)?.status ?? 'NotMarked')}
                </AppText>
              </View>
            ))}
          </View>
          <Button testID="home-open-salah" variant="secondary" icon="time-outline" label={t('prayer.open')} onPress={() => router.push('/prayer')} />
        </>
      )}
    </Card>
  );
}
