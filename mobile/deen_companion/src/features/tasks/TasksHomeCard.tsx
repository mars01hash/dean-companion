import { router } from 'expo-router';
import { useTranslation } from 'react-i18next';

import { useTodayTasks } from '../../core/tasks/hooks';
import { isOpen } from '../../core/tasks/types';
import { AppText, Button, Card, ErrorState, LoadingState } from '../../core/ui';

/** Home summary of today's tasks. */
export function TasksHomeCard() {
  const { t } = useTranslation();
  const today = useTodayTasks();
  const tasks = today.data?.tasks ?? [];
  const next = tasks.find(isOpen);

  return (
    <Card testID="home-tasks-card">
      <AppText variant="heading">{t('tasks.title')}</AppText>
      {today.isPending ? (
        <LoadingState label={t('common.loading')} />
      ) : today.isError ? (
        <ErrorState title={t('tasks.loadError')} retryLabel={t('common.retry')} onRetry={() => void today.refetch()} />
      ) : tasks.length === 0 ? (
        <AppText tone="muted">{t('tasks.empty')}</AppText>
      ) : (
        <>
          <AppText weight="semibold" testID="home-tasks-progress">
            {t('tasks.progress', { done: tasks.filter((x) => x.status === 'Completed').length, total: tasks.length })}
          </AppText>
          {next ? <AppText testID="home-tasks-next">{t('tasks.next', { title: next.title })}</AppText> : <AppText>{t('tasks.allDone')}</AppText>}
          <Button testID="home-open-tasks" variant="secondary" icon="checkbox-outline" label={t('tasks.open')} onPress={() => router.push('/tasks')} />
        </>
      )}
    </Card>
  );
}
