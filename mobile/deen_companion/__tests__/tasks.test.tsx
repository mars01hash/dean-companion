import { fireEvent, screen, waitFor } from 'expo-router/testing-library';

import { tasksApi } from '../src/core/tasks/tasksApi';
import type { DailyTask, TodayTasks } from '../src/core/tasks/types';
import { usePreferences } from '../src/core/state/preferences';
import { openSignedIn, resetApp } from '../test-utils/appHarness';
import { makeMe } from '../test-utils/fixtures';

jest.mock('../src/core/auth/secureStorage', () => require('../test-utils/memorySecureStorage'));
jest.mock('../src/core/api/account', () => require('../test-utils/accountApiMock'));
jest.mock('../src/core/api/health', () => ({ getApiHealth: jest.fn() }));
jest.mock('../src/core/tasks/tasksApi', () => ({
  tasksApi: { getToday: jest.fn(), getTask: jest.fn(), start: jest.fn(), complete: jest.fn(), skip: jest.fn(), getHistory: jest.fn() },
}));

const api = jest.mocked(tasksApi);
const TODAY = '2026-12-05';

function task(overrides: Partial<DailyTask> = {}): DailyTask {
  return {
    id: 't1',
    localDate: TODAY,
    templateKey: 'reflection.gratitude',
    templateVersion: 1,
    category: 'Reflection',
    taskType: 'Reflection',
    completionMethod: 'SelfReported',
    durationMinutes: 3,
    difficulty: 'Easy',
    scheduledWindow: 'Anytime',
    contentReference: null,
    title: "One thing you're grateful for",
    instructions: 'Write down or think of one thing you are grateful for today.',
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

const day = (tasks: DailyTask[], gentleRestart = false): TodayTasks => ({ localDate: TODAY, gentleRestart, dailyTaskLimit: 3, tasks });

const THREE = [
  task(),
  task({ id: 't2', templateKey: 'family.check-in', category: 'Family', title: 'Check in with family', durationMinutes: 5 }),
  task({ id: 't3', templateKey: 'character.kind-word', category: 'Character', title: 'A kind word', durationMinutes: 2 }),
];

beforeEach(async () => {
  await resetApp();
  api.getToday.mockResolvedValue(day(THREE));
  api.getHistory.mockResolvedValue([]);
});

describe('Tasks tab', () => {
  it('lists today\'s tasks with category, duration, status and progress', async () => {
    await openSignedIn('/tasks');

    expect(await screen.findByText("One thing you're grateful for")).toBeOnTheScreen();
    expect(screen.getByText('Reflection · 3 min')).toBeOnTheScreen();
    expect(screen.getByTestId('task-family.check-in-status')).toHaveTextContent('To do');
    expect(screen.getByTestId('tasks-progress')).toHaveTextContent('0 of 3 done');
    expect(screen.getByText('Unfinished tasks are not carried over. Each day starts fresh.')).toBeOnTheScreen();
  });

  it('marks a task done and updates the list from the server answer', async () => {
    const done = task({ status: 'Completed', verificationStatus: 'SelfReported', completedAtUtc: '2026-12-05T08:00:00Z' });
    api.complete.mockResolvedValue(done);
    await openSignedIn('/tasks');
    api.getToday.mockResolvedValue(day([done, THREE[1]!, THREE[2]!])); // server state after the change

    await fireEvent.press(await screen.findByTestId('task-reflection.gratitude-done'));

    expect(api.complete).toHaveBeenCalledWith('t1', null);
    await waitFor(() => expect(screen.getByTestId('task-reflection.gratitude-status')).toHaveTextContent('Done'));
    expect(screen.queryByTestId('task-reflection.gratitude-done')).toBeNull();
  });

  it('starts and skips tasks', async () => {
    const started = task({ status: 'InProgress' });
    const skipped = { ...THREE[1]!, status: 'Skipped' as const };
    api.start.mockResolvedValue(started);
    api.skip.mockResolvedValue(skipped);
    await openSignedIn('/tasks');
    api.getToday.mockResolvedValue(day([started, skipped, THREE[2]!])); // server state after the changes

    await fireEvent.press(await screen.findByTestId('task-reflection.gratitude-start'));
    await fireEvent.press(screen.getByTestId('task-family.check-in-skip'));

    expect(api.start).toHaveBeenCalledWith('t1');
    expect(api.skip).toHaveBeenCalledWith('t2');
    await waitFor(() => expect(screen.getByTestId('task-family.check-in-status')).toHaveTextContent('Skipped'));
  });

  it('shows a gentle restart message on a lighter day', async () => {
    api.getToday.mockResolvedValue(day([THREE[2]!], true));
    await openSignedIn('/tasks');

    expect(await screen.findByTestId('gentle-restart')).toHaveTextContent(/A lighter day today/);
  });

  it('shows a helpful empty state when no templates are approved', async () => {
    api.getToday.mockResolvedValue(day([]));
    await openSignedIn('/tasks');

    expect(await screen.findByTestId('tasks-empty')).toBeOnTheScreen();
  });

  it('shows task text in the language the server returns', async () => {
    usePreferences.getState().setLanguage('bn');
    api.getToday.mockResolvedValue(day([task({ title: 'কৃতজ্ঞতার একটি বিষয়', language: 'bn' })]));
    await openSignedIn('/tasks', makeMe({ preferences: { language: 'bn' } }));

    expect(await screen.findByText('কৃতজ্ঞতার একটি বিষয়')).toBeOnTheScreen();
    expect(screen.getByText('আজকের কাজ')).toBeOnTheScreen();
  });
});

describe('language switch (regression)', () => {
  it('refetches tasks in the new language instead of showing cached English text', async () => {
    api.getToday.mockResolvedValueOnce(day([task()])).mockResolvedValue(day([task({ title: 'شيء تشعر بالامتنان له', language: 'ar' })]));
    await openSignedIn('/tasks');
    expect(await screen.findByText("One thing you're grateful for")).toBeOnTheScreen();

    usePreferences.getState().setLanguage('ar');

    expect(await screen.findByText('شيء تشعر بالامتنان له')).toBeOnTheScreen();
    expect(screen.queryByText("One thing you're grateful for")).toBeNull();
    expect(api.getToday).toHaveBeenCalledTimes(2);
  });
});

describe('task detail', () => {
  it('shows instructions and keeps verification separate from completion', async () => {
    api.getTask.mockResolvedValue(task());
    await openSignedIn('/task/t1');

    expect(await screen.findByTestId('task-detail-instructions')).toHaveTextContent(/grateful/);
    expect(screen.getByTestId('task-detail-verification')).toHaveTextContent('Not completed yet.');
    expect(screen.getByText('You mark it as done yourself.')).toBeOnTheScreen();
  });

  it('completes with a private note and shows "self-reported" verification', async () => {
    api.getTask.mockResolvedValueOnce(task()).mockResolvedValue(
      task({ status: 'Completed', verificationStatus: 'SelfReported', completionNote: 'After Fajr' }),
    );
    api.complete.mockResolvedValue(task({ status: 'Completed', verificationStatus: 'SelfReported', completionNote: 'After Fajr' }));
    await openSignedIn('/task/t1');

    await fireEvent.changeText(await screen.findByTestId('task-note'), 'After Fajr');
    await fireEvent.press(screen.getByTestId('task-detail-done'));

    expect(api.complete).toHaveBeenCalledWith('t1', 'After Fajr');
    expect(await screen.findByText(/Self-reported. The app does not check this/)).toBeOnTheScreen();
    expect(screen.getByTestId('task-detail-note')).toHaveTextContent('After Fajr');
    expect(screen.queryByTestId('task-detail-done')).toBeNull();
  });
});

describe('task history', () => {
  it('groups days and uses neutral wording for unfinished tasks', async () => {
    api.getHistory.mockResolvedValue([
      task({ status: 'Completed', verificationStatus: 'SelfReported' }),
      task({ id: 'old', localDate: '2026-12-04', status: 'NotDone' }),
    ]);
    await openSignedIn('/task/history');

    expect(await screen.findByTestId('task-history-2026-12-05-reflection.gratitude')).toHaveTextContent('Done');
    expect(screen.getByTestId('task-history-2026-12-04-reflection.gratitude')).toHaveTextContent('Not done');
  });
});

describe('home tasks card', () => {
  it('summarises progress and the next open task', async () => {
    api.getToday.mockResolvedValue(day([task({ status: 'Completed' }), THREE[1]!, THREE[2]!]));
    await openSignedIn('/home');

    expect(await screen.findByTestId('home-tasks-progress')).toHaveTextContent('1 of 3 done');
    expect(screen.getByTestId('home-tasks-next')).toHaveTextContent('Next: Check in with family');
  });
});
