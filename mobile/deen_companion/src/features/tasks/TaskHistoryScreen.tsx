import { router } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { View } from 'react-native';

import { usePrayerLocation } from '../../core/prayer/hooks';
import { addDays, formatLocalDate, todayIn } from '../../core/prayer/time';
import { useTaskHistory } from '../../core/tasks/hooks';
import type { DailyTask } from '../../core/tasks/types';
import { usePreferences } from '../../core/state/preferences';
import { useAppTheme } from '../../core/theme/useAppTheme';
import { AppText, Card, EmptyState, ErrorState, LoadingState, Screen, ScreenHeader } from '../../core/ui';

const DAYS = 14;

/** The last two weeks of tasks, grouped by day. Neutral wording: "Not done", never failure. */
export function TaskHistoryScreen() {
  const { t } = useTranslation();
  const theme = useAppTheme();
  const language = usePreferences((s) => s.language);
  const location = usePrayerLocation();
  const today = todayIn(location?.timeZoneId ?? 'Asia/Dhaka');
  const history = useTaskHistory(addDays(today, -(DAYS - 1)), today);

  const byDay = new Map<string, DailyTask[]>();
  for (const task of history.data ?? []) {
    byDay.set(task.localDate, [...(byDay.get(task.localDate) ?? []), task]);
  }

  return (
    <Screen testID="task-history-screen">
      <ScreenHeader title={t('tasks.historyTitle')} backLabel={t('common.back')} onBack={() => router.back()} />
      {history.isPending ? (
        <LoadingState label={t('common.loading')} />
      ) : history.isError ? (
        <ErrorState title={t('tasks.loadError')} retryLabel={t('common.retry')} onRetry={() => void history.refetch()} />
      ) : byDay.size === 0 ? (
        <EmptyState icon="calendar-outline" title={t('tasks.historyTitle')} message={t('tasks.historyEmpty')} />
      ) : (
        [...byDay.entries()].map(([date, tasks]) => (
          <Card key={date} testID={`task-history-${date}`}>
            <AppText variant="label">{formatLocalDate(date, language)}</AppText>
            {tasks.map((task) => (
              <View key={task.id} style={{ flexDirection: 'row', justifyContent: 'space-between', gap: theme.spacing(1) }}>
                <AppText style={{ flex: 1 }}>{task.title}</AppText>
                <AppText tone={task.status === 'Completed' ? 'success' : 'muted'} testID={`task-history-${date}-${task.templateKey}`}>
                  {t(`taskStatus.${task.status}`)}
                </AppText>
              </View>
            ))}
          </Card>
        ))
      )}
      <AppText variant="caption" tone="muted">
        {t('tasks.noBacklog')}
      </AppText>
    </Screen>
  );
}
