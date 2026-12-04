/**
 * Runtime configuration. Only EXPO_PUBLIC_* variables are available in the app,
 * and they are inlined at build time, so they must never contain secrets.
 * Note: process.env.EXPO_PUBLIC_* must be accessed with static dot notation.
 */
const DEFAULT_API_BASE_URL = 'http://localhost:5080';

export const appConfig = {
  apiBaseUrl: process.env.EXPO_PUBLIC_API_BASE_URL ?? DEFAULT_API_BASE_URL,
  apiVersionPath: '/api/v1',
  requestTimeoutMs: 10_000,
} as const;
