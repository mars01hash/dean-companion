import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';

import { getApiHealth } from '../../core/api/health';
import { useSession } from '../../core/auth/session';
import { AppText, Card, ErrorState, LoadingState, Screen } from '../../core/ui';
import { useLocationLabel } from '../location/LocationPicker';
import { PrayerCard } from '../prayer/PrayerCard';
import { TasksHomeCard } from '../tasks/TasksHomeCard';

/** Home tab: greeting, today's plan (empty until later phases) and connectivity. */
export function HomeScreen() {
  const { t } = useTranslation();
  const me = useSession((s) => s.me);
  const locationLabel = useLocationLabel();
  const name = me?.profile.displayName;

  const health = useQuery({
    queryKey: ['api-health'],
    queryFn: ({ signal }) => getApiHealth(signal),
  });

  return (
    <Screen testID="home-screen">
      <AppText variant="display" tone="primary">
        {t('app.name')}
      </AppText>
      <AppText variant="title">{name ? t('home.greeting', { name }) : t('home.title')}</AppText>
      {me ? (
        <AppText tone="muted" testID="home-location">
          {t('home.locationSummary', {
            location: locationLabel(me.preferences.location),
            timeZone: me.preferences.timeZoneId,
          })}
        </AppText>
      ) : null}

      <PrayerCard />

      <TasksHomeCard />

      <Card testID="backend-status">
        <AppText variant="label" tone="muted">
          {t('home.backendStatus')}
        </AppText>
        {health.isPending ? (
          <LoadingState label={t('home.statusChecking')} />
        ) : health.isError ? (
          <ErrorState title={t('home.statusOffline')} retryLabel={t('common.retry')} onRetry={() => void health.refetch()} />
        ) : (
          <AppText tone="success">{t('home.statusOnline', { status: health.data.status })}</AppText>
        )}
      </Card>
    </Screen>
  );
}
