import { fireEvent, screen, waitFor } from 'expo-router/testing-library';

import { ApiError } from '../src/core/api/client';
import { calculateDay, ENGINE } from '../src/core/prayer/calculator';
import { prayerApi } from '../src/core/prayer/prayerApi';
import { formatTime } from '../src/core/prayer/time';
import { NO_ADJUSTMENTS, type PrayerConfiguration, type PrayerLog } from '../src/core/prayer/types';
import { usePreferences } from '../src/core/state/preferences';
import { api, openSignedIn, resetApp } from '../test-utils/appHarness';
import { makeMe } from '../test-utils/fixtures';

jest.mock('../src/core/auth/secureStorage', () => require('../test-utils/memorySecureStorage'));
jest.mock('../src/core/api/account', () => require('../test-utils/accountApiMock'));
jest.mock('../src/core/api/health', () => ({ getApiHealth: jest.fn() }));
jest.mock('../src/core/prayer/prayerApi', () => ({
  prayerApi: {
    getConfiguration: jest.fn(),
    updateConfiguration: jest.fn(),
    submitTimes: jest.fn(async () => undefined),
    getLogs: jest.fn(),
    createLog: jest.fn(),
    updateLog: jest.fn(),
    getMonthlySummary: jest.fn(),
  },
}));

// "Now" is pinned so tests do not depend on the real clock.
const mockNow = { value: new Date('2026-12-05T14:00:00Z') }; // 20:00 in Dhaka, after Isha
jest.mock('../src/core/prayer/hooks', () => ({
  ...jest.requireActual('../src/core/prayer/hooks'),
  useNow: () => mockNow.value,
}));

const prayer = jest.mocked(prayerApi);
const TODAY = '2026-12-05';
const DHAKA = { latitude: 23.8103, longitude: 90.4125 };

const CONFIG: PrayerConfiguration = {
  method: 'Karachi',
  asrMethod: 'Hanafi',
  highLatitudeRule: 'Automatic',
  adjustments: NO_ADJUSTMENTS,
  version: 1,
  location: { name: 'Dhaka, Bangladesh', ...DHAKA, timeZoneId: 'Asia/Dhaka' },
  updatedAtUtc: '2026-12-04T00:00:00Z',
};

const log = (p: Partial<PrayerLog>): PrayerLog => ({
  id: 'log-1',
  localDate: TODAY,
  prayer: 'Fajr',
  status: 'Completed',
  source: 'SelfReported',
  updatedAtUtc: '2026-12-05T01:00:00Z',
  ...p,
});

beforeEach(async () => {
  await resetApp();
  mockNow.value = new Date('2026-12-05T14:00:00Z');
  prayer.getConfiguration.mockResolvedValue(CONFIG);
  prayer.getLogs.mockResolvedValue([]);
  prayer.createLog.mockImplementation(async (localDate, p, status) => log({ localDate, prayer: p, status, id: 'new' }));
  prayer.updateLog.mockImplementation(async (id, status) => log({ id, status }));
});

describe('no default calculation method', () => {
  it('shows no prayer times until the user chooses a method and Asr time', async () => {
    prayer.getConfiguration.mockResolvedValue(null);
    prayer.updateConfiguration.mockResolvedValue(CONFIG);
    await openSignedIn('/prayer');

    expect(await screen.findByTestId('prayer-not-configured')).toBeOnTheScreen();
    expect(screen.queryByTestId('prayer-Fajr')).toBeNull();

    await fireEvent.press(screen.getByText('Set up prayer times'));
    expect(await screen.findByTestId('prayer-setup-screen')).toBeOnTheScreen();
    expect(screen.getByTestId('prayer-settings-save')).toBeDisabled();
    expect(screen.getByTestId('method-Karachi')).not.toBeSelected();
    expect(screen.getByTestId('asr-Hanafi')).not.toBeSelected();

    await fireEvent.press(screen.getByTestId('method-Karachi'));
    expect(screen.getByTestId('prayer-settings-save')).toBeDisabled();
    await fireEvent.press(screen.getByTestId('asr-Hanafi'));
    prayer.getConfiguration.mockResolvedValue(CONFIG);
    await fireEvent.press(screen.getByTestId('prayer-settings-save'));

    expect(prayer.updateConfiguration).toHaveBeenCalledWith({
      method: 'Karachi',
      asrMethod: 'Hanafi',
      highLatitudeRule: 'Automatic',
      adjustments: NO_ADJUSTMENTS,
    });
    expect(await screen.findByTestId('prayer-Fajr')).toBeOnTheScreen();
  });

  it('method choices show their angles from the calculation library', async () => {
    prayer.getConfiguration.mockResolvedValue(null);
    await openSignedIn('/prayer/setup');

    expect(await screen.findByText('University of Islamic Sciences, Karachi')).toBeOnTheScreen();
    expect(screen.getAllByText('Fajr 18° · Isha 18°').length).toBeGreaterThan(0);
    expect(screen.getByText('Fajr 18.5° · Isha 90 min after Maghrib')).toBeOnTheScreen();
  });
});

