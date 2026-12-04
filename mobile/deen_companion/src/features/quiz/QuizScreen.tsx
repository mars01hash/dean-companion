import Ionicons from '@expo/vector-icons/Ionicons';
import { router, useLocalSearchParams } from 'expo-router';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Pressable, View } from 'react-native';

import { useQuiz, useSelfAssess, useSubmitQuiz } from '../../core/quran/quizHooks';
import type { Quiz, QuizExplanation, QuizOption, QuizQuestion, SelfAssessment } from '../../core/quran/quizTypes';
import { scriptForLanguage, type Script } from '../../core/theme/fonts';
import type { AppLanguage } from '../../core/i18n/languages';
import { useAppTheme } from '../../core/theme/useAppTheme';
import { AppText, Button, Card, Chip, ChipRow, ErrorState, FormError, LoadingState, Notice, Screen, ScreenHeader, TextField } from '../../core/ui';
import { FixtureBanner } from '../quran/QuranParts';

const ASSESSMENTS: SelfAssessment[] = ['Matches', 'Partly', 'NotYet'];

/** Font for option text: Arabic ayahs in the Quran font, translations in their own language's font. */
function optionScript(question: QuizQuestion): Script {
  if (question.optionKind === 'quran') return 'quran';
  return scriptForLanguage(question.language as AppLanguage);
}

function ShownAyahs({ question }: { question: QuizQuestion }) {
  return (
    <>
      {question.shownAyahs.map((ayah) => (
        <AppText
          key={ayah.reference}
          testID={`quiz-ayah-${ayah.reference}`}
          script="quran"
          align="right"
          style={{ fontSize: 24, lineHeight: 50, writingDirection: 'rtl' }}
        >
          {ayah.text}
        </AppText>
      ))}
    </>
  );
}

function OptionButton(props: { question: QuizQuestion; option: QuizOption; selected: boolean; onPress?: () => void; testID: string }) {
  const { question, option, selected, onPress, testID } = props;
  const theme = useAppTheme();
  const { qt, script } = useQuizText(question.language);
  const reviewed = option.isCorrect !== null;
  const isQuran = question.optionKind === 'quran';
  const border = reviewed && option.isCorrect ? theme.colors.success : selected ? theme.colors.primary : theme.colors.border;
  return (
    <Pressable
      testID={testID}
      onPress={onPress}
      disabled={!onPress}
      accessibilityRole="radio"
      accessibilityState={{ selected, checked: selected, disabled: !onPress }}
      style={({ pressed }) => ({
        minHeight: theme.touchTarget,
        flexDirection: 'row',
        alignItems: 'center',
        gap: theme.spacing(1.5),
        padding: theme.spacing(1.5),
        borderRadius: theme.radius.sm,
        borderWidth: reviewed && (option.isCorrect || selected) ? 2 : 1,
        borderColor: border,
        backgroundColor: selected ? theme.colors.primarySoft : theme.colors.surface,
        opacity: pressed ? 0.85 : 1,
      })}
    >
      <Ionicons
        name={reviewed ? (option.isCorrect ? 'checkmark-circle' : selected ? 'close-circle' : 'ellipse-outline') : selected ? 'radio-button-on' : 'radio-button-off'}
        size={22}
        color={reviewed && option.isCorrect ? theme.colors.success : reviewed && selected ? theme.colors.danger : selected ? theme.colors.primary : theme.colors.textMuted}
        accessibilityElementsHidden
        importantForAccessibility="no"
      />
      <View style={{ flex: 1, gap: 2 }}>
        <AppText
          script={optionScript(question)}
          align={isQuran ? 'right' : undefined}
          style={isQuran ? { fontSize: 22, lineHeight: 46, writingDirection: 'rtl' } : undefined}
        >
          {option.text}
        </AppText>
        {reviewed && option.isCorrect ? (
          <AppText variant="caption" tone="success" script={script} testID={`${testID}-correct`}>
            {qt('quiz.correctOption', { ref: option.reference })}
          </AppText>
        ) : null}
        {reviewed && selected ? (
          <AppText variant="caption" tone="muted" script={script}>
            {qt('quiz.yourChoice')}
          </AppText>
        ) : null}
      </View>
    </Pressable>
  );
}

