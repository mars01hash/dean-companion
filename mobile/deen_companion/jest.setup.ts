/* Global Jest setup. */

// In-memory AsyncStorage (persisted UI preferences).
jest.mock('@react-native-async-storage/async-storage', () =>
  require('@react-native-async-storage/async-storage/jest/async-storage-mock'),
);

// Fonts are bundled assets; in tests treat them as loaded.
jest.mock('expo-font', () => ({
  ...jest.requireActual('expo-font'),
  useFonts: () => [true, null],
}));

jest.mock('react-native-safe-area-context', () => require('react-native-safe-area-context/jest/mock').default);

// Default for screens that show the prayer card: no method chosen yet, no logs.
// __tests__/prayer.test.tsx replaces this with its own mock.
jest.mock('./src/core/prayer/prayerApi', () => ({
  prayerApi: {
    getConfiguration: jest.fn(async () => null),
    updateConfiguration: jest.fn(),
    submitTimes: jest.fn(async () => undefined),
    getLogs: jest.fn(async () => []),
    createLog: jest.fn(),
    updateLog: jest.fn(),
    getMonthlySummary: jest.fn(),
  },
}));

// Default for screens that show tasks: an empty day. __tests__/tasks.test.tsx replaces this.
jest.mock('./src/core/tasks/tasksApi', () => ({
  tasksApi: {
    getToday: jest.fn(async () => ({ localDate: '2026-12-05', gentleRestart: false, dailyTaskLimit: 3, tasks: [] })),
    getTask: jest.fn(),
    start: jest.fn(),
    complete: jest.fn(),
    skip: jest.fn(),
    getHistory: jest.fn(async () => []),
  },
}));

// Default for screens that touch the Quran: nothing loaded. __tests__/quran.test.tsx replaces this.
jest.mock('./src/core/quran/quranApi', () => ({
  quranApi: {
    getSources: jest.fn(async () => ({ text: null, translations: [], tafsir: [] })),
    // No content by default: behaves like a server without an approved Quran text (404).
    getSurahs: jest.fn(async () => {
      const { ApiError } = jest.requireActual('./src/core/api/client');
      throw new ApiError('HTTP 404', 'http', 404);
    }),
    getSurah: jest.fn(),
    getBookmarks: jest.fn(async () => []),
    addBookmark: jest.fn(),
    removeBookmark: jest.fn(),
    recordSession: jest.fn(async () => undefined),
    getLatestSession: jest.fn(async () => null),
  },
}));

// expo-crypto's native randomUUID is stubbed in jest-expo; use Node's real implementation.
jest.mock('expo-crypto', () => ({
  ...jest.requireActual('expo-crypto'),
  randomUUID: () => jest.requireActual<{ randomUUID: () => string }>('crypto').randomUUID(),
}));
