import AsyncStorage from '@react-native-async-storage/async-storage';
import { act, fireEvent, screen, waitFor } from 'expo-router/testing-library';
import { StyleSheet } from 'react-native';

import { ApiError } from '../src/core/api/client';
import { quranApi } from '../src/core/quran/quranApi';
import { useReaderSettings } from '../src/core/quran/readerSettings';
import type { AyahRange, ContentSource, SurahList } from '../src/core/quran/types';
import { usePreferences } from '../src/core/state/preferences';
import { openSignedIn, resetApp } from '../test-utils/appHarness';
import { makeMe } from '../test-utils/fixtures';

jest.mock('../src/core/auth/secureStorage', () => require('../test-utils/memorySecureStorage'));
jest.mock('../src/core/api/account', () => require('../test-utils/accountApiMock'));
jest.mock('../src/core/api/health', () => ({ getApiHealth: jest.fn() }));
jest.mock('../src/core/quran/quranApi', () => ({
  quranApi: {
    getSources: jest.fn(),
    getSurahs: jest.fn(),
    getSurah: jest.fn(),
    getBookmarks: jest.fn(),
    addBookmark: jest.fn(),
    removeBookmark: jest.fn(),
    recordSession: jest.fn(),
    getLatestSession: jest.fn(),
  },
}));

/**
 * PLACEHOLDER content only: these tests never contain real Quran text or
 * translations (CONTENT_GOVERNANCE rule 4). "نص اختباري" means "test text".
 */
const api = jest.mocked(quranApi);

function source(overrides: Partial<ContentSource> = {}): ContentSource {
  return {
    contentVersionId: 'text-v1',
    contentType: 'QuranText',
    sourceKey: 'tanzil.quran-uthmani',
    name: 'Tanzil Quran Text (Uthmani)',
    provider: 'Tanzil Project',
    edition: 'Uthmani',
    version: '1.1',
    language: 'ar',
    license: 'CC BY 3.0, verbatim only',
    licenseUrl: 'https://tanzil.net/docs/Text_License',
    attribution: 'Quran text: Tanzil Project (tanzil.net), Uthmani v1.1',
    sourceUrl: 'https://tanzil.net/',
    updatesUrl: 'http://tanzil.net/updates/',
    notice: 'PLACEHOLDER NOTICE — DO NOT REMOVE',
    isFixture: false,
    importedAtUtc: '2026-12-04T00:00:00Z',
    ...overrides,
  };
}

const EN = source({ contentVersionId: 'en-v', contentType: 'QuranTranslation', sourceKey: 'quranenc.english_saheeh', language: 'en', attribution: 'English translation attribution (test)' });
const BN = source({ contentVersionId: 'bn-v', contentType: 'QuranTranslation', sourceKey: 'quranenc.bengali_rwwad', language: 'bn', attribution: 'Bangla translation attribution (test)' });

const SURAH = { number: 2, arabicName: 'سورة اختبار', transliteratedName: 'Test-Surah', englishName: 'The Test', ayahCount: 3, revelationType: 'Medinan' as const, revelationOrder: 87 };

const LIST: SurahList = {
  text: source(),
  surahs: [
    { number: 1, arabicName: 'اختبار', transliteratedName: 'Test-One', englishName: 'First Test', ayahCount: 2, revelationType: 'Meccan', revelationOrder: 5 },
    SURAH,
  ],
};

function range(languages: string[], text = source()): AyahRange {
  const blocks = [EN, BN].filter((b) => languages.includes(b.language));
  return {
    surah: SURAH,
    text,
    ayahs: [1, 2, 3].map((n) => ({ surah: 2, ayah: n, reference: `2:${n}`, text: `نص اختباري ${n}`, bismillah: n === 1 ? 'سطر اختباري' : null })),
    translations: blocks.map((b) => ({
      source: b,
      items: [1, 2, 3].map((n) => ({ surah: 2, ayah: n, text: `${b.language} placeholder ${n}`, footnotes: n === 1 ? `${b.language} note` : null })),
    })),
  };
}

beforeEach(async () => {
  await resetApp();
  useReaderSettings.setState({ quranFontSize: 30, translationFontSize: 16, translationLanguages: null, lastPosition: null });
  api.getSources.mockResolvedValue({ text: source(), translations: [BN, EN], tafsir: [] });
  api.getSurahs.mockResolvedValue(LIST);
  api.getSurah.mockImplementation(async (_n, languages) => range(languages));
  api.getBookmarks.mockResolvedValue([]);
  api.addBookmark.mockResolvedValue({ id: 'b1', surah: 2, ayah: 2, reference: '2:2', note: null, createdAtUtc: '2026-12-04T00:00:00Z' });
  api.removeBookmark.mockResolvedValue(undefined);
  api.recordSession.mockResolvedValue({} as never);
  api.getLatestSession.mockResolvedValue(null);
});

