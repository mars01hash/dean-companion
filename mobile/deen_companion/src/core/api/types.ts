/** DTOs mirroring the backend contracts (DeenCompanion.Modules.Identity / UserProfile). */
import type { AppLanguage } from '../i18n/languages';

export type ThemeModeDto = 'System' | 'Light' | 'Dark';
export type LearningLevel = 'Beginner' | 'Intermediate' | 'Advanced';
export type DevicePlatform = 'Android' | 'Ios' | 'Web';
export type LocationSource = 'Default' | 'Preset' | 'Device' | 'Manual';

export interface LocationDto {
  name: string;
  latitude: number;
  longitude: number;
  source: LocationSource;
}

export interface DeviceInfo {
  installId: string;
  platform: DevicePlatform;
  name?: string | null;
}

export interface AuthResponse {
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshToken: string;
  refreshTokenExpiresAtUtc: string;
  tokenType: 'Bearer';
  userId: string;
}

export interface ProfileDto {
  displayName: string | null;
  learningLevel: LearningLevel | null;
  onboardingCompletedAtUtc: string | null;
  updatedAtUtc: string;
}

export interface PreferencesDto {
  language: AppLanguage;
  themeMode: ThemeModeDto;
  timeZoneId: string;
  location: LocationDto;
  dailyTaskLimit: number;
  preferredTaskDurationMinutes: number;
  notificationsEnabled: boolean;
  quietHoursStart: string | null;
  quietHoursEnd: string | null;
  updatedAtUtc: string;
}

export interface MeResponse {
  userId: string;
  email: string;
  profile: ProfileDto;
  preferences: PreferencesDto;
}

export interface RegisterRequest {
  email: string;
  password: string;
  displayName?: string | null;
  language?: AppLanguage | null;
  device?: DeviceInfo | null;
}

export interface LoginRequest {
  email: string;
  password: string;
  device?: DeviceInfo | null;
}

export interface UpdateProfileRequest {
  displayName: string | null;
  learningLevel: LearningLevel | null;
}

export type UpdatePreferencesRequest = Omit<PreferencesDto, 'updatedAtUtc'>;

export interface CompleteOnboardingRequest {
  displayName: string | null;
  learningLevel: LearningLevel | null;
  language: AppLanguage;
  timeZoneId: string;
  location: LocationDto;
  dailyTaskLimit: number;
  preferredTaskDurationMinutes: number;
  notificationsEnabled: boolean;
}
