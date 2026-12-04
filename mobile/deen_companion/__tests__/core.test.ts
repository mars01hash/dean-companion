import { AxiosError, AxiosHeaders } from 'axios';

import { ApiError, createApiClient, toApiError } from '../src/core/api/client';
import { resources } from '../src/core/i18n';
import { directionFor } from '../src/core/i18n/direction';
import { isRtlLanguage, pickDeviceLanguage } from '../src/core/i18n/languages';
import { darkTheme, lightTheme } from '../src/core/theme/theme';
import { resolveTheme } from '../src/core/theme/useAppTheme';

describe('languages', () => {
  it('only Arabic is right-to-left', () => {
    expect(isRtlLanguage('ar')).toBe(true);
    expect(isRtlLanguage('bn')).toBe(false);
    expect(isRtlLanguage('en')).toBe(false);
    expect(directionFor('ar')).toBe('rtl');
  });

  it('picks the first supported device language, falling back to English', () => {
    expect(pickDeviceLanguage(['fr', 'bn', 'en'])).toBe('bn');
    expect(pickDeviceLanguage(['ar'])).toBe('ar');
    expect(pickDeviceLanguage(['fr', null])).toBe('en');
    expect(pickDeviceLanguage([])).toBe('en');
  });

  it('every locale defines exactly the same translation keys', () => {
    const keys = (obj: object, prefix = ''): string[] =>
      Object.entries(obj).flatMap(([k, v]) =>
        typeof v === 'object' && v !== null ? keys(v, `${prefix}${k}.`) : [`${prefix}${k}`],
      );
    const en = keys(resources.en.translation).sort();
    expect(keys(resources.bn.translation).sort()).toEqual(en);
    expect(keys(resources.ar.translation).sort()).toEqual(en);
  });
});

describe('theme', () => {
  it('follows the system scheme only in system mode', () => {
    expect(resolveTheme('system', 'dark')).toBe(darkTheme);
    expect(resolveTheme('system', 'light')).toBe(lightTheme);
    expect(resolveTheme('system', null)).toBe(lightTheme);
    expect(resolveTheme('light', 'dark')).toBe(lightTheme);
    expect(resolveTheme('dark', 'light')).toBe(darkTheme);
  });
});

describe('api client', () => {
  it('targets the versioned API path without duplicate slashes', () => {
    const client = createApiClient('http://10.0.2.2:5080/');
    expect(client.defaults.baseURL).toBe('http://10.0.2.2:5080/api/v1');
  });

  it('normalises errors', () => {
    const config = { headers: new AxiosHeaders() };
    const httpError = new AxiosError('bad', 'ERR_BAD_RESPONSE', config, null, {
      status: 503,
      statusText: '',
      headers: {},
      config,
      data: null,
    });
    expect(toApiError(httpError)).toMatchObject({ kind: 'http', status: 503 });
    expect(toApiError(new AxiosError('down', 'ERR_NETWORK'))).toMatchObject({ kind: 'network' });
    expect(toApiError(new AxiosError('slow', AxiosError.ECONNABORTED))).toMatchObject({ kind: 'timeout' });
    expect(toApiError('boom')).toBeInstanceOf(ApiError);
  });
});
