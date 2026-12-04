import type { AuthResponse, MeResponse, PreferencesDto, ProfileDto } from '../src/core/api/types';

export function makeAuth(suffix = '1'): AuthResponse {
  return {
    accessToken: `access-${suffix}`,
    accessTokenExpiresAtUtc: '2026-12-04T12:15:00Z',
    refreshToken: `refresh-${suffix}`,
    refreshTokenExpiresAtUtc: '2027-01-03T12:00:00Z',
    tokenType: 'Bearer',
    userId: 'user-1',
  };
}

export const DHAKA = { name: 'Dhaka, Bangladesh', latitude: 23.8103, longitude: 90.4125, source: 'Default' as const };

/** A signed-in user. By default onboarding is complete; pass `onboarded: false` for a new user. */
export function makeMe(
  overrides: {
    displayName?: string | null;
    onboarded?: boolean;
    profile?: Partial<ProfileDto>;
    preferences?: Partial<PreferencesDto>;
  } = {},
): MeResponse {
  return {
    userId: 'user-1',
    email: 'amina@example.test',
    profile: {
      displayName: overrides.displayName === undefined ? 'Amina' : overrides.displayName,
      learningLevel: null,
      onboardingCompletedAtUtc: overrides.onboarded === false ? null : '2026-12-04T12:00:00Z',
      updatedAtUtc: '2026-12-04T12:00:00Z',
      ...overrides.profile,
    },
    preferences: {
      language: 'en',
      themeMode: 'System',
      timeZoneId: 'Asia/Dhaka',
      location: DHAKA,
      dailyTaskLimit: 3,
      preferredTaskDurationMinutes: 5,
      notificationsEnabled: false,
      quietHoursStart: null,
      quietHoursEnd: null,
      updatedAtUtc: '2026-12-04T12:00:00Z',
      ...overrides.preferences,
    },
  };
}
