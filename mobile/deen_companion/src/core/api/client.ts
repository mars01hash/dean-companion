import { AxiosError, create, type AxiosInstance, type InternalAxiosRequestConfig } from 'axios';

import { appConfig } from '../config';
import { i18n } from '../i18n';

/** Normalised error type for every API call, so UI code never touches axios internals. */
export class ApiError extends Error {
  constructor(
    message: string,
    readonly kind: 'network' | 'timeout' | 'http' | 'unknown',
    readonly status?: number,
    /** Parsed problem-details body for HTTP errors, if any. */
    readonly body?: unknown,
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) return error;
  if (error instanceof AxiosError) {
    if (error.code === AxiosError.ECONNABORTED || error.code === 'ETIMEDOUT') {
      return new ApiError('Request timed out', 'timeout');
    }
    if (error.response) {
      return new ApiError(`HTTP ${error.response.status}`, 'http', error.response.status, error.response.data);
    }
    return new ApiError('Network unavailable', 'network');
  }
  return new ApiError('Unexpected error', 'unknown');
}

/**
 * Connects the HTTP client to the session:
 * - getAccessToken: current in-memory access token (or null);
 * - refreshAccessToken: obtains a new access token (single-flight in the session store),
 *   returns null when the session can no longer be refreshed.
 */
export interface AuthHandler {
  getAccessToken: () => string | null;
  refreshAccessToken: () => Promise<string | null>;
}

type RetriableConfig = InternalAxiosRequestConfig & { _authRetried?: boolean };

/** Auth endpoints never trigger a refresh-and-retry (prevents loops). */
const isAuthEndpoint = (url: string | undefined) => !!url && url.replace(/^\/+/, '').startsWith('auth/');

/**
 * Creates the HTTP client for the versioned backend API.
 * Adds `Authorization: Bearer` when signed in and, on a 401, refreshes the
 * session once and retries the original request.
 */
export function createApiClient(
  baseUrl: string = appConfig.apiBaseUrl,
  getAuthHandler: () => AuthHandler | null = () => authHandler,
): AxiosInstance {
  const client = create({
    baseURL: `${baseUrl.replace(/\/+$/, '')}${appConfig.apiVersionPath}`,
    timeout: appConfig.requestTimeoutMs,
    headers: { Accept: 'application/json' },
  });

  client.interceptors.request.use((config) => {
    // Server content (e.g. task text) follows the language currently shown in the app.
    config.headers.set('Accept-Language', i18n.language);
    const token = getAuthHandler()?.getAccessToken();
    if (token && !isAuthEndpoint(config.url)) {
      config.headers.set('Authorization', `Bearer ${token}`);
    }
    return config;
  });

  client.interceptors.response.use(
    (response) => response,
    async (error: unknown) => {
      const handler = getAuthHandler();
      if (
        error instanceof AxiosError &&
        error.response?.status === 401 &&
        error.config &&
        handler &&
        !isAuthEndpoint(error.config.url) &&
        !(error.config as RetriableConfig)._authRetried
      ) {
        const config = error.config as RetriableConfig;
        config._authRetried = true;
        const newToken = await handler.refreshAccessToken();
        if (newToken) {
          config.headers.set('Authorization', `Bearer ${newToken}`);
          return client.request(config);
        }
      }
      return Promise.reject(toApiError(error));
    },
  );

  return client;
}

let authHandler: AuthHandler | null = null;

/** Registers the session's token functions with the shared API client. */
export function setAuthHandler(handler: AuthHandler | null): void {
  authHandler = handler;
}

export const apiClient = createApiClient();
