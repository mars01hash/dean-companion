import { router, useLocalSearchParams } from 'expo-router';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { View } from 'react-native';

import { useCreateQuiz, useDefaultQuizLanguage } from '../../core/quran/quizHooks';
import { parseQuranReference } from '../../core/quran/quizTypes';
import { useTask, useTaskAction } from '../../core/tasks/hooks';
import { isOpen } from '../../core/tasks/types';
import { useAppTheme } from '../../core/theme/useAppTheme';
import { AppText, Button, Card, ErrorState, FormError, LoadingState, Screen, ScreenHeader, TextField } from '../../core/ui';

function InfoRow({ label, value, testID }: { label: string; value: string; testID?: string }) {
  const theme = useAppTheme();
  return (
    <View style={{ gap: 2, paddingVertical: theme.spacing(0.5) }}>
      <AppText variant="caption" tone="muted">
        {label}
      </AppText>
      <AppText testID={testID}>{value}</AppText>
    </View>
  );
}

/** Task details: instructions, how it is completed, and its (separate) verification status. */
export function TaskDetailScreen() {
  const { t } = useTranslation();
  const theme = useAppTheme();
  const { id } = useLocalSearchParams<{ id: string }>();
  const task = useTask(id);
  const action = useTaskAction();
  const createQuiz = useCreateQuiz();
  const quizLanguage = useDefaultQuizLanguage();
  const [note, setNote] = useState('');

  const header = <ScreenHeader title={task.data?.title ?? t('tasks.title')} backLabel={t('common.back')} onBack={() => router.back()} />;

  if (task.isPending) {
    return (
      <Screen testID="task-detail-screen">
        {header}
        <LoadingState label={t('common.loading')} />
      </Screen>
    );
  }
  if (task.isError) {
    return (
      <Screen testID="task-detail-screen">
        {header}
        <ErrorState title={t('tasks.notFound')} retryLabel={t('common.retry')} onRetry={() => void task.refetch()} />
      </Screen>
    );
  }

  const data = task.data;
  const open = isOpen(data);
  const passage = parseQuranReference(data.contentReference);
  const v = data.verification;
  const verification =
    data.verificationStatus === 'SelfReported'
      ? t('tasks.verificationSelf')
      : data.verificationStatus === 'QuizCompleted' && v
        ? t('tasks.verificationQuiz', { correct: v.quizCorrect, scored: v.quizScored })
        : data.verificationStatus === null
          ? t('tasks.verificationNone')
          : data.verificationStatus;
  const openQuiz = () =>
    createQuiz.mutate({ dailyTaskId: data.id, language: quizLanguage }, { onSuccess: (quiz) => router.push({ pathname: '/quiz/[id]', params: { id: quiz.id } }) });

  return (
    <Screen testID="task-detail-screen">
      {header}
      <AppText variant="caption" tone="muted" testID="task-detail-status">
        {t(`taskStatus.${data.status}`)}
      </AppText>
      <Card>
        <AppText testID="task-detail-instructions">{data.instructions}</AppText>
      </Card>
      <Card>
        <InfoRow label={t('tasks.category')} value={t(`taskCategory.${data.category}`)} />
        <InfoRow label={t('tasks.duration')} value={t('tasks.minutes', { count: data.durationMinutes })} />
        <InfoRow label={t('tasks.suggestedTime')} value={t(`taskWindow.${data.scheduledWindow}`)} />
        <InfoRow
          label={t('tasks.completion')}
          value={data.completionMethod === 'QuizBased' ? t('tasks.completionQuiz') : t('tasks.completionSelf')}
        />
        {passage ? (
          <InfoRow label={t('tasks.assigned')} value={`${passage.surah}:${passage.from}–${passage.to}`} testID="task-detail-passage" />
        ) : null}
        <InfoRow label={t('tasks.verification')} value={verification} testID="task-detail-verification" />
        {data.verificationStatus === 'QuizCompleted' && v ? (
          <View testID="task-detail-evidence" style={{ gap: 2 }}>
            <AppText variant="caption">{v.readingRecorded ? t('tasks.readingYes') : t('tasks.readingNo')}</AppText>
            {v.selfReportedReading ? <AppText variant="caption">{t('tasks.selfReportYes')}</AppText> : null}
            <AppText variant="caption" tone="muted">
              {t('tasks.quizNotProof')}
            </AppText>
          </View>
        ) : null}
        {data.completionNote ? <InfoRow label={t('tasks.note')} value={data.completionNote} testID="task-detail-note" /> : null}
      </Card>

      {passage ? (
        <View style={{ gap: theme.spacing(1) }}>
          <Button
            testID="task-read-ayahs"
            variant="secondary"
            icon="book-outline"
            label={t('tasks.readAyahs')}
            onPress={() => router.push({ pathname: '/read/[surah]', params: { surah: String(passage.surah), ayah: String(passage.from) } })}
          />
          {open || v?.quizAttemptId ? (
            <Button
              testID="task-take-quiz"
              icon="help-circle-outline"
              label={open ? t('tasks.takeQuiz') : t('tasks.openQuiz')}
              busy={createQuiz.isPending}
              onPress={openQuiz}
            />
          ) : null}
          <FormError message={createQuiz.isError ? t('tasks.quizError') : null} />
        </View>
      ) : null}
      <FormError message={action.isError ? t('tasks.actionError') : null} />
      {open ? (
        <View style={{ gap: theme.spacing(1) }}>
          <TextField testID="task-note" label={t('tasks.note')} hint={t('tasks.noteHint')} value={note} onChangeText={setNote} maxLength={500} multiline />
          <Button
            testID="task-detail-done"
            icon="checkmark"
            label={t('tasks.done')}
            busy={action.isPending}
            onPress={() => action.mutate({ id: data.id, action: 'complete', note })}
          />
          {data.status === 'Pending' ? (
            <Button testID="task-detail-start" variant="secondary" label={t('tasks.start')} onPress={() => action.mutate({ id: data.id, action: 'start' })} />
          ) : null}
          <Button testID="task-detail-skip" variant="ghost" label={t('tasks.skip')} onPress={() => action.mutate({ id: data.id, action: 'skip' })} />
        </View>
      ) : null}
    </Screen>
  );
}
