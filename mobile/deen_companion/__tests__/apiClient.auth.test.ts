import { AxiosError, type AxiosAdapter, type InternalAxiosRequestConfig } from 'axios';

import { ApiError, createApiClient, type AuthHandler } from '../src/core/api/client';

type Responder = (config: InternalAxiosRequestConfig) => { status: number; data?: unknown };

/** Fake transport: lets each test decide the response per request. */
function adapterFrom(respond: Responder): AxiosAdapter {
  return async (config) => {
    const { status, data = {} } = respond(config);
    const response = { status, statusText: String(status), headers: {}, config, data };
    if (status >= 400) {
      throw new AxiosError(`HTTP ${status}`, AxiosError.ERR_BAD_REQUEST, config, null, response);
    }
    return response;
  };
}

function setup(respond: Responder, handler: Partial<AuthHandler> = {}) {
  let token: string | null = 'old-token';
  const auth: AuthHandler = {
    getAccessToken: () => token,
    refreshAccessToken: jest.fn(async () => {
      token = 'new-token';
      return token;
    }),
    ...handler,
  };
  const client = createApiClient('http://api.test', () => auth);
  client.defaults.adapter = adapterFrom(respond);
  return { client, auth };
}

const authHeader = (config: InternalAxiosRequestConfig) => config.headers.get('Authorization');

describe('API client authentication', () => {
  it('attaches the bearer token to API requests', async () => {
    const seen: unknown[] = [];
    const { client } = setup((config) => {
      seen.push(authHeader(config));
      return { status: 200 };
    });

    await client.get('/users/me');

    expect(seen).toEqual(['Bearer old-token']);
  });

  it('refreshes once on 401 and retries with the new token', async () => {
    const seen: unknown[] = [];
    const { client, auth } = setup((config) => {
      seen.push(authHeader(config));
      return authHeader(config) === 'Bearer new-token' ? { status: 200, data: { ok: true } } : { status: 401 };
    });

    const response = await client.get('/users/me');

    expect(response.data).toEqual({ ok: true });
    expect(auth.refreshAccessToken).toHaveBeenCalledTimes(1);
    expect(seen).toEqual(['Bearer old-token', 'Bearer new-token']);
  });

  it('does not loop when the retried request is still unauthorised', async () => {
    const { client, auth } = setup(() => ({ status: 401 }));

    await expect(client.get('/users/me')).rejects.toMatchObject({ kind: 'http', status: 401 });
    expect(auth.refreshAccessToken).toHaveBeenCalledTimes(1);
  });

  it('gives up with an ApiError when the session cannot be refreshed', async () => {
    const { client } = setup(() => ({ status: 401 }), { refreshAccessToken: jest.fn(async () => null) });

    const error = await client.get('/users/me').catch((e: unknown) => e);

    expect(error).toBeInstanceOf(ApiError);
    expect(error).toMatchObject({ status: 401 });
  });

  it('never sends the access token to, or refreshes for, auth endpoints', async () => {
    const seen: unknown[] = [];
    const { client, auth } = setup((config) => {
      seen.push(authHeader(config));
      return { status: 401 };
    });

    await expect(client.post('/auth/login', {})).rejects.toMatchObject({ status: 401 });
    expect(seen).toEqual([undefined]);
    expect(auth.refreshAccessToken).not.toHaveBeenCalled();
  });
});

describe('content language', () => {
  it('sends the current UI language as Accept-Language', async () => {
    const { i18n } = jest.requireActual<typeof import('../src/core/i18n')>('../src/core/i18n');
    await i18n.changeLanguage('ar');
    const seen: unknown[] = [];
    const { client } = setup((config) => {
      seen.push(config.headers.get('Accept-Language'));
      return { status: 200 };
    });

    await client.get('/tasks/today');
    await i18n.changeLanguage('en');

    expect(seen).toEqual(['ar']);
  });
});