describe('surah list', () => {
  it('lists surahs with names, ayah counts and the text attribution', async () => {
    await openSignedIn('/quran');

    expect(await screen.findByTestId('surah-2')).toBeOnTheScreen();
    expect(screen.getByText('The Test · Medinan · 3 ayahs')).toBeOnTheScreen();
    expect(screen.getByTestId('quran-text-attribution')).toHaveTextContent(/Tanzil Project/);
    expect(screen.queryByTestId('fixture-banner')).toBeNull();
  });

  it('labels test fixtures clearly', async () => {
    api.getSurahs.mockResolvedValue({ ...LIST, text: source({ isFixture: true }) });
    await openSignedIn('/quran');

    expect(await screen.findByTestId('fixture-banner')).toHaveTextContent('TEST CONTENT — NOT FOR RELIGIOUS USE');
  });

  it('offers to continue from the last reading position', async () => {
    api.getLatestSession.mockResolvedValue({
      id: 's', localDate: '2026-12-04', startSurah: 2, startAyah: 1, endSurah: 2, endAyah: 3, durationSeconds: 60,
      startedAtUtc: '', lastActivityAtUtc: '', kind: 'AppRecordedReading',
    });
    await openSignedIn('/quran');

    expect(await screen.findByTestId('continue-reading')).toHaveTextContent(/2. Test-Surah · ayah 3/);
  });
});

