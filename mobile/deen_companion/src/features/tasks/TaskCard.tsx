import Ionicons from '@expo/vector-icons/Ionicons';
import { router } from 'expo-router';
import type { ComponentProps } from 'react';
import { useTranslation } from 'react-i18next';
import { Pressable, View } from 'react-native';

import { useTaskAction } from '../../core/tasks/hooks';
import { isOpen, type DailyTask, type TaskCategory } from '../../core/tasks/types';
import { useAppTheme } from '../../core/theme/useAppTheme';
import { AppText, Button } from '../../core/ui';

export const CATEGORY_ICONS: Record<TaskCategory, ComponentProps<typeof Ionicons>['name']> = {
  Salah: 'time-outline',
  Quran: 'book-outline',
  Hadith: 'library-outline',
  Zikr: 'ellipse-outline',
  Dua: 'hand-left-outline',
  IslamicKnowledge: 'school-outline',
  Character: 'heart-outline',
  Family: 'people-outline',
  Reflection: 'sunny-outline',
};

/** One task in today's list: what it is, how long, its status, and quick actions. */
export function TaskCard({ task }: { task: DailyTask }) {
  const { t } = useTranslation();
  const theme = useAppTheme();
  const action = useTaskAction();
  const open = isOpen(task);

  return (
    <View
      testID={`task-${task.templateKey}`}
      style={{
        backgroundColor: theme.colors.surface,
        borderRadius: theme.radius.md,
        borderWidth: 1,
        borderColor: task.status === 'Completed' ? theme.colors.primary : theme.colors.border,
        padding: theme.spacing(2),
        gap: theme.spacing(1),
        opacity: task.status === 'Skipped' ? 0.7 : 1,
      }}
    >
      <Pressable
        onPress={() => router.push({ pathname: '/task/[id]', params: { id: task.id } })}
        accessibilityRole="button"
        accessibilityLabel={`${task.title}, ${t(`taskStatus.${task.status}`)}`}
        style={{ flexDirection: 'row', gap: theme.spacing(1.5), alignItems: 'flex-start' }}
      >
        <Ionicons name={CATEGORY_ICONS[task.category]} size={24} color={theme.colors.accent} accessibilityElementsHidden importantForAccessibility="no" />
        <View style={{ flex: 1, gap: 2 }}>
          <AppText variant="heading">{task.title}</AppText>
          <AppText variant="caption" tone="muted">
            {`${t(`taskCategory.${task.category}`)} · ${t('tasks.minutes', { count: task.durationMinutes })}`}
          </AppText>
        </View>
        <AppText variant="caption" tone={task.status === 'Completed' ? 'success' : 'muted'} testID={`task-${task.templateKey}-status`}>
          {t(`taskStatus.${task.status}`)}
        </AppText>
      </Pressable>

      {open ? (
        <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: theme.spacing(1) }}>
          {task.status === 'Pending' ? (
            <Button
              fullWidth={false}
              variant="secondary"
              label={t('tasks.start')}
              testID={`task-${task.templateKey}-start`}
              onPress={() => action.mutate({ id: task.id, action: 'start' })}
            />
          ) : null}
          <Button
            fullWidth={false}
            icon="checkmark"
            label={t('tasks.done')}
            testID={`task-${task.templateKey}-done`}
            busy={action.isPending}
            onPress={() => action.mutate({ id: task.id, action: 'complete' })}
          />
          <Button
            fullWidth={false}
            variant="ghost"
            label={t('tasks.skip')}
            testID={`task-${task.templateKey}-skip`}
            onPress={() => action.mutate({ id: task.id, action: 'skip' })}
          />
        </View>
      ) : null}
      {action.isError ? (
        <AppText variant="caption" tone="danger">
          {t('tasks.actionError')}
        </AppText>
      ) : null}
    </View>
  );
}