describe('Salah dashboard', () => {
  it('shows the five prayers with times calculated for the user location and time zone', async () => {
    await openSignedIn('/prayer');
    await screen.findByTestId('prayer-Fajr');

    const expected = calculateDay(TODAY, CONFIG, DHAKA);
    expect(screen.getByTestId('prayer-Fajr-time')).toHaveTextContent(formatTime(expected.fajr, 'Asia/Dhaka', 'en'));
    expect(screen.getByTestId('prayer-Isha-time')).toHaveTextContent(formatTime(expected.isha, 'Asia/Dhaka', 'en'));
    for (const p of ['Fajr', 'Dhuhr', 'Asr', 'Maghrib', 'Isha']) {
      expect(screen.getByTestId(`prayer-${p}`)).toBeOnTheScreen();
    }
    expect(screen.getByTestId('salah-config')).toHaveTextContent(/University of Islamic Sciences, Karachi · Asr: Hanafi · Times in Asia\/Dhaka/);
    expect(screen.getByTestId('self-reported-note')).toHaveTextContent(/Self-reported/);
    expect(screen.getByText("All of today's prayer times have passed.")).toBeOnTheScreen();
  });

  it('stores the calculated day on the server with all inputs', async () => {
    await openSignedIn('/prayer');
    await screen.findByTestId('prayer-Fajr');

    await waitFor(() =>
      expect(prayer.submitTimes).toHaveBeenCalledWith(
        TODAY,
        expect.objectContaining({ configurationVersion: 1, method: 'Karachi', asrMethod: 'Hanafi', engine: ENGINE, timeZoneId: 'Asia/Dhaka' }),
      ),
    );
  });

  it('records a status, changes it, and clears it again', async () => {
    // Server state after each change, returned by the refetch that follows it.
    prayer.getLogs.mockResolvedValueOnce([]).mockResolvedValue([log({ id: 'f1', prayer: 'Fajr', status: 'Completed' })]);
    await openSignedIn('/prayer');

    await fireEvent.press(await screen.findByTestId('mark-Fajr-Completed'));
    await waitFor(() => expect(prayer.createLog).toHaveBeenCalledWith(TODAY, 'Fajr', 'Completed'));
    await waitFor(() => expect(screen.getByTestId('mark-Fajr-Completed')).toBeSelected());

    prayer.getLogs.mockResolvedValue([log({ id: 'f1', prayer: 'Fajr', status: 'CompletedLate' })]);
    await fireEvent.press(screen.getByTestId('mark-Fajr-CompletedLate'));
    await waitFor(() => expect(prayer.updateLog).toHaveBeenCalledWith('f1', 'CompletedLate'));
    await waitFor(() => expect(screen.getByTestId('mark-Fajr-CompletedLate')).toBeSelected());

    prayer.getLogs.mockResolvedValue([log({ id: 'f1', prayer: 'Fajr', status: 'NotMarked' })]);
    await fireEvent.press(screen.getByTestId('mark-Fajr-CompletedLate'));
    await waitFor(() => expect(prayer.updateLog).toHaveBeenCalledWith('f1', 'NotMarked'));
    await waitFor(() => expect(screen.getByTestId('prayer-Fajr-status')).toHaveTextContent('Not marked'));
  });

  it('resolves a duplicate (409) by updating the existing record', async () => {
    prayer.createLog.mockRejectedValue(new ApiError('HTTP 409', 'http', 409, { existingId: 'existing-1' }));
    await openSignedIn('/prayer');

    await fireEvent.press(await screen.findByTestId('mark-Maghrib-Missed'));

    await waitFor(() => expect(prayer.updateLog).toHaveBeenCalledWith('existing-1', 'Missed'));
  });

  it('prayers whose time has not started yet cannot be marked', async () => {
    mockNow.value = new Date('2026-12-05T06:30:00Z'); // 12:30 in Dhaka: after Dhuhr, before Asr
    await openSignedIn('/prayer');
    await screen.findByTestId('prayer-Fajr');

    expect(screen.getByTestId('mark-Fajr-Completed')).toBeOnTheScreen();
    expect(screen.getByTestId('mark-Dhuhr-Completed')).toBeOnTheScreen();
    expect(screen.queryByTestId('mark-Asr-Completed')).toBeNull();
    expect(screen.queryByTestId('mark-Isha-Completed')).toBeNull();
    expect(screen.getByTestId('next-prayer')).toHaveTextContent(/Next: Asr at/);
  });

  it('shows Arabic prayer names in right-to-left layout', async () => {
    usePreferences.getState().setLanguage('ar');
    await openSignedIn('/prayer', makeMe({ preferences: { language: 'ar' } }));

    expect(await screen.findByText('الفجر')).toBeOnTheScreen();
    expect(screen.getByText('العشاء')).toBeOnTheScreen();
  });
});

