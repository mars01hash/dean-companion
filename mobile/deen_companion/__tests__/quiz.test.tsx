import { fireEvent, screen, waitFor } from 'expo-router/testing-library';
import { StyleSheet } from 'react-native';

import { quizApi } from '../src/core/quran/quizApi';
import type { Quiz, QuizExplanation, QuizQuestion, QuizSummary } from '../src/core/quran/quizTypes';
import { parseQuranReference } from '../src/core/quran/quizTypes';
import { quranApi } from '../src/core/quran/quranApi';
import { useReaderSettings } from '../src/core/quran/readerSettings';
import type { ContentSource } from '../src/core/quran/types';
import { usePreferences } from '../src/core/state/preferences';
import { tasksApi } from '../src/core/tasks/tasksApi';
import type { DailyTask } from '../src/core/tasks/types';
import { openSignedIn, resetApp } from '../test-utils/appHarness';
import { makeMe } from '../test-utils/fixtures';

jest.mock('../src/core/auth/secureStorage', () => require('../test-utils/memorySecureStorage'));
jest.mock('../src/core/api/account', () => require('../test-utils/accountApiMock'));
jest.mock('../src/core/api/health', () => ({ getApiHealth: jest.fn() }));
jest.mock('../src/core/quran/quizApi', () => ({
  quizApi: { create: jest.fn(), get: jest.fn(), list: jest.fn(), submit: jest.fn(), selfAssess: jest.fn() },
}));
jest.mock('../src/core/tasks/tasksApi', () => ({
  tasksApi: { getToday: jest.fn(), getTask: jest.fn(), start: jest.fn(), complete: jest.fn(), skip: jest.fn(), getHistory: jest.fn() },
}));

/**
 * PLACEHOLDER content only: never real Quran text or translations
 * (CONTENT_GOVERNANCE rule 4). "نص اختباري" means "test text".
 */
const quiz = jest.mocked(quizApi);
const tasks = jest.mocked(tasksApi);

function source(overrides: Partial<ContentSource> = {}): ContentSource {
  return {
    contentVersionId: 'text-v1',
    contentType: 'QuranText',
    sourceKey: 'tanzil.quran-uthmani',
    name: 'Test text source',
    provider: 'Test provider',
    edition: 'Test',
    version: '1.1',
    language: 'ar',
    license: 'Test licence',
    licenseUrl: 'https://example.test/licence',
    attribution: 'Text attribution (test)',
    sourceUrl: 'https://example.test/',
    updatesUrl: null,
    notice: 'PLACEHOLDER NOTICE',
    isFixture: false,
    importedAtUtc: '2026-12-04T00:00:00Z',
    ...overrides,
  };
}

const opt = (id: string, text: string, isCorrect: boolean | null = null, reference: string | null = null) => ({ id, text, isCorrect, reference });

/** Placeholder explanation in the shape the server sends (approved translation + translator's note). */
function explain(refs: string[], chosenReference: string | null, language: string): QuizExplanation {
  return {
    kind: 'source',
    ayahs: refs.map((r) => ({
      reference: r,
      arabic: `نص اختباري ${r.split(':')[1]}`,
      translation: `${language} placeholder ${r.split(':')[1]}`,
      footnotes: r === '2:1' ? `${language} placeholder note` : null,
    })),
    chosenReference,
    reviewedText: null,
    reviewedBy: null,
    attribution: 'Translation attribution (test)',
  };
}

