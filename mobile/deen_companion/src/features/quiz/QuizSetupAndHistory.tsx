import { router, useLocalSearchParams } from 'expo-router';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Pressable, View } from 'react-native';

import { useSurahList } from '../../core/quran/hooks';
import { useCreateQuiz, useDefaultQuizLanguage, useQuizHistory } from '../../core/quran/quizHooks';
import { MAX_QUIZ_AYAHS, QUIZ_LANGUAGES, type QuizLanguage } from '../../core/quran/quizTypes';
import { useAppTheme } from '../../core/theme/useAppTheme';
import { AppText, Button, Card, Chip, ChipRow, EmptyState, ErrorState, FormError, LoadingState, Screen, ScreenHeader, Stepper } from '../../core/ui';

/** Choose an exact range (1–10 ayahs of one surah) and start a quiz on it. */
export function QuizSetupScreen() {
  const { t } = useTranslation();
  const params = useLocalSearchParams<{ surah: string; from?: string }>();
  const surahNumber = Number(params.surah);
  const list = useSurahList();
  const create = useCreateQuiz();
  const surah = list.data?.data.surahs.find((s) => s.number === surahNumber);
  const count = surah?.ayahCount ?? 1;
  const initialFrom = Math.min(Math.max(Number(params.from ?? '1') || 1, 1), count);
  const [range, setRange] = useState<{ from: number; to: number } | null>(null);
  const defaultLanguage = useDefaultQuizLanguage();
  const [chosenLanguage, setLanguage] = useState<QuizLanguage | null>(null);
  const language = chosenLanguage ?? defaultLanguage;
  const from = range?.from ?? initialFrom;
  const to = range?.to ?? Math.min(initialFrom + 4, count);

  const header = <ScreenHeader title={t('quiz.setupTitle')} backLabel={t('common.back')} onBack={() => router.back()} />;
  if (list.isPending) {
    return (
      <Screen testID="quiz-setup-screen">
        {header}
        <LoadingState label={t('common.loading')} />
      </Screen>
    );
  }
  if (!surah) {
    return (
      <Screen testID="quiz-setup-screen">
        {header}
        <ErrorState title={t('quran.loadError')} retryLabel={t('common.retry')} onRetry={() => void list.refetch()} />
      </Screen>
    );
  }

  const setFrom = (value: number) => setRange({ from: value, to: Math.min(Math.max(to, value), value + MAX_QUIZ_AYAHS - 1, count) });
  const setTo = (value: number) => setRange({ from: Math.min(from, value), to: value });

  return (
    <Screen testID="quiz-setup-screen">
      {header}
      <AppText>{t('quiz.setupIntro', { surah: `${surah.number} · ${surah.transliteratedName}` })}</AppText>
      <Card>
        <Stepper testID="quiz-from" label={t('quiz.from')} value={from} min={1} max={count} onChange={setFrom} decreaseLabel={t('quiz.earlier')} increaseLabel={t('quiz.later')} />
        <Stepper
          testID="quiz-to"
          label={t('quiz.to')}
          value={to}
          min={from}
          max={Math.min(count, from + MAX_QUIZ_AYAHS - 1)}
          onChange={setTo}
          decreaseLabel={t('quiz.earlier')}
          increaseLabel={t('quiz.later')}
        />
        <AppText variant="caption" tone="muted" testID="quiz-range">
          {`${surah.number}:${from}–${to}`}
        </AppText>
      </Card>
      <Card>
        <AppText variant="label" tone="muted">
          {t('quiz.language')}
        </AppText>
        <ChipRow label={t('quiz.language')}>
          {QUIZ_LANGUAGES.map((l) => (
            <Chip key={l} testID={`quiz-language-${l}`} label={l === 'bn' ? 'বাংলা' : 'English'} selected={language === l} onPress={() => setLanguage(l)} />
          ))}
        </ChipRow>
        <AppText variant="caption" tone="muted">
          {t('quiz.languageHint')}
        </AppText>
      </Card>
      <FormError message={create.isError ? t('quiz.startError') : null} />
      <Button
        testID="quiz-start"
        icon="help-circle-outline"
        label={t('quiz.start')}
        busy={create.isPending}
        onPress={() =>
          create.mutate(
            { surah: surah.number, fromAyah: from, toAyah: to, language },
            { onSuccess: (quiz) => router.replace({ pathname: '/quiz/[id]', params: { id: quiz.id } }) },
          )
        }
      />
    </Screen>
  );
}

/** The user's recent quizzes (newest first). */
export function QuizHistoryScreen() {
  const { t } = useTranslation();
  const theme = useAppTheme();
  const history = useQuizHistory();
  const header = <ScreenHeader title={t('quiz.historyTitle')} backLabel={t('common.back')} onBack={() => router.back()} />;

  return (
    <Screen testID="quiz-history-screen">
      {header}
      {history.isPending ? (
        <LoadingState label={t('common.loading')} />
      ) : history.isError ? (
        <ErrorState title={t('quiz.loadError')} retryLabel={t('common.retry')} onRetry={() => void history.refetch()} />
      ) : history.data.length === 0 ? (
        <EmptyState icon="help-circle-outline" title={t('quiz.historyTitle')} message={t('quiz.historyEmpty')} />
      ) : (
        <View style={{ gap: theme.spacing(1) }}>
          {history.data.map((q) => (
            <Pressable
              key={q.id}
              testID={`quiz-history-${q.id}`}
              accessibilityRole="button"
              onPress={() => router.push({ pathname: '/quiz/[id]', params: { id: q.id } })}
              style={{ padding: theme.spacing(1.5), borderRadius: theme.radius.sm, borderWidth: 1, borderColor: theme.colors.border, backgroundColor: theme.colors.surface }}
            >
              <View style={{ flexDirection: 'row', justifyContent: 'space-between', gap: theme.spacing(1) }}>
                <AppText weight="semibold">{q.reference}</AppText>
                <AppText tone="muted">
                  {q.status === 'Submitted' ? t('quiz.historyScore', { correct: q.correct, scored: q.scored }) : t('quiz.notSubmitted')}
                </AppText>
              </View>
              <AppText variant="caption" tone="muted">
                {q.createdAtUtc.slice(0, 10)}
              </AppText>
            </Pressable>
          ))}
        </View>
      )}
    </Screen>
  );
}
