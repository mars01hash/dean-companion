import Ionicons from '@expo/vector-icons/Ionicons';
import { router } from 'expo-router';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Pressable, View } from 'react-native';

import { useMonthlySummary, useNow, usePrayerLocation } from '../../core/prayer/hooks';
import { formatLocalDate, formatMonth, parseLocalDate, todayIn } from '../../core/prayer/time';
import { DAILY_PRAYERS, type PrayerStatus } from '../../core/prayer/types';
import { isRtlLanguage } from '../../core/i18n/languages';
import { usePreferences } from '../../core/state/preferences';
import type { AppTheme } from '../../core/theme/theme';
import { useAppTheme } from '../../core/theme/useAppTheme';
import { AppText, Card, ErrorState, LoadingState, Screen, ScreenHeader } from '../../core/ui';
import { MARKABLE_STATUSES, usePrayerLabels } from './labels';

function statusColor(theme: AppTheme, status: PrayerStatus) {
  switch (status) {
    case 'Completed':
      return theme.colors.primary;
    case 'CompletedLate':
      return theme.colors.accent;
    case 'Missed':
      return theme.colors.textMuted;
    case 'Excused':
      return theme.colors.border;
    default:
      return 'transparent';
  }
}

/** Monthly history of self-reported prayer logs: factual counts, never a score. */
export function PrayerHistoryScreen() {
  const { t } = useTranslation();
  const theme = useAppTheme();
  const labels = usePrayerLabels();
  const language = usePreferences((s) => s.language);
  const location = usePrayerLocation();
  const now = useNow();
  const today = todayIn(location?.timeZoneId ?? 'Asia/Dhaka', now);
  const start = parseLocalDate(today);
  const [{ year, month }, setMonth] = useState({ year: start.year, month: start.month });
  const summary = useMonthlySummary(year, month);
  const rtl = isRtlLanguage(language);

  const shift = (delta: number) => {
    const d = new Date(Date.UTC(year, month - 1 + delta, 1));
    setMonth({ year: d.getUTCFullYear(), month: d.getUTCMonth() + 1 });
  };
  const isCurrentMonth = year === start.year && month === start.month;

  return (
    <Screen testID="prayer-history-screen">
      <ScreenHeader title={t('prayer.historyTitle')} backLabel={t('common.back')} onBack={() => router.back()} />
      <View style={{ flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' }}>
        <MonthButton direction="back" rtl={rtl} label={t('prayer.prevMonth')} onPress={() => shift(-1)} testID="history-prev" />
        <AppText variant="heading" testID="history-month">
          {formatMonth(year, month, language)}
        </AppText>
        <MonthButton direction="forward" rtl={rtl} label={t('prayer.nextMonth')} disabled={isCurrentMonth} onPress={() => shift(1)} testID="history-next" />
      </View>

      {summary.isPending ? (
        <LoadingState label={t('common.loading')} />
      ) : summary.isError ? (
        <ErrorState title={t('prayer.loadError')} retryLabel={t('common.retry')} onRetry={() => void summary.refetch()} />
      ) : (
        <>
          <Card testID="history-totals">
            <AppText variant="label" tone="muted">
              {t('prayer.monthTotals')}
            </AppText>
            {[...MARKABLE_STATUSES, 'NotMarked' as const].map((status) => (
              <View key={status} style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
                <AppText>{labels.status(status)}</AppText>
                <AppText weight="semibold" testID={`total-${status}`}>
                  {String(summary.data.totals[status] ?? 0)}
                </AppText>
              </View>
            ))}
          </Card>

          {summary.data.days
            .filter((d) => d.localDate <= today)
            .reverse()
            .map((d) => {
              const text = DAILY_PRAYERS.map((p) => `${labels.prayer(p)} ${labels.status(d.statuses[p])}`).join(', ');
              return (
                <View
                  key={d.localDate}
                  testID={`history-day-${d.localDate}`}
                  accessible
                  accessibilityLabel={t('prayer.dayLabel', { date: formatLocalDate(d.localDate, language), summary: text })}
                  style={{
                    flexDirection: 'row',
                    alignItems: 'center',
                    justifyContent: 'space-between',
                    paddingVertical: theme.spacing(1),
                    borderBottomWidth: 1,
                    borderBottomColor: theme.colors.border,
                  }}
                >
                  <AppText variant="caption">{formatLocalDate(d.localDate, language)}</AppText>
                  <View style={{ flexDirection: 'row', gap: 6 }}>
                    {DAILY_PRAYERS.map((p) => (
                      <View
                        key={p}
                        style={{
                          width: 14,
                          height: 14,
                          borderRadius: 7,
                          borderWidth: 1,
                          borderColor: theme.colors.border,
                          backgroundColor: statusColor(theme, d.statuses[p]),
                        }}
                      />
                    ))}
                  </View>
                </View>
              );
            })}
        </>
      )}
    </Screen>
  );
}

function MonthButton(props: {
  direction: 'back' | 'forward';
  rtl: boolean;
  label: string;
  onPress: () => void;
  disabled?: boolean;
  testID: string;
}) {
  const theme = useAppTheme();
  return (
    <Pressable
      testID={props.testID}
      onPress={props.onPress}
      disabled={props.disabled}
      accessibilityRole="button"
      accessibilityLabel={props.label}
      accessibilityState={{ disabled: !!props.disabled }}
      style={{ width: theme.touchTarget, height: theme.touchTarget, alignItems: 'center', justifyContent: 'center', opacity: props.disabled ? 0.3 : 1 }}
    >
      <Ionicons
        name={props.direction === 'back' ? 'chevron-back' : 'chevron-forward'}
        size={24}
        color={theme.colors.primary}
        style={{ transform: [{ scaleX: props.rtl ? -1 : 1 }] }}
      />
    </Pressable>
  );
}