describe('monthly history', () => {
  it('shows factual totals and navigates months (not past the current month)', async () => {
    prayer.getMonthlySummary.mockResolvedValue({
      year: 2026,
      month: 12,
      days: [{ localDate: '2026-12-01', statuses: { Fajr: 'Completed', Dhuhr: 'Missed', Asr: 'Excused', Maghrib: 'CompletedLate', Isha: 'NotMarked' } }],
      totals: { Completed: 7, CompletedLate: 2, Missed: 1, Excused: 3, NotMarked: 12 },
      source: 'SelfReported',
    });
    await openSignedIn('/prayer/history');

    expect(await screen.findByTestId('total-Completed')).toHaveTextContent('7');
    expect(screen.getByTestId('total-NotMarked')).toHaveTextContent('12');
    expect(screen.getByText('This month so far (self-reported)')).toBeOnTheScreen();
    expect(prayer.getMonthlySummary).toHaveBeenCalledWith(2026, 12);
    expect(screen.getByTestId('history-next')).toBeDisabled();

    await fireEvent.press(screen.getByTestId('history-prev'));
    await waitFor(() => expect(prayer.getMonthlySummary).toHaveBeenCalledWith(2026, 11));
  });
});

describe('prayer settings', () => {
  it('changes method, rule and adjustments', async () => {
    prayer.updateConfiguration.mockResolvedValue({ ...CONFIG, version: 2 });
    await openSignedIn('/prayer/settings');

    await fireEvent.press(await screen.findByTestId('method-MuslimWorldLeague'));
    await fireEvent.press(screen.getByTestId('asr-Standard'));
    await fireEvent.press(screen.getByTestId('rule-TwilightAngle'));
    await fireEvent.press(screen.getByTestId('adjust-maghrib-increase'));
    await fireEvent.press(screen.getByTestId('adjust-maghrib-increase'));
    await fireEvent.press(screen.getByTestId('prayer-settings-save'));

    await waitFor(() =>
      expect(prayer.updateConfiguration).toHaveBeenCalledWith({
        method: 'MuslimWorldLeague',
        asrMethod: 'Standard',
        highLatitudeRule: 'TwilightAngle',
        adjustments: { ...NO_ADJUSTMENTS, maghrib: 2 },
      }),
    );
  });

  it('accepts manual coordinates and rejects invalid ones', async () => {
    await openSignedIn('/prayer/settings');

    await fireEvent.press(await screen.findByTestId('manual-coordinates-open'));
    await fireEvent.changeText(screen.getByTestId('manual-name'), 'My village');
    await fireEvent.changeText(screen.getByTestId('manual-latitude'), '95');
    await fireEvent.changeText(screen.getByTestId('manual-longitude'), '90.1');
    await fireEvent.press(screen.getByTestId('manual-coordinates-use'));
    expect(screen.getByText(/Latitude must be between -90 and 90/)).toBeOnTheScreen();
    expect(api.updatePreferences).not.toHaveBeenCalled();

    await fireEvent.changeText(screen.getByTestId('manual-latitude'), '23,7104');
    await fireEvent.press(screen.getByTestId('manual-coordinates-use'));

    await waitFor(() =>
      expect(api.updatePreferences).toHaveBeenCalledWith(
        expect.objectContaining({ location: { name: 'My village', latitude: 23.7104, longitude: 90.1, source: 'Manual' } }),
      ),
    );
  });
});

describe('home prayer card', () => {
  it('prompts for setup when no method is chosen', async () => {
    prayer.getConfiguration.mockResolvedValue(null);
    await openSignedIn('/home');

    expect(await screen.findByTestId('home-prayer-setup')).toBeOnTheScreen();
    expect(screen.queryByTestId('home-next-prayer')).toBeNull();
  });

  it('shows the next prayer and today\'s statuses', async () => {
    mockNow.value = new Date('2026-12-05T06:30:00Z');
    prayer.getLogs.mockResolvedValue([log({ prayer: 'Fajr', status: 'Completed' })]);
    await openSignedIn('/home');

    expect(await screen.findByTestId('home-next-prayer')).toHaveTextContent(/Next: Asr at/);
    await waitFor(() => expect(screen.getByTestId('home-status-Fajr')).toHaveTextContent('Prayed'));
    expect(screen.getByTestId('home-status-Isha')).toHaveTextContent('Not marked');
  });
});