function questions(submitted: boolean, language = 'en'): QuizQuestion[] {
  const mark = (correct: boolean) => (submitted ? correct : null);
  const ref = (r: string) => (submitted ? r : null);
  return [
    {
      id: 'q-meaning',
      position: 0,
      type: 'MeaningComprehension',
      provenance: 'SourceDerived',
      reference: '2:1',
      promptKey: 'meaning-of-ayah',
      promptText: null,
      shownAyahs: [{ surah: 2, ayah: 1, reference: '2:1', text: 'نص اختباري 1' }],
      optionKind: 'translation',
      language,
      scored: true,
      options: [opt('o1', `${language} placeholder 3`, mark(false), ref('2:3')), opt('o2', `${language} placeholder 1`, mark(true), ref('2:1')), opt('o3', `${language} placeholder 2`, mark(false), ref('2:2'))],
      answer: submitted ? { selectedOptionId: 'o1', text: null, isCorrect: false, selfAssessment: null } : null,
      referenceAnswer: null,
      explanation: submitted ? explain(['2:1'], '2:3', language) : null,
    },
    {
      id: 'q-next',
      position: 1,
      type: 'MultipleChoice',
      provenance: 'SourceDerived',
      reference: '2:1-2',
      promptKey: 'next-ayah',
      promptText: null,
      shownAyahs: [{ surah: 2, ayah: 1, reference: '2:1', text: 'نص اختباري 1' }],
      optionKind: 'quran',
      language,
      scored: true,
      options: [opt('n1', 'نص اختباري 2', mark(true), ref('2:2')), opt('n2', 'نص اختباري 3', mark(false), ref('2:3')), opt('n3', 'نص اختباري 4', mark(false), ref('2:4'))],
      answer: submitted ? { selectedOptionId: 'n1', text: null, isCorrect: true, selfAssessment: null } : null,
      referenceAnswer: null,
      explanation: submitted ? explain(['2:1', '2:2'], null, language) : null,
    },
    {
      id: 'q-own',
      position: 2,
      type: 'ShortAnswer',
      provenance: 'SourceDerived',
      reference: '2:3',
      promptKey: 'own-words',
      promptText: null,
      shownAyahs: [{ surah: 2, ayah: 3, reference: '2:3', text: 'نص اختباري 3' }],
      optionKind: 'translation',
      language,
      scored: false,
      options: [],
      answer: submitted ? { selectedOptionId: null, text: 'My placeholder words', isCorrect: null, selfAssessment: null } : null,
      referenceAnswer: submitted ? `${language} placeholder 3` : null,
      explanation: submitted ? explain(['2:3'], null, language) : null,
    },
    {
      id: 'q-reflect',
      position: 3,
      type: 'PracticalReflection',
      provenance: 'SourceDerived',
      reference: '2:1-3',
      promptKey: 'reflection',
      promptText: null,
      shownAyahs: [],
      optionKind: 'translation',
      language,
      scored: false,
      options: [],
      answer: submitted ? { selectedOptionId: null, text: null, isCorrect: null, selfAssessment: null } : null,
      referenceAnswer: null,
      explanation: submitted ? explain(['2:1', '2:2', '2:3'], null, language) : null,
    },
  ];
}

function makeQuiz(overrides: Partial<Quiz> = {}, language = 'en'): Quiz {
  const submitted = overrides.status === 'Submitted';
  return {
    id: 'quiz-1',
    surah: 2,
    fromAyah: 1,
    toAyah: 3,
    reference: '2:1-3',
    language,
    status: 'Open',
    questions: questions(submitted, language),
    score: submitted ? { correct: 1, scored: 2, written: 2, scoringVersion: 1 } : null,
    selfReportedReading: null,
    task: null,
    text: source(),
    translation: source({ contentVersionId: 'en-v', contentType: 'QuranTranslation', language, attribution: 'Translation attribution (test)' }),
    generatorVersion: 1,
    disclaimer: 'server disclaimer',
    createdAtUtc: '2026-12-04T10:00:00Z',
    submittedAtUtc: submitted ? '2026-12-04T10:05:00Z' : null,
    ...overrides,
  };
}

function task(overrides: Partial<DailyTask> = {}): DailyTask {
  return {
    id: 'task-q',
    localDate: '2026-12-04',
    templateKey: 'quran.read-passage-quiz',
    templateVersion: 1,
    category: 'Quran',
    taskType: 'Quiz',
    completionMethod: 'QuizBased',
    durationMinutes: 10,
    difficulty: 'Easy',
    scheduledWindow: 'Anytime',
    contentReference: 'quran:2:1-3',
    title: 'Placeholder quiz task',
    instructions: 'Placeholder instructions',
    language: 'en',
    status: 'Pending',
    verificationStatus: null,
    generationSource: 'TemplateEngine',
    startedAtUtc: null,
    completedAtUtc: null,
    completionNote: null,
    verification: null,
    ...overrides,
  };
}

