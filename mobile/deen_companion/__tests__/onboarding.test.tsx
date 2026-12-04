import { fireEvent, screen } from 'expo-router/testing-library';

import { requestDeviceLocation } from '../src/core/location/deviceLocation';
import { requestNotificationPermission } from '../src/core/notifications/permissions';
import { api, openSignedIn, resetApp } from '../test-utils/appHarness';
import { makeMe } from '../test-utils/fixtures';

jest.mock('../src/core/auth/secureStorage', () => require('../test-utils/memorySecureStorage'));
jest.mock('../src/core/api/account', () => require('../test-utils/accountApiMock'));
jest.mock('../src/core/api/health', () => ({ getApiHealth: jest.fn() }));
jest.mock('../src/core/notifications/permissions', () => ({ requestNotificationPermission: jest.fn() }));
jest.mock('../src/core/location/deviceLocation', () => ({
  requestDeviceLocation: jest.fn(),
  deviceTimeZone: () => 'Asia/Dhaka',
}));

const notifications = jest.mocked(requestNotificationPermission);
const location = jest.mocked(requestDeviceLocation);

async function openOnboarding() {
  await openSignedIn('/onboarding', makeMe({ displayName: null, onboarded: false }));
  await screen.findByTestId('onboarding-step-location');
}

const next = () => fireEvent.press(screen.getByTestId('onboarding-next'));

beforeEach(async () => {
  await resetApp();
  api.completeOnboarding.mockImplementation(async (body) =>
    makeMe({ displayName: body.displayName, preferences: { location: body.location } }),
  );
});

describe('onboarding', () => {
  it('defaults to Dhaka and Asia/Dhaka, saves every answer at once and opens home', async () => {
    notifications.mockResolvedValue('granted');
    await openOnboarding();

    expect(screen.getByText('Step 1 of 4')).toBeOnTheScreen();
    expect(screen.getByTestId('location-dhaka')).toBeSelected();
    expect(screen.getByTestId('timezone-Asia/Dhaka')).toBeSelected();
    await fireEvent.press(screen.getByTestId('location-sylhet'));
    await next();

    await fireEvent.changeText(await screen.findByTestId('onboarding-name'), 'Amina');
    await fireEvent.press(screen.getByTestId('level-Beginner'));
    await next();

    await fireEvent.press(await screen.findByTestId('task-limit-decrease'));
    await fireEvent.press(screen.getByTestId('duration-10'));
    expect(screen.getByTestId('task-limit-value')).toHaveTextContent('2 per day');
    await next();

    expect(await screen.findByTestId('onboarding-step-reminders')).toBeOnTheScreen();
    expect(screen.getByTestId('onboarding-finish')).toBeDisabled();
    await fireEvent.press(screen.getByTestId('reminders-on'));
    expect(await screen.findByText('Reminders are on. You can change them in your profile.')).toBeOnTheScreen();
    await fireEvent.press(screen.getByTestId('onboarding-finish'));

    expect(await screen.findByTestId('home-screen')).toBeOnTheScreen();
    expect(api.completeOnboarding).toHaveBeenCalledWith({
      displayName: 'Amina',
      learningLevel: 'Beginner',
      language: 'en',
      timeZoneId: 'Asia/Dhaka',
      location: { name: 'Sylhet, Bangladesh', latitude: 24.8949, longitude: 91.8687, source: 'Preset' },
      dailyTaskLimit: 2,
      preferredTaskDurationMinutes: 10,
      notificationsEnabled: true,
    });
    expect(screen.getByTestId('home-location')).toHaveTextContent('Sylhet, Bangladesh · Asia/Dhaka');
  });

  it('asks for notification permission only after the explanation and the user tapping "Turn on"', async () => {
    notifications.mockResolvedValue('denied');
    await openOnboarding();
    await next();
    await next();
    await next();

    expect(await screen.findByText('Reminders can help you remember prayer times and your small daily tasks.')).toBeOnTheScreen();
    expect(notifications).not.toHaveBeenCalled();

    await fireEvent.press(screen.getByTestId('reminders-on'));

    expect(notifications).toHaveBeenCalledTimes(1);
    expect(await screen.findByTestId('reminders-notice')).toHaveTextContent(/permission was not given/);
    await fireEvent.press(screen.getByTestId('onboarding-finish'));
    expect(api.completeOnboarding).toHaveBeenCalledWith(expect.objectContaining({ notificationsEnabled: false }));
  });

  it('"Not now" never requests permission and keeps reminders off', async () => {
    await openOnboarding();
    await next();
    await next();
    await next();

    await fireEvent.press(await screen.findByTestId('reminders-not-now'));
    await fireEvent.press(screen.getByTestId('onboarding-finish'));

    expect(notifications).not.toHaveBeenCalled();
    expect(api.completeOnboarding).toHaveBeenCalledWith(expect.objectContaining({ notificationsEnabled: false }));
  });

  it('stays usable when location permission is denied', async () => {
    location.mockResolvedValue({ status: 'denied' });
    await openOnboarding();

    await fireEvent.press(screen.getByTestId('use-device-location'));

    expect(await screen.findByTestId('location-notice')).toHaveTextContent(/Location permission was not given/);
    expect(screen.getByTestId('location-dhaka')).toBeSelected();
    await fireEvent.press(screen.getByTestId('location-khulna'));
    await next();
    expect(await screen.findByTestId('onboarding-step-about')).toBeOnTheScreen();
  });

  it('uses the device location when permission is granted', async () => {
    location.mockResolvedValue({ status: 'granted', latitude: 23.7465, longitude: 90.3763 });
    await openOnboarding();

    await fireEvent.press(screen.getByTestId('use-device-location'));

    expect(await screen.findByTestId('location-device')).toBeSelected();
    expect(screen.getByText('23.7465, 90.3763')).toBeOnTheScreen();
    await next();
    await next();
    await next();
    await fireEvent.press(await screen.findByTestId('reminders-not-now'));
    await fireEvent.press(screen.getByTestId('onboarding-finish'));
    expect(api.completeOnboarding).toHaveBeenCalledWith(
      expect.objectContaining({ location: { name: 'Current location', latitude: 23.7465, longitude: 90.3763, source: 'Device' } }),
    );
  });

  it('keeps the user on onboarding with a message when saving fails', async () => {
    api.completeOnboarding.mockRejectedValue(new Error('network'));
    await openOnboarding();
    await next();
    await next();
    await next();
    await fireEvent.press(await screen.findByTestId('reminders-not-now'));

    await fireEvent.press(screen.getByTestId('onboarding-finish'));

    expect(await screen.findByText('Could not save. Please try again.')).toBeOnTheScreen();
    expect(screen.getByTestId('onboarding-screen')).toBeOnTheScreen();
  });

  it('back button returns to the previous step with answers kept', async () => {
    await openOnboarding();
    await fireEvent.press(screen.getByTestId('location-rajshahi'));
    await next();

    await fireEvent.press(await screen.findByTestId('onboarding-back'));

    expect(await screen.findByTestId('location-rajshahi')).toBeSelected();
  });
});
