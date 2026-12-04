import type { LocationDto } from '../api/types';

/**
 * City choices for onboarding: Bangladesh's divisional headquarters.
 * Coordinates are APPROXIMATE city centres (about 4 decimal places, WGS-84),
 * which is sufficient for city-level prayer-time calculation. Users can choose
 * their device location instead, and exact coordinates become editable in
 * Phase 4 (D-036). All use time zone Asia/Dhaka.
 */
export interface LocationPreset {
  id: string;
  /** Translation key for the localised city name. */
  nameKey: string;
  /** Stored name (English) sent to the server. */
  storedName: string;
  latitude: number;
  longitude: number;
  timeZoneId: string;
}

export const DEFAULT_PRESET_ID = 'dhaka';

export const LOCATION_PRESETS: LocationPreset[] = [
  { id: 'dhaka', nameKey: 'cities.dhaka', storedName: 'Dhaka, Bangladesh', latitude: 23.8103, longitude: 90.4125, timeZoneId: 'Asia/Dhaka' },
  { id: 'chattogram', nameKey: 'cities.chattogram', storedName: 'Chattogram, Bangladesh', latitude: 22.3569, longitude: 91.7832, timeZoneId: 'Asia/Dhaka' },
  { id: 'khulna', nameKey: 'cities.khulna', storedName: 'Khulna, Bangladesh', latitude: 22.8456, longitude: 89.5403, timeZoneId: 'Asia/Dhaka' },
  { id: 'rajshahi', nameKey: 'cities.rajshahi', storedName: 'Rajshahi, Bangladesh', latitude: 24.3745, longitude: 88.6042, timeZoneId: 'Asia/Dhaka' },
  { id: 'sylhet', nameKey: 'cities.sylhet', storedName: 'Sylhet, Bangladesh', latitude: 24.8949, longitude: 91.8687, timeZoneId: 'Asia/Dhaka' },
  { id: 'barishal', nameKey: 'cities.barishal', storedName: 'Barishal, Bangladesh', latitude: 22.701, longitude: 90.3535, timeZoneId: 'Asia/Dhaka' },
  { id: 'rangpur', nameKey: 'cities.rangpur', storedName: 'Rangpur, Bangladesh', latitude: 25.7439, longitude: 89.2752, timeZoneId: 'Asia/Dhaka' },
  { id: 'mymensingh', nameKey: 'cities.mymensingh', storedName: 'Mymensingh, Bangladesh', latitude: 24.7471, longitude: 90.4203, timeZoneId: 'Asia/Dhaka' },
];

export function presetToLocation(preset: LocationPreset): LocationDto {
  return {
    name: preset.storedName,
    latitude: preset.latitude,
    longitude: preset.longitude,
    source: preset.id === DEFAULT_PRESET_ID ? 'Default' : 'Preset',
  };
}

/** Finds the preset matching a stored location, if any. */
export function findPreset(location: Pick<LocationDto, 'name'> | null | undefined): LocationPreset | undefined {
  return LOCATION_PRESETS.find((p) => p.storedName === location?.name);
}