beforeEach(async () => {
  await resetApp();
  useReaderSettings.setState({ translationLanguages: null });
});

describe('reference parsing', () => {
  it('reads exact task assignments and ignores anything else', () => {
    expect(parseQuranReference('quran:112:1-4')).toEqual({ surah: 112, from: 1, to: 4 });
    expect(parseQuranReference('quran:2:255')).toEqual({ surah: 2, from: 255, to: 255 });
    expect(parseQuranReference('app:prayer')).toBeNull();
    expect(parseQuranReference('quran:next-passage:5')).toBeNull();
    expect(parseQuranReference(null)).toBeNull();
  });
});

describe('taking a quiz', () => {
  it('shows each question with its verse, keeps submit disabled until every choice is answered, then submits once', async () => {
    quiz.get.mockResolvedValue(makeQuiz());
    quiz.submit.mockResolvedValue(makeQuiz({ status: 'Submitted' }));
    await openSignedIn('/quiz/quiz-1');

    expect(await screen.findByTestId('quiz-prompt-0')).toHaveTextContent('Which is the approved translation of this ayah?');
    expect(screen.getByTestId('quiz-prompt-1')).toHaveTextContent('Which ayah comes next?');
    expect(screen.getByTestId('quiz-prompt-2')).toHaveTextContent('Write the meaning of this ayah in your own words.');
    const ayah = screen.getAllByTestId('quiz-ayah-2:1')[0]!;
    expect(StyleSheet.flatten(ayah.props.style).fontFamily).toBe('AmiriQuran_400Regular');
    expect(screen.getByTestId('quiz-submit')).toBeDisabled();
    expect(screen.getByTestId('quiz-answer-all')).toBeOnTheScreen();

    await fireEvent.press(screen.getByTestId('quiz-q0-option-1'));
    await fireEvent.press(screen.getByTestId('quiz-q1-option-0'));
    await fireEvent.changeText(screen.getByTestId('quiz-q2-text'), '  My placeholder words ');
    await fireEvent.press(screen.getByTestId('quiz-self-report'));
    expect(screen.getByTestId('quiz-submit')).toBeEnabled();
    await fireEvent.press(screen.getByTestId('quiz-submit'));

    await waitFor(() =>
      expect(quiz.submit).toHaveBeenCalledWith(
        'quiz-1',
        [
          { questionId: 'q-meaning', optionId: 'o2', text: null },
          { questionId: 'q-next', optionId: 'n1', text: null },
          { questionId: 'q-own', optionId: null, text: 'My placeholder words' },
          { questionId: 'q-reflect', optionId: null, text: null },
        ],
        true,
      ),
    );
    expect(await screen.findByTestId('quiz-result')).toBeOnTheScreen();
  });

  it('shows the attribution of the text and translation used', async () => {
    quiz.get.mockResolvedValue(makeQuiz());
    await openSignedIn('/quiz/quiz-1');

    expect(await screen.findByTestId('quiz-attribution')).toHaveTextContent(/Text attribution \(test\)/);
    expect(screen.getByTestId('quiz-attribution')).toHaveTextContent(/Translation attribution \(test\)/);
  });

  it('uses the Bangla font for Bangla translation options', async () => {
    usePreferences.setState({ language: 'bn' });
    quiz.get.mockResolvedValue(makeQuiz({}, 'bn'));
    await openSignedIn('/quiz/quiz-1', makeMe({ preferences: { ...makeMe().preferences, language: 'bn' } }));

    expect(await screen.findByTestId('quiz-prompt-0')).toHaveTextContent('এই আয়াতের অনুমোদিত অনুবাদ কোনটি?');
    expect(StyleSheet.flatten(screen.getByText('bn placeholder 1').props.style).fontFamily).toMatch(/^NotoSansBengali_/);
  });
});

