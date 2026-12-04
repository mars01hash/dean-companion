import AsyncStorage from '@react-native-async-storage/async-storage';
import { renderRouter } from 'expo-router/testing-library';

import { getApiHealth } from '../src/core/api/health';
import { __resetSessionForTests } from '../src/core/auth/session';
import { usePreferences } from '../src/core/state/preferences';
import { accountApi } from './accountApiMock';
import { makeAuth, makeMe } from './fixtures';
import * as storage from './memorySecureStorage';

/**
 * Shared set-up for screen/route tests. Each test file must declare these mocks
 * itself (jest.mock is hoisted per file):
 *   jest.mock('../src/core/auth/secureStorage', () => require('../test-utils/memorySecureStorage'));
 *   jest.mock('../src/core/api/account', () => require('../test-utils/accountApiMock'));
 *   jest.mock('../src/core/api/health', () => ({ getApiHealth: jest.fn() }));
 */
export const api = accountApi;

export async function resetApp(options: { languageChosen?: boolean } = {}) {
  jest.clearAllMocks();
  __resetSessionForTests();
  storage.__setStoredRefreshToken(null);
  await AsyncStorage.clear();
  usePreferences.setState({ language: 'en', themeMode: 'light', languageChosen: options.languageChosen ?? true });
  usePreferences.getState().setLanguage('en');
  jest.mocked(getApiHealth).mockResolvedValue({
    status: 'Healthy',
    service: 'DeenCompanion.API',
    version: '1.0.0.0',
    timestampUtc: '2026-12-04T00:00:00Z',
    checks: [],
  });
  api.updatePreferences.mockImplementation(async (body) => makeMe({ preferences: body }));
}

/** Starts the app as a signed-in user restored from a stored session. */
export async function openSignedIn(initialUrl: string, me = makeMe()) {
  storage.__setStoredRefreshToken('refresh-stored');
  api.refresh.mockResolvedValue(makeAuth('s'));
  api.getMe.mockResolvedValue(me);
  await renderRouter('./src/app', { initialUrl });
}

export async function openSignedOut(initialUrl = '/') {
  await renderRouter('./src/app', { initialUrl });
}