/** Quiz content (questions, explanations) follows the quiz language, which may differ from the app language. */
function useQuizText(language: string) {
  const { i18n } = useTranslation();
  return { qt: i18n.getFixedT(language), script: scriptForLanguage(language as AppLanguage) };
}

function Prompt({ question, index, total }: { question: QuizQuestion; index: number; total: number }) {
  const { qt, script } = useQuizText(question.language);
  return (
    <View style={{ gap: 4 }}>
      <AppText variant="caption" tone="muted" script={script}>
        {qt('quiz.questionOf', { n: index + 1, total })} · {question.reference}
        {question.provenance === 'ReviewedBank' ? ` · ${qt('quiz.reviewedQuestion')}` : ''}
      </AppText>
      <AppText variant="heading" testID={`quiz-prompt-${index}`} script={script}>
        {question.promptText ?? qt(`quiz.prompt.${question.promptKey}`)}
      </AppText>
    </View>
  );
}

function TranslatorNote({ text, language, testID }: { text: string; language: string; testID?: string }) {
  const { qt, script } = useQuizText(language);
  return (
    <AppText variant="caption" tone="muted" script={script} testID={testID}>
      {`${qt('quiz.translatorNote')}: ${text}`}
    </AppText>
  );
}

/**
 * Why the answer is what it is — taken only from the approved translation and
 * its translator's notes (verbatim), or a reviewer's explanation for reviewed
 * questions. The app writes no explanation of its own.
 */
function Explanation({ question, explanation, index }: { question: QuizQuestion; explanation: QuizExplanation; index: number }) {
  const theme = useAppTheme();
  const { qt, script } = useQuizText(question.language);
  const chosen =
    explanation.chosenReference === null
      ? null
      : question.optionKind === 'quran'
        ? qt('quiz.chosenAyah', { ref: explanation.chosenReference })
        : qt('quiz.chosenTranslationOf', { ref: explanation.chosenReference });
  return (
    <View testID={`quiz-q${index}-explanation`} style={{ gap: theme.spacing(1), padding: theme.spacing(1.5), borderRadius: theme.radius.sm, backgroundColor: theme.colors.accentSoft }}>
      <AppText variant="label" script={script}>
        {question.type === 'PracticalReflection' ? qt('quiz.rangeTranslation') : qt('quiz.explanation')}
      </AppText>
      {chosen ? (
        <AppText script={script} testID={`quiz-q${index}-chosen`}>
          {chosen}
        </AppText>
      ) : null}
      {explanation.kind === 'reviewed' && explanation.reviewedText ? (
        <>
          <AppText script={script} testID={`quiz-q${index}-reviewed`}>
            {explanation.reviewedText}
          </AppText>
          <AppText variant="caption" tone="muted" script={script}>
            {qt('quiz.reviewedBy', { name: explanation.reviewedBy })}
          </AppText>
        </>
      ) : null}
      {explanation.ayahs.map((a) => (
        <View key={a.reference} style={{ gap: 4 }}>
          <AppText variant="caption" tone="muted">
            {a.reference}
          </AppText>
          {question.type === 'MultipleChoice' || question.type === 'PracticalReflection' ? (
            <AppText script="quran" align="right" style={{ fontSize: 20, lineHeight: 42, writingDirection: 'rtl' }}>
              {a.arabic}
            </AppText>
          ) : null}
          <AppText script={script} testID={`quiz-q${index}-explanation-${a.reference}`}>
            {a.translation}
          </AppText>
          {a.footnotes ? <TranslatorNote text={a.footnotes} language={question.language} testID={`quiz-q${index}-note-${a.reference}`} /> : null}
        </View>
      ))}
      <AppText variant="caption" tone="muted" script={script}>
        {qt('quiz.explanationSource', { attribution: explanation.attribution })}
      </AppText>
    </View>
  );
}

type Draft = Record<string, { optionId?: string; text?: string }>;

