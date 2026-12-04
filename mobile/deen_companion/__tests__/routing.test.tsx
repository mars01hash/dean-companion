import AsyncStorage from '@react-native-async-storage/async-storage';
import { fireEvent, screen, waitFor } from 'expo-router/testing-library';
import { StyleSheet } from 'react-native';

import { ApiError } from '../src/core/api/client';
import { api, openSignedIn, openSignedOut, resetApp } from '../test-utils/appHarness';
import { makeAuth, makeMe } from '../test-utils/fixtures';
import * as storage from '../test-utils/memorySecureStorage';

jest.mock('../src/core/auth/secureStorage', () => require('../test-utils/memorySecureStorage'));
jest.mock('../src/core/api/account', () => require('../test-utils/accountApiMock'));
jest.mock('../src/core/api/health', () => ({ getApiHealth: jest.fn() }));

const rootDirection = () => StyleSheet.flatten(screen.getByTestId('app-root').props.style).direction;

beforeEach(async () => {
  await resetApp();
});

describe('first launch', () => {
  it('starts with language selection, flips to RTL for Arabic and remembers the choice', async () => {
    await resetApp({ languageChosen: false });
    await openSignedOut();

    expect(await screen.findByTestId('welcome-screen')).toBeOnTheScreen();
    await fireEvent.press(screen.getByTestId('welcome-language-ar'));
    expect(await screen.findByText('السلام عليكم')).toBeOnTheScreen();
    expect(rootDirection()).toBe('rtl');

    await fireEvent.press(screen.getByTestId('welcome-register'));

    expect(await screen.findByTestId('register-screen')).toBeOnTheScreen();
    await waitFor(async () => {
      const stored = JSON.parse((await AsyncStorage.getItem('dc.preferences')) ?? '{}');
      expect(stored.state).toMatchObject({ language: 'ar', languageChosen: true });
    });
  });

  it('skips the welcome screen once a language was chosen', async () => {
    await openSignedOut();

    expect(await screen.findByTestId('login-screen')).toBeOnTheScreen();
    expect(screen).toHavePathname('/login');
  });
});

describe('guards', () => {
  it('protects app screens: /home redirects to /login when signed out', async () => {
    await openSignedOut('/home');

    expect(await screen.findByTestId('login-screen')).toBeOnTheScreen();
  });

  it('sends signed-in users who have not finished onboarding to /onboarding', async () => {
    await openSignedIn('/home', makeMe({ onboarded: false }));

    expect(await screen.findByTestId('onboarding-screen')).toBeOnTheScreen();
    expect(screen).toHavePathname('/onboarding');
  });
});

describe('login', () => {
  it('validates input before calling the server', async () => {
    await openSignedOut('/login');

    await fireEvent.press(await screen.findByTestId('login-submit'));

    expect(screen.getByText('Please enter a valid email address.')).toBeOnTheScreen();
    expect(screen.getByText('Please enter your password.')).toBeOnTheScreen();
    expect(api.login).not.toHaveBeenCalled();
  });

  it('shows a generic message for wrong credentials', async () => {
    api.login.mockRejectedValue(new ApiError('HTTP 401', 'http', 401));
    await openSignedOut('/login');

    await fireEvent.changeText(await screen.findByTestId('login-email'), 'amina@example.test');
    await fireEvent.changeText(screen.getByTestId('login-password'), 'wrong-password');
    await fireEvent.press(screen.getByTestId('login-submit'));

    expect(await screen.findByText('Email or password is incorrect.')).toBeOnTheScreen();
  });

  it('signs in and lands on the home tab with the server language applied', async () => {
    api.login.mockResolvedValue(makeAuth('a'));
    api.getMe.mockResolvedValue(makeMe({ preferences: { language: 'bn' } }));
    await openSignedOut('/login');

    await fireEvent.changeText(await screen.findByTestId('login-email'), 'amina@example.test');
    await fireEvent.changeText(screen.getByTestId('login-password'), 'correct-horse-battery');
    await fireEvent.press(screen.getByTestId('login-submit'));

    expect(await screen.findByTestId('home-screen')).toBeOnTheScreen();
    expect(screen).toHavePathname('/home');
    expect(screen.getByText('আসসালামু আলাইকুম, Amina')).toBeOnTheScreen();
  });
});

describe('registration', () => {
  it('registers and continues to onboarding', async () => {
    api.register.mockResolvedValue(makeAuth('r'));
    api.getMe.mockResolvedValue(makeMe({ displayName: null, onboarded: false }));
    await openSignedOut('/register');

    await fireEvent.changeText(await screen.findByTestId('register-email'), 'amina@example.test');
    await fireEvent.changeText(screen.getByTestId('register-password'), 'short');
    await fireEvent.press(screen.getByTestId('register-submit'));
    expect(screen.getByText('Password must be at least 10 characters.')).toBeOnTheScreen();
    expect(api.register).not.toHaveBeenCalled();

    await fireEvent.changeText(screen.getByTestId('register-password'), 'correct-horse-battery');
    await fireEvent.press(screen.getByTestId('register-submit'));

    expect(await screen.findByTestId('onboarding-screen')).toBeOnTheScreen();
  });

  it('shows a clear message when the email is already registered', async () => {
    api.register.mockRejectedValue(new ApiError('HTTP 409', 'http', 409));
    await openSignedOut('/register');

    await fireEvent.changeText(await screen.findByTestId('register-email'), 'amina@example.test');
    await fireEvent.changeText(screen.getByTestId('register-password'), 'correct-horse-battery');
    await fireEvent.press(screen.getByTestId('register-submit'));

    expect(await screen.findByText('An account with this email already exists.')).toBeOnTheScreen();
  });
});

describe('session', () => {
  it('restores a stored session at start-up and opens home', async () => {
    await openSignedIn('/');

    expect(await screen.findByTestId('home-screen')).toBeOnTheScreen();
    expect(screen).toHavePathname('/home');
  });

  it('asks for confirmation before signing out, then returns to login', async () => {
    api.logout.mockResolvedValue(undefined);
    await openSignedIn('/profile');

    await fireEvent.press(await screen.findByTestId('sign-out'));
    expect(screen.getByTestId('confirm-dialog')).toBeOnTheScreen();
    await fireEvent.press(screen.getByTestId('confirm-dialog-cancel'));
    expect(api.logout).not.toHaveBeenCalled();

    await fireEvent.press(screen.getByTestId('sign-out'));
    await fireEvent.press(screen.getByTestId('confirm-dialog-confirm'));

    expect(await screen.findByTestId('login-screen')).toBeOnTheScreen();
    expect(api.logout).toHaveBeenCalledWith('access-s');
    expect(storage.__getStoredRefreshToken()).toBeNull();
  });
});
