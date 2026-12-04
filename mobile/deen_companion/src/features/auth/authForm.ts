import { ApiError } from '../../core/api/client';

export const PASSWORD_MIN_LENGTH = 10; // matches the backend Identity policy (D-027)

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

export function isValidEmail(email: string): boolean {
  return EMAIL_PATTERN.test(email.trim());
}

/** Maps an API failure to a translation key. Messages never reveal whether an account exists on login. */
export function authErrorKey(error: unknown): string {
  if (error instanceof ApiError) {
    if (error.kind === 'network' || error.kind === 'timeout') return 'auth.errors.offline';
    switch (error.status) {
      case 400:
        return 'auth.errors.invalidInput';
      case 401:
        return 'auth.errors.invalidCredentials';
      case 409:
        return 'auth.errors.emailTaken';
      case 429:
        return 'auth.errors.tooMany';
    }
  }
  return 'auth.errors.unknown';
}