function OpenQuiz({ quiz }: { quiz: Quiz }) {
  const { t } = useTranslation();
  const theme = useAppTheme();
  const submit = useSubmitQuiz(quiz.id);
  const [draft, setDraft] = useState<Draft>({});
  const [selfReported, setSelfReported] = useState(false);

  const total = quiz.questions.length;
  const allChoicesAnswered = quiz.questions.filter((q) => q.scored).every((q) => draft[q.id]?.optionId);
  const set = (id: string, value: { optionId?: string; text?: string }) => setDraft((d) => ({ ...d, [id]: { ...d[id], ...value } }));

  const onSubmit = () =>
    submit.mutate({
      answers: quiz.questions.map((q) => ({
        questionId: q.id,
        optionId: q.scored ? (draft[q.id]?.optionId ?? null) : null,
        text: q.scored ? null : draft[q.id]?.text?.trim() || null,
      })),
      selfReportedReading: selfReported ? true : null,
    });

  return (
    <>
      {quiz.questions.map((q, index) => (
        <Card key={q.id} testID={`quiz-question-${index}`}>
          <Prompt question={q} index={index} total={total} />
          <ShownAyahs question={q} />
          {q.scored ? (
            <View accessibilityRole="radiogroup" style={{ gap: theme.spacing(1) }}>
              {q.options.map((o, i) => (
                <OptionButton
                  key={o.id}
                  testID={`quiz-q${index}-option-${i}`}
                  question={q}
                  option={o}
                  selected={draft[q.id]?.optionId === o.id}
                  onPress={() => set(q.id, { optionId: o.id })}
                />
              ))}
            </View>
          ) : (
            <TextField
              testID={`quiz-q${index}-text`}
              label={t('quiz.yourAnswer')}
              hint={q.type === 'ShortAnswer' ? t('quiz.ownWordsHint') : t('quiz.reflectionHint')}
              value={draft[q.id]?.text ?? ''}
              onChangeText={(text) => set(q.id, { text })}
              maxLength={1000}
              multiline
            />
          )}
        </Card>
      ))}

      <Card>
        <ChipRow label={t('quiz.selfReport')}>
          <Chip testID="quiz-self-report" label={t('quiz.selfReport')} selected={selfReported} onPress={() => setSelfReported((v) => !v)} />
        </ChipRow>
        <AppText variant="caption" tone="muted">
          {t('quiz.selfReportHint')}
        </AppText>
      </Card>

      <FormError message={submit.isError ? t('quiz.submitError') : null} />
      {!allChoicesAnswered ? (
        <AppText variant="caption" tone="muted" testID="quiz-answer-all">
          {t('quiz.answerAll')}
        </AppText>
      ) : null}
      <Button testID="quiz-submit" icon="checkmark" label={t('quiz.submit')} busy={submit.isPending} disabled={!allChoicesAnswered} onPress={onSubmit} />
    </>
  );
}

