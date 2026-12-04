/** DTOs mirroring DeenCompanion.Modules.Prayer. */
export type CalculationMethodName =
  | 'MuslimWorldLeague'
  | 'Egyptian'
  | 'Karachi'
  | 'UmmAlQura'
  | 'Dubai'
  | 'MoonsightingCommittee'
  | 'NorthAmerica'
  | 'Kuwait'
  | 'Qatar'
  | 'Singapore'
  | 'Tehran'
  | 'Turkey';

export type AsrMethod = 'Standard' | 'Hanafi';
export type HighLatitudeRuleName = 'Automatic' | 'MiddleOfTheNight' | 'SeventhOfTheNight' | 'TwilightAngle';
export type DailyPrayer = 'Fajr' | 'Dhuhr' | 'Asr' | 'Maghrib' | 'Isha';
export type PrayerStatus = 'NotMarked' | 'Completed' | 'Missed' | 'Excused' | 'CompletedLate';

export const DAILY_PRAYERS: DailyPrayer[] = ['Fajr', 'Dhuhr', 'Asr', 'Maghrib', 'Isha'];

export interface PrayerAdjustments {
  fajr: number;
  sunrise: number;
  dhuhr: number;
  asr: number;
  maghrib: number;
  isha: number;
}

export const NO_ADJUSTMENTS: PrayerAdjustments = { fajr: 0, sunrise: 0, dhuhr: 0, asr: 0, maghrib: 0, isha: 0 };

export interface PrayerConfiguration {
  method: CalculationMethodName;
  asrMethod: AsrMethod;
  highLatitudeRule: HighLatitudeRuleName;
  adjustments: PrayerAdjustments;
  version: number;
  location: { name: string; latitude: number; longitude: number; timeZoneId: string };
  updatedAtUtc: string;
}

export interface UpdatePrayerConfigurationRequest {
  method: CalculationMethodName;
  asrMethod: AsrMethod;
  highLatitudeRule: HighLatitudeRuleName;
  adjustments: PrayerAdjustments;
}

export interface PrayerLog {
  id: string;
  localDate: string;
  prayer: DailyPrayer;
  status: PrayerStatus;
  source: 'SelfReported';
  updatedAtUtc: string;
}

export interface MonthlySummary {
  year: number;
  month: number;
  days: { localDate: string; statuses: Record<DailyPrayer, PrayerStatus> }[];
  totals: Record<PrayerStatus, number>;
  source: 'SelfReported';
}

export interface SubmitPrayerTimesRequest {
  fajrUtc: string;
  sunriseUtc: string;
  dhuhrUtc: string;
  asrUtc: string;
  maghribUtc: string;
  ishaUtc: string;
  configurationVersion: number;
  method: CalculationMethodName;
  asrMethod: AsrMethod;
  appliedHighLatitudeRule: Exclude<HighLatitudeRuleName, 'Automatic'>;
  adjustments: PrayerAdjustments;
  latitude: number;
  longitude: number;
  timeZoneId: string;
  engine: string;
  generatedAtUtc: string;
}
