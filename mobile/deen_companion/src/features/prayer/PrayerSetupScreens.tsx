import { router } from 'expo-router';
import { useMemo } from 'react';
import { useTranslation } from 'react-i18next';
import { View } from 'react-native';

import { useSession } from '../../core/auth/session';
import { deviceTimeZone } from '../../core/location/deviceLocation';
import { usePrayerConfiguration } from '../../core/prayer/hooks';
import { useAppTheme } from '../../core/theme/useAppTheme';
import { AppText, Card, ErrorState, FormError, LoadingState, OptionRow, Screen, ScreenHeader, Section } from '../../core/ui';
import { LocationPicker, useLocationLabel } from '../location/LocationPicker';
import { PrayerSettingsForm } from './PrayerSettingsForm';

/** First-time choice of calculation method and Asr time. Nothing is pre-selected. */
export function PrayerSetupScreen() {
  const { t } = useTranslation();
  return (
    <Screen testID="prayer-setup-screen">
      <ScreenHeader title={t('prayer.setupTitle')} backLabel={t('common.back')} onBack={() => router.back()} />
      <AppText tone="muted">{t('prayer.setupIntro')}</AppText>
      <PrayerSettingsForm mode="setup" initial={null} onSaved={() => router.replace('/prayer')} />
    </Screen>
  );
}

const DHAKA = 'Asia/Dhaka';

/** All prayer settings: location, time zone, method, Asr, high-latitude rule, adjustments. */
export function PrayerSettingsScreen() {
  const { t } = useTranslation();
  const theme = useAppTheme();
  const config = usePrayerConfiguration();
  const me = useSession((s) => s.me);
  const savePreferences = useSession((s) => s.savePreferences);
  const locationLabel = useLocationLabel();
  const deviceZone = useMemo(() => deviceTimeZone(), []);
  const zones = deviceZone && deviceZone !== DHAKA ? [DHAKA, deviceZone] : [DHAKA];
  if (me && !zones.includes(me.preferences.timeZoneId)) zones.push(me.preferences.timeZoneId);

  const header = <ScreenHeader title={t('prayer.settings')} backLabel={t('common.back')} onBack={() => router.back()} />;

  if (config.isPending || !me) {
    return (
      <Screen testID="prayer-settings-screen">
        {header}
        <LoadingState label={t('common.loading')} />
      </Screen>
    );
  }
  if (config.isError) {
    return (
      <Screen testID="prayer-settings-screen">
        {header}
        <ErrorState title={t('prayer.loadError')} retryLabel={t('common.retry')} onRetry={() => void config.refetch()} />
      </Screen>
    );
  }

  return (
    <Screen testID="prayer-settings-screen">
      {header}
      <AppText tone="muted">{t('prayer.setupIntro')}</AppText>

      <Section title={t('profile.location')}>
        <Card>
          <AppText weight="semibold" testID="prayer-settings-location">
            {locationLabel(me.preferences.location)}
          </AppText>
          <AppText variant="caption" tone="muted">
            {`${me.preferences.location.latitude.toFixed(4)}, ${me.preferences.location.longitude.toFixed(4)}`}
          </AppText>
          <LocationPicker value={me.preferences.location} onChange={(location) => void savePreferences({ location }).catch(() => undefined)} />
        </Card>
      </Section>

      <Section title={t('profile.timeZone')}>
        <View accessibilityRole="radiogroup" style={{ gap: theme.spacing(1) }}>
          {zones.map((zone) => (
            <OptionRow
              key={zone}
              testID={`prayer-timezone-${zone}`}
              title={zone}
              selected={me.preferences.timeZoneId === zone}
              onPress={() => void savePreferences({ timeZoneId: zone }).catch(() => undefined)}
            />
          ))}
        </View>
      </Section>

      <FormError message={null} />
      <PrayerSettingsForm mode="full" initial={config.data} onSaved={() => router.back()} />
    </Screen>
  );
}