function QuizResult({ quiz }: { quiz: Quiz }) {
  const { t } = useTranslation();
  const theme = useAppTheme();
  const assess = useSelfAssess(quiz.id);
  const score = quiz.score!;
  const total = quiz.questions.length;

  return (
    <>
      <Card testID="quiz-result">
        <AppText variant="label" tone="muted">
          {t('quiz.resultTitle')}
        </AppText>
        <AppText variant="title" testID="quiz-score">
          {t('quiz.score', { correct: score.correct, scored: score.scored })}
        </AppText>
        {score.written > 0 ? <AppText tone="muted">{t('quiz.notScored', { count: score.written })}</AppText> : null}
        {quiz.task?.completed ? (
          <View style={{ gap: 4 }} testID="quiz-task-link">
            <AppText tone="success">{t('quiz.taskCompleted')}</AppText>
            <AppText variant="caption" testID="quiz-reading-record">
              {quiz.task.readingRecorded ? t('quiz.readingRecorded') : t('quiz.readingNotRecorded')}
            </AppText>
          </View>
        ) : null}
        {quiz.selfReportedReading ? <AppText variant="caption">{t('quiz.selfReported')}</AppText> : null}
      </Card>
      <Notice testID="quiz-disclaimer" message={t('quiz.disclaimer')} />

      {quiz.questions.map((q, index) => (
        <Card key={q.id} testID={`quiz-review-${index}`}>
          <Prompt question={q} index={index} total={total} />
          <ShownAyahs question={q} />
          {q.scored ? (
            <View style={{ gap: theme.spacing(1) }}>
              {q.answer?.selectedOptionId ? null : (
                <AppText tone="danger" variant="caption">
                  {t('quiz.noAnswer')}
                </AppText>
              )}
              {q.options.map((o, i) => (
                <OptionButton key={o.id} testID={`quiz-q${index}-option-${i}`} question={q} option={o} selected={q.answer?.selectedOptionId === o.id} />
              ))}
            </View>
          ) : (
            <View style={{ gap: theme.spacing(1) }}>
              <AppText variant="label" tone="muted">
                {t('quiz.yourAnswer')}
              </AppText>
              <AppText testID={`quiz-q${index}-written`}>{q.answer?.text ?? t('quiz.noAnswer')}</AppText>
              {q.type === 'ShortAnswer' && q.referenceAnswer ? (
                <>
                  <AppText variant="label" tone="muted">
                    {t('quiz.compareWith', { ref: q.reference })}
                  </AppText>
                  <AppText testID={`quiz-q${index}-reference`} script={scriptForLanguage(q.language as AppLanguage)}>
                    {q.referenceAnswer}
                  </AppText>
                  {q.explanation?.ayahs[0]?.footnotes ? (
                    <TranslatorNote text={q.explanation.ayahs[0].footnotes} language={q.language} testID={`quiz-q${index}-note`} />
                  ) : null}
                  <AppText variant="caption" tone="muted">
                    {t('quiz.selfAssess')}
                  </AppText>
                  <ChipRow label={t('quiz.selfAssess')}>
                    {ASSESSMENTS.map((a) => (
                      <Chip
                        key={a}
                        testID={`quiz-q${index}-assess-${a}`}
                        label={t(`quiz.assess.${a}`)}
                        selected={q.answer?.selfAssessment === a}
                        onPress={() => assess.mutate({ questionId: q.id, assessment: a })}
                      />
                    ))}
                  </ChipRow>
                </>
              ) : null}
            </View>
          )}
          {q.explanation && q.type !== 'ShortAnswer' ? <Explanation question={q} explanation={q.explanation} index={index} /> : null}
        </Card>
      ))}
    </>
  );
}

/** A quiz on an exact ayah range: answer, submit once, then review against the approved source. */
export function QuizScreen() {
  const { t } = useTranslation();
  const { id } = useLocalSearchParams<{ id: string }>();
  const quiz = useQuiz(id);
  const header = <ScreenHeader title={quiz.data ? `${t('quiz.title')} · ${quiz.data.reference}` : t('quiz.title')} backLabel={t('common.back')} onBack={() => router.back()} />;

  if (quiz.isPending) {
    return (
      <Screen testID="quiz-screen">
        {header}
        <LoadingState label={t('common.loading')} />
      </Screen>
    );
  }
  if (quiz.isError) {
    return (
      <Screen testID="quiz-screen">
        {header}
        <ErrorState title={t('quiz.loadError')} retryLabel={t('common.retry')} onRetry={() => void quiz.refetch()} />
      </Screen>
    );
  }

  const data = quiz.data;
  const fixture = data.text.isFixture || data.translation.isFixture;
  return (
    <Screen testID="quiz-screen">
      {header}
      {fixture ? <FixtureBanner /> : null}
      {data.status === 'Submitted' ? <QuizResult quiz={data} /> : <OpenQuiz quiz={data} />}
      <Card testID="quiz-attribution">
        <AppText variant="caption">{data.text.attribution}</AppText>
        <AppText variant="caption">{data.translation.attribution}</AppText>
        <Button variant="ghost" fullWidth={false} label={t('quiz.sources')} onPress={() => router.push('/read/sources')} />
      </Card>
    </Screen>
  );
}
