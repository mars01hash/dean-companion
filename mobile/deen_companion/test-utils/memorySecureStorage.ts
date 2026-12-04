/** In-memory replacement for src/core/auth/secureStorage used by tests. */
let refreshToken: string | null = null;

export const getRefreshToken = jest.fn(async () => refreshToken);
export const setRefreshToken = jest.fn(async (token: string) => {
  refreshToken = token;
});
export const clearRefreshToken = jest.fn(async () => {
  refreshToken = null;
});
export const getInstallId = jest.fn(async () => 'test-install-id');

export function __setStoredRefreshToken(token: string | null) {
  refreshToken = token;
}

export function __getStoredRefreshToken() {
  return refreshToken;
}
