import { fireEvent, screen, waitFor } from 'expo-router/testing-library';
import { StyleSheet } from 'react-native';

import { getApiHealth } from '../src/core/api/health';
import { usePreferences } from '../src/core/state/preferences';
import { api, openSignedIn, resetApp } from '../test-utils/appHarness';
import { makeMe } from '../test-utils/fixtures';

jest.mock('../src/core/auth/secureStorage', () => require('../test-utils/memorySecureStorage'));
jest.mock('../src/core/api/account', () => require('../test-utils/accountApiMock'));
jest.mock('../src/core/api/health', () => ({ getApiHealth: jest.fn() }));
jest.mock('../src/core/notifications/permissions', () => ({ requestNotificationPermission: jest.fn(async () => 'denied') }));

const rootDirection = () => StyleSheet.flatten(screen.getByTestId('app-root').props.style).direction;
const fontOf = (text: string) => StyleSheet.flatten(screen.getByText(text).props.style).fontFamily;

beforeEach(async () => {
  await resetApp();
});

describe('bottom navigation', () => {
  it('shows five tabs and switches between them', async () => {
    await openSignedIn('/home');
    expect(await screen.findByTestId('home-screen')).toBeOnTheScreen();

    for (const label of ['Home', 'Quran', 'Tasks', 'AI Companion', 'Profile']) {
      expect(screen.getAllByText(label).length).toBeGreaterThan(0);
    }

    await fireEvent.press(screen.getByTestId('tab-quran'));
    expect(await screen.findByTestId('quran-screen')).toBeOnTheScreen();
    expect(screen).toHavePathname('/quran');

    await fireEvent.press(screen.getByTestId('tab-tasks'));
    expect(await screen.findByTestId('tasks-screen')).toBeOnTheScreen();

    await fireEvent.press(screen.getByTestId('tab-companion'));
    expect(await screen.findByTestId('companion-screen')).toBeOnTheScreen();

    await fireEvent.press(screen.getByTestId('tab-profile'));
    expect(await screen.findByTestId('profile-screen')).toBeOnTheScreen();

    await fireEvent.press(screen.getByTestId('tab-home'));
    expect(await screen.findByTestId('home-screen')).toBeOnTheScreen();
  });

  it('the remaining placeholder tab is clearly labelled', async () => {
    await openSignedIn('/companion');

    expect(await screen.findByTestId('companion-screen-badge')).toHaveTextContent('Coming later');
    expect(screen.getByText(/It is not available yet/)).toBeOnTheScreen();
  });
});

describe('home', () => {
  it('greets the user and shows location and time zone', async () => {
    await openSignedIn('/home');

    expect(await screen.findByText('Assalamu alaikum, Amina')).toBeOnTheScreen();
    expect(screen.getByTestId('home-location')).toHaveTextContent('Dhaka, Bangladesh · Asia/Dhaka');
    expect(await screen.findByText('Connected (Healthy)')).toBeOnTheScreen();
  });

  it('shows an error state with retry when the server is unreachable', async () => {
    jest.mocked(getApiHealth).mockRejectedValue(new Error('network'));
    await openSignedIn('/home');

    expect(await screen.findByTestId('error-state', undefined, { timeout: 5000 })).toBeOnTheScreen();
    expect(screen.getByText('Not reachable. You can keep using offline features.')).toBeOnTheScreen();
  });
});

describe('profile: language, direction, fonts and theme', () => {
  it('switches to Arabic: Arabic text, RTL layout, Naskh font, saved to the account', async () => {
    await openSignedIn('/profile');
    await screen.findByTestId('profile-screen');

    await fireEvent.press(screen.getByTestId('profile-language-ar'));

    expect(await screen.findByText('الملف الشخصي والإعدادات')).toBeOnTheScreen();
    expect(rootDirection()).toBe('rtl');
    expect(fontOf('الملف الشخصي والإعدادات')).toMatch(/^NotoNaskhArabic_/);
    await waitFor(() => expect(api.updatePreferences).toHaveBeenCalledWith(expect.objectContaining({ language: 'ar' })));
  });

  it('switches to Bangla: Bangla text, LTR layout, Noto Sans Bengali font', async () => {
    await openSignedIn('/profile');
    await screen.findByTestId('profile-screen');

    await fireEvent.press(screen.getByTestId('profile-language-bn'));

    expect(await screen.findByText('প্রোফাইল ও সেটিংস')).toBeOnTheScreen();
    expect(rootDirection()).toBe('ltr');
    expect(fontOf('প্রোফাইল ও সেটিংস')).toMatch(/^NotoSansBengali_/);
  });

  it('uses Inter for English', async () => {
    await openSignedIn('/profile');

    expect(fontOf(await screen.findByText('Profile & settings').then(() => 'Profile & settings'))).toMatch(/^Inter_/);
  });

  it('switches to dark theme and saves it', async () => {
    await openSignedIn('/profile');
    await screen.findByTestId('profile-screen');

    await fireEvent.press(screen.getByTestId('profile-theme-dark'));

    await waitFor(() => expect(usePreferences.getState().themeMode).toBe('dark'));
    expect(StyleSheet.flatten(screen.getByTestId('app-root').props.style).backgroundColor).toBe('#0F1513');
    await waitFor(() => expect(api.updatePreferences).toHaveBeenCalledWith(expect.objectContaining({ themeMode: 'Dark' })));
  });

  it('changes daily task settings and location', async () => {
    await openSignedIn('/profile', makeMe());
    await screen.findByTestId('profile-screen');

    await fireEvent.press(screen.getByTestId('profile-task-limit-increase'));
    await waitFor(() => expect(api.updatePreferences).toHaveBeenCalledWith(expect.objectContaining({ dailyTaskLimit: 4 })));

    await fireEvent.press(screen.getByTestId('profile-change-location'));
    await fireEvent.press(screen.getByTestId('location-rangpur'));
    await waitFor(() =>
      expect(api.updatePreferences).toHaveBeenCalledWith(
        expect.objectContaining({ location: expect.objectContaining({ name: 'Rangpur, Bangladesh', source: 'Preset' }) }),
      ),
    );
  });

  it('does not enable reminders when notification permission is denied', async () => {
    await openSignedIn('/profile');
    await screen.findByTestId('profile-screen');

    await fireEvent(screen.getByTestId('profile-reminders-switch'), 'valueChange', true);

    expect(await screen.findByTestId('profile-notice')).toHaveTextContent(/permission was not given/);
    expect(api.updatePreferences).not.toHaveBeenCalledWith(expect.objectContaining({ notificationsEnabled: true }));
  });
});