describe('quiz result', () => {
  it('shows the score, what it does not prove, the correct answers and unscored written answers', async () => {
    quiz.get.mockResolvedValue(makeQuiz({ status: 'Submitted' }));
    await openSignedIn('/quiz/quiz-1');

    expect(await screen.findByTestId('quiz-score')).toHaveTextContent('1 of 2 choices matched the approved text and translation');
    expect(screen.getByText('Written answers are not scored (2).')).toBeOnTheScreen();
    expect(screen.getByTestId('quiz-disclaimer')).toHaveTextContent(/does not show how attentively you read/);
    expect(screen.getByTestId('quiz-q0-option-1-correct')).toHaveTextContent('Matches the source (2:1)');
    expect(screen.getByTestId('quiz-q2-written')).toHaveTextContent('My placeholder words');
    expect(screen.getByTestId('quiz-q2-reference')).toHaveTextContent('en placeholder 3');
    expect(screen.queryByTestId('quiz-submit')).toBeNull();
  });

  it('lets the user compare a short answer with the approved translation', async () => {
    quiz.get.mockResolvedValue(makeQuiz({ status: 'Submitted' }));
    quiz.selfAssess.mockResolvedValue(makeQuiz({ status: 'Submitted' }));
    await openSignedIn('/quiz/quiz-1');

    await fireEvent.press(await screen.findByTestId('quiz-q2-assess-Partly'));

    await waitFor(() => expect(quiz.selfAssess).toHaveBeenCalledWith('quiz-1', 'q-own', 'Partly'));
  });

  it('for a task, says the task is done and reports the app reading record separately', async () => {
    quiz.get.mockResolvedValue(makeQuiz({ status: 'Submitted', task: { taskId: 'task-q', completed: true, readingRecorded: false }, selfReportedReading: true }));
    await openSignedIn('/quiz/quiz-1');

    expect(await screen.findByTestId('quiz-task-link')).toHaveTextContent(/The task is marked as done with this quiz/);
    expect(screen.getByTestId('quiz-reading-record')).toHaveTextContent(/did not record these ayahs on screen today/);
    expect(screen.getByText('You said you read these ayahs.')).toBeOnTheScreen();
  });

  it('shows an error with retry when the quiz cannot load', async () => {
    quiz.get.mockRejectedValue(new Error('network'));
    await openSignedIn('/quiz/quiz-1');

    expect(await screen.findByText('Could not load the quiz.', undefined, { timeout: 5000 })).toBeOnTheScreen();
  });
});

describe('choosing a range', () => {
  it('starts a quiz on the chosen ayahs (at most the end of the surah) and opens it', async () => {
    jest.mocked(quranApi.getSurahs).mockResolvedValue({
      text: source(),
      surahs: [{ number: 2, arabicName: 'سورة اختبار', transliteratedName: 'Test-Surah', englishName: 'The Test', ayahCount: 3, revelationType: 'Medinan', revelationOrder: 87 }],
    });
    quiz.create.mockResolvedValue(makeQuiz());
    quiz.get.mockResolvedValue(makeQuiz());
    await openSignedIn('/quiz/new?surah=2&from=2');

    expect(await screen.findByTestId('quiz-range')).toHaveTextContent('2:2–3');
    await fireEvent.press(screen.getByTestId('quiz-start'));

    await waitFor(() => expect(quiz.create).toHaveBeenCalledWith({ surah: 2, fromAyah: 2, toAyah: 3, language: 'en' }));
    await waitFor(() => expect(screen).toHavePathname('/quiz/quiz-1'));
  });
});

const SURAHS = {
  text: source(),
  surahs: [{ number: 2, arabicName: 'سورة اختبار', transliteratedName: 'Test-Surah', englishName: 'The Test', ayahCount: 3, revelationType: 'Medinan' as const, revelationOrder: 87 }],
};

