import { getCalendars } from 'expo-localization';
import * as Location from 'expo-location';

export type DeviceLocationResult =
  | { status: 'granted'; latitude: number; longitude: number }
  | { status: 'denied' }
  | { status: 'unavailable' };

/**
 * Asks for foreground location permission only when the user taps
 * "Use my current location". Location is optional: on denial or failure the
 * caller keeps the chosen city and the app stays fully usable.
 * Coordinates are rounded to 4 decimals (~11 m), enough for prayer times.
 */
export async function requestDeviceLocation(): Promise<DeviceLocationResult> {
  try {
    const permission = await Location.requestForegroundPermissionsAsync();
    if (!permission.granted) return { status: 'denied' };

    const position = await Location.getCurrentPositionAsync({ accuracy: Location.Accuracy.Balanced });
    const round = (value: number) => Math.round(value * 10_000) / 10_000;
    return { status: 'granted', latitude: round(position.coords.latitude), longitude: round(position.coords.longitude) };
  } catch {
    return { status: 'unavailable' };
  }
}

/** The device's IANA time zone, e.g. "Asia/Dhaka", if known. */
export function deviceTimeZone(): string | null {
  try {
    return getCalendars()[0]?.timeZone ?? null;
  } catch {
    return null;
  }
}
