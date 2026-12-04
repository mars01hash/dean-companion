import * as Notifications from 'expo-notifications';
import { Platform } from 'react-native';

export type NotificationPermission = 'granted' | 'denied' | 'unavailable';

/**
 * Requests notification permission. Call ONLY after the user has read the
 * explanation and tapped "Turn on reminders" — never on app start.
 * Reminder scheduling itself is implemented in Phase 12.
 */
export async function requestNotificationPermission(): Promise<NotificationPermission> {
  if (Platform.OS === 'web') return 'unavailable'; // reminders are a mobile feature
  try {
    const current = await Notifications.getPermissionsAsync();
    if (current.granted) return 'granted';
    if (!current.canAskAgain) return 'denied';
    const result = await Notifications.requestPermissionsAsync();
    return result.granted ? 'granted' : 'denied';
  } catch {
    return 'unavailable';
  }
}