describe('quiz in Bangla', () => {
  it('can be started in Bangla from an English app', async () => {
    jest.mocked(quranApi.getSurahs).mockResolvedValue(SURAHS);
    quiz.create.mockResolvedValue(makeQuiz({}, 'bn'));
    quiz.get.mockResolvedValue(makeQuiz({}, 'bn'));
    await openSignedIn('/quiz/new?surah=2');

    await fireEvent.press(await screen.findByTestId('quiz-language-bn'));
    await fireEvent.press(screen.getByTestId('quiz-start'));

    await waitFor(() => expect(quiz.create).toHaveBeenCalledWith({ surah: 2, fromAyah: 1, toAyah: 3, language: 'bn' }));
    const prompt = await screen.findByTestId('quiz-prompt-0');
    expect(prompt).toHaveTextContent('এই আয়াতের অনুমোদিত অনুবাদ কোনটি?');
    expect(StyleSheet.flatten(prompt.props.style).fontFamily).toMatch(/^NotoSansBengali_/);
    expect(screen.getByText('Submit answers')).toBeOnTheScreen(); // app controls stay in the app language
  });

  it('defaults to the translation chosen in the reader', async () => {
    useReaderSettings.setState({ translationLanguages: ['bn'] });
    jest.mocked(quranApi.getSurahs).mockResolvedValue(SURAHS);
    await openSignedIn('/quiz/new?surah=2');

    expect(await screen.findByTestId('quiz-language-bn')).toBeSelected();
  });
});

describe('explanations', () => {
  it("explain each answer from the approved translation and the translator's notes, in the quiz language", async () => {
    quiz.get.mockResolvedValue(makeQuiz({ status: 'Submitted' }, 'bn'));
    await openSignedIn('/quiz/quiz-1');

    const meaning = await screen.findByTestId('quiz-q0-explanation');
    expect(meaning).toHaveTextContent(/ব্যাখ্যা/);
    expect(screen.getByTestId('quiz-q0-chosen')).toHaveTextContent('আপনার বেছে নেওয়া উত্তরটি 2:3-এর অনুবাদ।');
    expect(screen.getByTestId('quiz-q0-explanation-2:1')).toHaveTextContent('bn placeholder 1');
    expect(screen.getByTestId('quiz-q0-note-2:1')).toHaveTextContent('অনুবাদকের টীকা: bn placeholder note');
    expect(meaning).toHaveTextContent(/Translation attribution \(test\)/);
    expect(screen.getByTestId('quiz-q1-explanation')).toHaveTextContent(/bn placeholder 2/);
    expect(screen.queryByTestId('quiz-q1-chosen')).toBeNull(); // correct choice: nothing to correct
    expect(screen.getByTestId('quiz-q3-explanation')).toHaveTextContent(/এই আয়াতগুলোর অনুমোদিত অনুবাদ/);
  });

  it("shows a reviewer's explanation with the reviewer's name for reviewed questions", async () => {
    const submitted = makeQuiz({ status: 'Submitted' });
    const first = submitted.questions[0]!;
    submitted.questions[0] = {
      ...first,
      provenance: 'ReviewedBank',
      explanation: { ...first.explanation!, kind: 'reviewed', reviewedText: 'Placeholder reviewed explanation', reviewedBy: 'Test Reviewer' },
    };
    quiz.get.mockResolvedValue(submitted);
    await openSignedIn('/quiz/quiz-1');

    expect(await screen.findByTestId('quiz-q0-reviewed')).toHaveTextContent('Placeholder reviewed explanation');
    expect(screen.getByTestId('quiz-q0-explanation')).toHaveTextContent(/Explanation reviewed by Test Reviewer/);
  });

  it('are not shown before submission', async () => {
    quiz.get.mockResolvedValue(makeQuiz());
    await openSignedIn('/quiz/quiz-1');

    await screen.findByTestId('quiz-prompt-0');
    expect(screen.queryByTestId('quiz-q0-explanation')).toBeNull();
  });
});

