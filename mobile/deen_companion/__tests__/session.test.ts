import { AxiosError, type AxiosAdapter } from 'axios';

import { accountApi } from '../src/core/api/account';
import { ApiError, apiClient } from '../src/core/api/client';
import { __resetSessionForTests, sessionConfig, useSession } from '../src/core/auth/session';
import { usePreferences } from '../src/core/state/preferences';
import { makeAuth, makeMe } from '../test-utils/fixtures';
import * as storage from '../test-utils/memorySecureStorage';

jest.mock('../src/core/auth/secureStorage', () => require('../test-utils/memorySecureStorage'));
jest.mock('../src/core/api/account', () => ({
  accountApi: {
    register: jest.fn(),
    login: jest.fn(),
    refresh: jest.fn(),
    logout: jest.fn(),
    getMe: jest.fn(),
    updateProfile: jest.fn(),
    updatePreferences: jest.fn(),
  },
}));

const api = jest.mocked(accountApi);

beforeEach(() => {
  jest.clearAllMocks();
  __resetSessionForTests();
  sessionConfig.restoreRetryDelaysMs = [0, 0];
  storage.__setStoredRefreshToken(null);
  usePreferences.getState().setLanguage('en');
  usePreferences.getState().setThemeMode('system');
});

describe('session', () => {
  it('signIn stores the refresh token, loads the user and applies server preferences', async () => {
    api.login.mockResolvedValue(makeAuth('a'));
    api.getMe.mockResolvedValue(makeMe({ preferences: { language: 'ar', themeMode: 'Dark' } }));

    await useSession.getState().signIn(' amina@example.test ', 'correct-horse-battery');

    expect(api.login).toHaveBeenCalledWith({
      email: 'amina@example.test',
      password: 'correct-horse-battery',
      device: { installId: 'test-install-id', platform: expect.any(String) },
    });
    expect(storage.__getStoredRefreshToken()).toBe('refresh-a');
    expect(useSession.getState().status).toBe('signedIn');
    expect(usePreferences.getState().language).toBe('ar');
    expect(usePreferences.getState().themeMode).toBe('dark');
  });

  it('signUp sends the currently selected language', async () => {
    usePreferences.getState().setLanguage('bn');
    api.register.mockResolvedValue(makeAuth('r'));
    api.getMe.mockResolvedValue(makeMe({ displayName: null, preferences: { language: 'bn' } }));

    await useSession.getState().signUp({ email: 'a@example.test', password: 'correct-horse-battery', displayName: ' ' });

    expect(api.register).toHaveBeenCalledWith(expect.objectContaining({ language: 'bn', displayName: null }));
    expect(useSession.getState().status).toBe('signedIn');
  });

  it('bootstrap without a stored token is signed out without calling the server', async () => {
    await useSession.getState().bootstrap();

    expect(useSession.getState().status).toBe('signedOut');
    expect(api.refresh).not.toHaveBeenCalled();
  });

  it('bootstrap restores the session from the stored refresh token and rotates it', async () => {
    storage.__setStoredRefreshToken('refresh-old');
    api.refresh.mockResolvedValue(makeAuth('new'));
    api.getMe.mockResolvedValue(makeMe());

    await useSession.getState().bootstrap();

    expect(api.refresh).toHaveBeenCalledWith('refresh-old');
    expect(storage.__getStoredRefreshToken()).toBe('refresh-new');
    expect(useSession.getState().status).toBe('signedIn');
  });

  it('a rejected refresh token signs out and clears storage', async () => {
    storage.__setStoredRefreshToken('refresh-revoked');
    api.refresh.mockRejectedValue(new ApiError('HTTP 401', 'http', 401));

    await useSession.getState().bootstrap();

    expect(useSession.getState().status).toBe('signedOut');
    expect(storage.__getStoredRefreshToken()).toBeNull();
  });

  it('a network failure during refresh keeps the stored token for a later retry', async () => {
    storage.__setStoredRefreshToken('refresh-kept');
    api.refresh.mockRejectedValue(new ApiError('Network unavailable', 'network'));

    await useSession.getState().bootstrap();

    expect(useSession.getState().status).toBe('signedOut');
    expect(storage.__getStoredRefreshToken()).toBe('refresh-kept');
  });

  it.each([
    ['rate limited (429)', new ApiError('HTTP 429', 'http', 429)],
    ['server error (503)', new ApiError('HTTP 503', 'http', 503)],
  ])('a temporary failure (%s) never ends the session: the token is kept', async (_label, error) => {
    storage.__setStoredRefreshToken('refresh-kept');
    api.refresh.mockRejectedValue(error);

    await useSession.getState().bootstrap();

    expect(storage.__getStoredRefreshToken()).toBe('refresh-kept');
    expect(api.refresh).toHaveBeenCalledTimes(1 + sessionConfig.restoreRetryDelaysMs.length);
  });

  it('start-up restore retries after a temporary failure and then signs in', async () => {
    storage.__setStoredRefreshToken('refresh-old');
    api.refresh.mockRejectedValueOnce(new ApiError('HTTP 429', 'http', 429)).mockResolvedValue(makeAuth('new'));
    api.getMe.mockResolvedValue(makeMe());

    await useSession.getState().bootstrap();

    expect(useSession.getState().status).toBe('signedIn');
    expect(storage.__getStoredRefreshToken()).toBe('refresh-new');
  });

  it('a rejected token is not retried', async () => {
    storage.__setStoredRefreshToken('refresh-revoked');
    api.refresh.mockRejectedValue(new ApiError('HTTP 401', 'http', 401));

    await useSession.getState().bootstrap();

    expect(api.refresh).toHaveBeenCalledTimes(1);
  });

  it('signOut revokes on the server and always clears the local session', async () => {
    api.login.mockResolvedValue(makeAuth('a'));
    api.getMe.mockResolvedValue(makeMe());
    await useSession.getState().signIn('amina@example.test', 'correct-horse-battery');
    api.logout.mockRejectedValue(new ApiError('Network unavailable', 'network'));

    await useSession.getState().signOut();

    expect(api.logout).toHaveBeenCalledWith('access-a');
    expect(useSession.getState().status).toBe('signedOut');
    expect(storage.__getStoredRefreshToken()).toBeNull();
  });

  it('savePreferences merges changes into the full server preferences', async () => {
    api.login.mockResolvedValue(makeAuth('a'));
    api.getMe.mockResolvedValue(makeMe());
    await useSession.getState().signIn('amina@example.test', 'correct-horse-battery');
    api.updatePreferences.mockResolvedValue(makeMe({ preferences: { language: 'bn' } }));

    await useSession.getState().savePreferences({ language: 'bn' });

    expect(usePreferences.getState().language).toBe('bn');
    expect(api.updatePreferences).toHaveBeenCalledWith({
      language: 'bn',
      themeMode: 'System',
      timeZoneId: 'Asia/Dhaka',
      location: { name: 'Dhaka, Bangladesh', latitude: 23.8103, longitude: 90.4125, source: 'Default' },
      dailyTaskLimit: 3,
      preferredTaskDurationMinutes: 5,
      notificationsEnabled: false,
      quietHoursStart: null,
      quietHoursEnd: null,
    });
    expect(useSession.getState().me?.preferences.language).toBe('bn');
  });

  it('concurrent 401 responses share a single refresh', async () => {
    api.login.mockResolvedValue(makeAuth('a'));
    api.getMe.mockResolvedValue(makeMe());
    await useSession.getState().signIn('amina@example.test', 'correct-horse-battery');
    api.refresh.mockImplementation(async () => {
      await new Promise((resolve) => setTimeout(resolve, 10));
      return makeAuth('b');
    });

    const adapter: AxiosAdapter = async (config) => {
      const ok = config.headers.get('Authorization') === 'Bearer access-b';
      const response = { status: ok ? 200 : 401, statusText: '', headers: {}, config, data: { ok } };
      if (!ok) throw new AxiosError('HTTP 401', AxiosError.ERR_BAD_REQUEST, config, null, response);
      return response;
    };
    const original = apiClient.defaults.adapter;
    apiClient.defaults.adapter = adapter;
    try {
      const results = await Promise.all([apiClient.get('/a'), apiClient.get('/b'), apiClient.get('/c')]);
      expect(results.map((r) => r.data)).toEqual([{ ok: true }, { ok: true }, { ok: true }]);
      expect(api.refresh).toHaveBeenCalledTimes(1);
    } finally {
      apiClient.defaults.adapter = original;
    }
  });
});