describe('reader', () => {
  it('shows verbatim Arabic in the Quran font, right-to-left, with numbering and the bismillah line', async () => {
    await openSignedIn('/read/2');

    const ayah = await screen.findByTestId('ayah-2:2-text');
    const style = StyleSheet.flatten(ayah.props.style);
    expect(ayah).toHaveTextContent('نص اختباري 2');
    expect(style.fontFamily).toBe('AmiriQuran_400Regular');
    expect(style.writingDirection).toBe('rtl');
    expect(screen.getByTestId('ayah-2:2-number')).toHaveTextContent('2:2');
    expect(screen.getByTestId('bismillah-2')).toHaveTextContent('سطر اختباري');
  });

  it('shows the translation for the UI language with its attribution and notes', async () => {
    await openSignedIn('/read/2');

    expect(await screen.findByTestId('translation-en-2:1')).toHaveTextContent('en placeholder 1');
    expect(screen.queryByTestId('translation-bn-2:1')).toBeNull();
    expect(screen.getByTestId('reader-attribution-en')).toHaveTextContent('English translation attribution (test)');
    expect(api.getSurah).toHaveBeenCalledWith(2, ['en']);

    await fireEvent.press(screen.getByTestId('translation-en-2:1-notes-toggle'));
    expect(screen.getByTestId('translation-en-2:1-notes')).toHaveTextContent('en note');
  });

  it('defaults to the Bangla translation for a Bangla UI', async () => {
    usePreferences.getState().setLanguage('bn');
    await openSignedIn('/read/2', makeMe({ preferences: { language: 'bn' } }));

    expect(await screen.findByTestId('translation-bn-2:1')).toHaveTextContent('bn placeholder 1');
  });

  it('lets the reader add a translation, choose Arabic only, and change font sizes (remembered)', async () => {
    await openSignedIn('/read/2');
    await fireEvent.press(await screen.findByTestId('reader-settings-toggle'));

    await fireEvent.press(screen.getByTestId('translation-toggle-bn'));
    expect(await screen.findByTestId('translation-bn-2:1')).toBeOnTheScreen();
    expect(screen.getByTestId('translation-en-2:1')).toBeOnTheScreen();

    await fireEvent.press(screen.getByTestId('translation-toggle-none'));
    await waitFor(() => expect(screen.queryByTestId('translation-en-2:1')).toBeNull());

    await fireEvent.press(screen.getByTestId('quran-font-increase'));
    expect(StyleSheet.flatten(screen.getByTestId('ayah-2:1-text').props.style).fontSize).toBe(33);
    await waitFor(async () => {
      const stored = JSON.parse((await AsyncStorage.getItem('dc.quranReader')) ?? '{}');
      expect(stored.state).toMatchObject({ quranFontSize: 33, translationLanguages: [] });
    });
  });

  it('bookmarks and un-bookmarks an ayah', async () => {
    await openSignedIn('/read/2');
    api.getBookmarks.mockResolvedValue([{ id: 'b1', surah: 2, ayah: 2, reference: '2:2', note: null, createdAtUtc: '' }]);

    await fireEvent.press(await screen.findByTestId('bookmark-2:2'));
    expect(api.addBookmark).toHaveBeenCalledWith(2, 2);
    await waitFor(() => expect(screen.getByTestId('bookmark-2:2')).toBeSelected());

    api.getBookmarks.mockResolvedValue([]);
    await fireEvent.press(screen.getByTestId('bookmark-2:2'));
    expect(api.removeBookmark).toHaveBeenCalledWith('b1');
    await waitFor(() => expect(screen.getByTestId('bookmark-2:2')).not.toBeSelected());
  });

  it('works offline from the saved copy and marks the surah as downloaded', async () => {
    await openSignedIn('/quran');
    await screen.findByTestId('surah-2');
    await openSignedIn('/read/2');
    await screen.findByTestId('ayah-2:1-text');
    expect(screen.queryByTestId('reader-offline')).toBeNull();

    // Go offline and reopen: the saved copy is used and labelled.
    api.getSurah.mockRejectedValue(new ApiError('Network unavailable', 'network'));
    await openSignedIn('/read/2');
    expect(await screen.findByTestId('reader-offline')).toBeOnTheScreen();
    expect(screen.getByTestId('ayah-2:3-text')).toHaveTextContent('نص اختباري 3');

    api.getSurahs.mockRejectedValue(new ApiError('Network unavailable', 'network'));
    await openSignedIn('/quran');
    expect(await screen.findByTestId('surah-2-saved')).toBeOnTheScreen();
  });

  it('shows an error (not stale or invented text) when offline with no saved copy', async () => {
    api.getSurah.mockRejectedValue(new ApiError('Network unavailable', 'network'));
    await openSignedIn('/read/2');

    expect(await screen.findByTestId('error-state', undefined, { timeout: 5000 })).toBeOnTheScreen();
    expect(screen.queryByTestId('ayah-2:1-text')).toBeNull();
  });

  it('records the reading session as soon as the reader opens (survives a killed app)', async () => {
    await openSignedIn('/read/2?ayah=3');
    await screen.findByTestId('ayah-2:1-text');

    await waitFor(() => expect(api.recordSession).toHaveBeenCalledWith(expect.objectContaining({ startSurah: 2, startAyah: 3, durationSeconds: 0 })));
  });

  it('records the reading session (app-recorded, idempotent id) when the reader closes', async () => {
    await openSignedIn('/read/2');
    await screen.findByTestId('ayah-2:1-text');
    expect(screen.getByTestId('reading-note')).toHaveTextContent(/does not measure how attentively/);

    await act(async () => {
      screen.unmount();
    });

    await waitFor(() => expect(api.recordSession).toHaveBeenCalled());
    const ids = new Set(api.recordSession.mock.calls.map((c) => c[0].id));
    expect(ids.size).toBe(1); // every update of one reading uses the same id (idempotent)
    const sent = api.recordSession.mock.calls.at(-1)![0];
    expect(sent).toMatchObject({ startSurah: 2, endSurah: 2 });
    expect(sent.id).toMatch(/^[0-9a-f-]{36}$/);
    expect(useReaderSettings.getState().lastPosition?.surah).toBe(2);
  });
});

describe('bookmarks and sources screens', () => {
  it('lists bookmarks and removes one', async () => {
    api.getBookmarks.mockResolvedValue([{ id: 'b1', surah: 2, ayah: 3, reference: '2:3', note: 'Revise', createdAtUtc: '' }]);
    await openSignedIn('/read/bookmarks');

    expect(await screen.findByTestId('bookmark-row-2:3')).toHaveTextContent(/Test-Surah 2:3/);
    await fireEvent.press(screen.getByTestId('bookmark-remove-2:3'));
    expect(api.removeBookmark).toHaveBeenCalledWith('b1');
  });

  it('shows every source with licence, version and the publisher notice unchanged', async () => {
    await openSignedIn('/read/sources');

    expect(await screen.findByTestId('source-tanzil.quran-uthmani')).toHaveTextContent(/CC BY 3.0, verbatim only/);
    expect(screen.getByTestId('notice-tanzil.quran-uthmani')).toHaveTextContent('PLACEHOLDER NOTICE — DO NOT REMOVE');
    expect(screen.getByTestId('source-quranenc.bengali_rwwad')).toBeOnTheScreen();
    expect(screen.getByTestId('no-tafsir')).toBeOnTheScreen();
  });
});