describe('quiz from a task', () => {
  it('shows the assigned ayahs and starts the task quiz', async () => {
    tasks.getTask.mockResolvedValue(task());
    quiz.create.mockResolvedValue(makeQuiz({ task: { taskId: 'task-q', completed: false, readingRecorded: null } }));
    quiz.get.mockResolvedValue(makeQuiz());
    await openSignedIn('/task/task-q');

    expect(await screen.findByTestId('task-detail-passage')).toHaveTextContent('2:1–3');
    expect(screen.getByText('Read the assigned ayahs, then answer a short quiz.')).toBeOnTheScreen();
    await fireEvent.press(screen.getByTestId('task-take-quiz'));

    await waitFor(() => expect(quiz.create).toHaveBeenCalledWith({ dailyTaskId: 'task-q', language: 'en' }));
    await waitFor(() => expect(screen).toHavePathname('/quiz/quiz-1'));
  });

  it('shows quiz verification with the reading record and self-report as separate facts', async () => {
    tasks.getTask.mockResolvedValue(
      task({
        status: 'Completed',
        verificationStatus: 'QuizCompleted',
        verification: {
          status: 'QuizCompleted',
          method: 'QuizBased',
          recordedAtUtc: '2026-12-04T10:05:00Z',
          quizAttemptId: 'quiz-1',
          quizCorrect: 3,
          quizScored: 4,
          readingRecorded: true,
          selfReportedReading: true,
        },
      }),
    );
    await openSignedIn('/task/task-q');

    expect(await screen.findByTestId('task-detail-verification')).toHaveTextContent('Quiz answered: 3 of 4 choices matched the approved text and translation.');
    const evidence = screen.getByTestId('task-detail-evidence');
    expect(evidence).toHaveTextContent(/these ayahs were on screen that day/);
    expect(evidence).toHaveTextContent(/Your own statement: you read them/);
    expect(evidence).toHaveTextContent(/None of these shows how attentively you read/);
    expect(screen.getByTestId('task-take-quiz')).toHaveTextContent(/Open the quiz/);
    expect(screen.queryByTestId('task-detail-done')).toBeNull();
  });

  it('shows no quiz actions for tasks without assigned ayahs', async () => {
    tasks.getTask.mockResolvedValue(task({ contentReference: null, completionMethod: 'SelfReported', category: 'Reflection', taskType: 'Reflection' }));
    await openSignedIn('/task/task-q');

    expect(await screen.findByTestId('task-detail-instructions')).toBeOnTheScreen();
    expect(screen.queryByTestId('task-take-quiz')).toBeNull();
    expect(screen.queryByTestId('task-detail-passage')).toBeNull();
  });
});

describe('quiz history', () => {
  it('lists quizzes with their score or as not submitted', async () => {
    const items: QuizSummary[] = [
      { id: 'a', reference: '2:1-3', surah: 2, fromAyah: 1, toAyah: 3, status: 'Submitted', correct: 2, scored: 3, dailyTaskId: null, createdAtUtc: '2026-12-04T10:00:00Z', submittedAtUtc: '2026-12-04T10:05:00Z' },
      { id: 'b', reference: '1:1-2', surah: 1, fromAyah: 1, toAyah: 2, status: 'Open', correct: null, scored: null, dailyTaskId: null, createdAtUtc: '2026-12-03T10:00:00Z', submittedAtUtc: null },
    ];
    quiz.list.mockResolvedValue(items);
    await openSignedIn('/quiz/history');

    expect(await screen.findByTestId('quiz-history-a')).toHaveTextContent(/2:1-3.*2 of 3/);
    expect(screen.getByTestId('quiz-history-b')).toHaveTextContent(/Not submitted/);
  });

  it('explains how to start when there are no quizzes', async () => {
    quiz.list.mockResolvedValue([]);
    await openSignedIn('/quiz/history');

    expect(await screen.findByText(/No quizzes yet/)).toBeOnTheScreen();
  });
});
