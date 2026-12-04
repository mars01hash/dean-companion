import * as Crypto from 'expo-crypto';
import * as SecureStore from 'expo-secure-store';
import { Platform } from 'react-native';

/**
 * Storage for the refresh token and the app-install id.
 *
 * - Android / iOS: expo-secure-store (Keystore / Keychain).
 * - Web (development preview only, D-028): sessionStorage for the refresh token
 *   (cleared when the tab closes) and localStorage for the install id.
 *   A production web build would need an httpOnly cookie flow instead.
 *
 * The access token is never persisted; it lives in memory only.
 */
const REFRESH_TOKEN_KEY = 'dc.refreshToken';
const INSTALL_ID_KEY = 'dc.installId';

const isWeb = Platform.OS === 'web';

function webStorage(kind: 'session' | 'local'): Storage | null {
  try {
    return kind === 'session' ? globalThis.sessionStorage : globalThis.localStorage;
  } catch {
    return null;
  }
}

export async function getRefreshToken(): Promise<string | null> {
  if (isWeb) return webStorage('session')?.getItem(REFRESH_TOKEN_KEY) ?? null;
  return SecureStore.getItemAsync(REFRESH_TOKEN_KEY);
}

export async function setRefreshToken(token: string): Promise<void> {
  if (isWeb) {
    webStorage('session')?.setItem(REFRESH_TOKEN_KEY, token);
    return;
  }
  await SecureStore.setItemAsync(REFRESH_TOKEN_KEY, token, {
    keychainAccessible: SecureStore.AFTER_FIRST_UNLOCK_THIS_DEVICE_ONLY,
  });
}

export async function clearRefreshToken(): Promise<void> {
  if (isWeb) {
    webStorage('session')?.removeItem(REFRESH_TOKEN_KEY);
    return;
  }
  await SecureStore.deleteItemAsync(REFRESH_TOKEN_KEY);
}

/** Random per-installation id (not a hardware identifier). Created on first use. */
export async function getInstallId(): Promise<string> {
  const existing = isWeb
    ? (webStorage('local')?.getItem(INSTALL_ID_KEY) ?? null)
    : await SecureStore.getItemAsync(INSTALL_ID_KEY);
  if (existing) return existing;

  const id = Crypto.randomUUID();
  if (isWeb) webStorage('local')?.setItem(INSTALL_ID_KEY, id);
  else await SecureStore.setItemAsync(INSTALL_ID_KEY, id);
  return id;
}
