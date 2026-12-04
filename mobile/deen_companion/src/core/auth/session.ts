import { Platform } from 'react-native';
import { create } from 'zustand';

import { accountApi } from '../api/account';
import { ApiError, setAuthHandler } from '../api/client';
import type {
  AuthResponse,
  CompleteOnboardingRequest,
  DevicePlatform,
  MeResponse,
  ThemeModeDto,
  UpdatePreferencesRequest,
  UpdateProfileRequest,
} from '../api/types';
import { isSupportedLanguage, type AppLanguage } from '../i18n/languages';
import { usePreferences, type ThemeMode } from '../state/preferences';
import { clearRefreshToken, getInstallId, getRefreshToken, setRefreshToken } from './secureStorage';

export type SessionStatus = 'initializing' | 'signedOut' | 'signedIn';

interface SessionState {
  status: SessionStatus;
  me: MeResponse | null;
  /** Restores a session from the stored refresh token (app start). */
  bootstrap: () => Promise<void>;
  signIn: (email: string, password: string) => Promise<void>;
  signUp: (input: { email: string; password: string; displayName?: string }) => Promise<void>;
  signOut: () => Promise<void>;
  updateProfile: (body: UpdateProfileRequest) => Promise<void>;
  /** Saves all onboarding answers at once and marks onboarding complete. */
  completeOnboarding: (body: CompleteOnboardingRequest) => Promise<void>;
  /** Merges changes into the server preferences (when signed in) and the local UI state. */
  savePreferences: (changes: Partial<UpdatePreferencesRequest>) => Promise<void>;
}

// The access token is held in memory only — never persisted.
let accessToken: string | null = null;
let refreshInFlight: Promise<string | null> | null = null;
/** True when the last refresh failed for a temporary reason (offline, rate limit, server error). */
let lastRefreshTransient = false;

/** Start-up restore retries after a temporary failure (overridable in tests). */
export const sessionConfig = { restoreRetryDelaysMs: [1000, 3000] };

/**
 * Only the server explicitly rejecting the refresh token ends the session.
 * Rate limiting (429), server errors (5xx) and network problems are temporary:
 * the stored token is kept so the session survives them.
 */
const isTokenRejected = (error: unknown) =>
  error instanceof ApiError && error.kind === 'http' && (error.status === 400 || error.status === 401 || error.status === 403);

const wait = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms));

const devicePlatform = (): DevicePlatform =>
  Platform.OS === 'android' ? 'Android' : Platform.OS === 'ios' ? 'Ios' : 'Web';

const themeFromDto = (mode: ThemeModeDto): ThemeMode =>
  mode === 'Dark' ? 'dark' : mode === 'Light' ? 'light' : 'system';

export const themeToDto = (mode: ThemeMode): ThemeModeDto =>
  mode === 'dark' ? 'Dark' : mode === 'light' ? 'Light' : 'System';

/** Server preferences are the source of truth once signed in. */
function applyServerPreferences(me: MeResponse) {
  const prefs = usePreferences.getState();
  if (isSupportedLanguage(me.preferences.language)) prefs.setLanguage(me.preferences.language as AppLanguage);
  prefs.setThemeMode(themeFromDto(me.preferences.themeMode));
}

async function acceptTokens(auth: AuthResponse) {
  accessToken = auth.accessToken;
  await setRefreshToken(auth.refreshToken);
}

async function clearLocalSession() {
  accessToken = null;
  await clearRefreshToken();
}

export const useSession = create<SessionState>((set, get) => {
  /** Single-flight refresh: concurrent 401s share one refresh request. */
  const refreshAccessToken = (): Promise<string | null> => {
    refreshInFlight ??= (async () => {
      lastRefreshTransient = false;
      try {
        const stored = await getRefreshToken();
        if (!stored) return null;
        const auth = await accountApi.refresh(stored);
        await acceptTokens(auth);
        return auth.accessToken;
      } catch (error) {
        if (isTokenRejected(error)) {
          await clearLocalSession();
          set({ status: 'signedOut', me: null });
        } else {
          lastRefreshTransient = true; // keep the stored token for a later retry
        }
        return null;
      } finally {
        refreshInFlight = null;
      }
    })();
    return refreshInFlight;
  };

  setAuthHandler({ getAccessToken: () => accessToken, refreshAccessToken });

  const completeSignIn = async (auth: AuthResponse) => {
    await acceptTokens(auth);
    const me = await accountApi.getMe();
    applyServerPreferences(me);
    set({ status: 'signedIn', me });
  };

  return {
    status: 'initializing',
    me: null,

    bootstrap: async () => {
      let token = await refreshAccessToken();
      for (const delay of sessionConfig.restoreRetryDelaysMs) {
        if (token || !lastRefreshTransient) break;
        await wait(delay);
        token = await refreshAccessToken();
      }
      if (!token) {
        set({ status: 'signedOut', me: null });
        return;
      }
      try {
        const me = await accountApi.getMe();
        applyServerPreferences(me);
        set({ status: 'signedIn', me });
      } catch {
        set({ status: 'signedOut', me: null });
      }
    },

    signIn: async (email, password) => {
      const auth = await accountApi.login({
        email: email.trim(),
        password,
        device: { installId: await getInstallId(), platform: devicePlatform() },
      });
      await completeSignIn(auth);
    },

    signUp: async ({ email, password, displayName }) => {
      const auth = await accountApi.register({
        email: email.trim(),
        password,
        displayName: displayName?.trim() || null,
        language: usePreferences.getState().language,
        device: { installId: await getInstallId(), platform: devicePlatform() },
      });
      await completeSignIn(auth);
    },

    signOut: async () => {
      const token = accessToken;
      try {
        if (token) await accountApi.logout(token);
      } catch {
        // Even if the server cannot be reached, the local session is cleared.
      } finally {
        await clearLocalSession();
        set({ status: 'signedOut', me: null });
      }
    },

    updateProfile: async (body) => {
      const me = await accountApi.updateProfile(body);
      set({ me });
    },

    completeOnboarding: async (body) => {
      const me = await accountApi.completeOnboarding(body);
      applyServerPreferences(me);
      set({ me });
    },

    savePreferences: async (changes) => {
      const prefs = usePreferences.getState();
      if (changes.language) prefs.setLanguage(changes.language);
      if (changes.themeMode) prefs.setThemeMode(themeFromDto(changes.themeMode));

      const { me, status } = get();
      if (status !== 'signedIn' || !me) return;

      const { updatedAtUtc: _ignored, ...current } = me.preferences;
      const updated = await accountApi.updatePreferences({ ...current, ...changes });
      set({ me: updated });
    },
  };
});

/** Test helper: resets module-level token state. */
export function __resetSessionForTests() {
  accessToken = null;
  refreshInFlight = null;
  useSession.setState({ status: 'initializing', me: null });
}
