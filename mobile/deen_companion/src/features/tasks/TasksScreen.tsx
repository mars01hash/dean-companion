import { router } from 'expo-router';
import { useTranslation } from 'react-i18next';

import { formatLocalDate } from '../../core/prayer/time';
import { useTodayTasks } from '../../core/tasks/hooks';
import { usePreferences } from '../../core/state/preferences';
import { AppText, Button, Card, EmptyState, ErrorState, LoadingState, Notice, Screen } from '../../core/ui';
import { TaskCard } from './TaskCard';

/** Tasks tab: today's small tasks. Each day starts fresh — nothing is carried over. */
export function TasksScreen() {
  const { t } = useTranslation();
  const language = usePreferences((s) => s.language);
  const today = useTodayTasks();

  return (
    <Screen testID="tasks-screen">
      <AppText variant="title">{t('tasks.title')}</AppText>

      {today.isPending ? (
        <LoadingState label={t('common.loading')} />
      ) : today.isError ? (
        <ErrorState title={t('tasks.loadError')} retryLabel={t('common.retry')} onRetry={() => void today.refetch()} />
      ) : (
        <>
          <AppText tone="muted" testID="tasks-date">
            {formatLocalDate(today.data.localDate, language)}
          </AppText>
          {today.data.gentleRestart ? <Notice testID="gentle-restart" message={t('tasks.gentleRestart')} /> : null}

          {today.data.tasks.length === 0 ? (
            <EmptyState testID="tasks-empty" icon="leaf-outline" title={t('tasks.title')} message={t('tasks.empty')} />
          ) : (
            <>
              <Card tone="soft">
                <AppText weight="semibold" testID="tasks-progress">
                  {t('tasks.progress', {
                    done: today.data.tasks.filter((x) => x.status === 'Completed').length,
                    total: today.data.tasks.length,
                  })}
                </AppText>
                {today.data.tasks.every((x) => x.status === 'Completed' || x.status === 'Skipped') ? (
                  <AppText testID="tasks-all-done">{t('tasks.allDone')}</AppText>
                ) : null}
              </Card>
              {today.data.tasks.map((task) => (
                <TaskCard key={task.id} task={task} />
              ))}
            </>
          )}

          <AppText variant="caption" tone="muted">
            {t('tasks.noBacklog')}
          </AppText>
          <Button testID="open-task-history" variant="secondary" icon="calendar-outline" label={t('tasks.history')} onPress={() => router.push('/task/history')} />
        </>
      )}
    </Screen>
  );
}
