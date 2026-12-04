import {
  CalculationMethod,
  Coordinates,
  HighLatitudeRule,
  Madhab,
  PrayerTimes,
  type CalculationParameters,
} from 'adhan';

import { parseLocalDate, type LocalDate } from './time';
import type {
  CalculationMethodName,
  HighLatitudeRuleName,
  PrayerConfiguration,
  SubmitPrayerTimesRequest,
} from './types';

/**
 * Prayer-time calculation with the adhan library (Batoul Apps, MIT, D-042).
 * The app never contains hard-coded or illustrative prayer times: every time
 * shown is computed here from the user's configuration and location.
 */
export const ADHAN_VERSION = '4.4.6';
export const ENGINE = `adhan-js ${ADHAN_VERSION}`;

export const CALCULATION_METHODS: CalculationMethodName[] = [
  'MuslimWorldLeague',
  'Egyptian',
  'Karachi',
  'UmmAlQura',
  'Dubai',
  'MoonsightingCommittee',
  'NorthAmerica',
  'Kuwait',
  'Qatar',
  'Singapore',
  'Tehran',
  'Turkey',
];

/** Official method names (proper names; not translated — D-046). */
export const METHOD_NAMES: Record<CalculationMethodName, string> = {
  MuslimWorldLeague: 'Muslim World League',
  Egyptian: 'Egyptian General Authority of Survey',
  Karachi: 'University of Islamic Sciences, Karachi',
  UmmAlQura: 'Umm al-Qura University, Makkah',
  Dubai: 'Dubai (UAE)',
  MoonsightingCommittee: 'Moonsighting Committee Worldwide',
  NorthAmerica: 'Islamic Society of North America (ISNA)',
  Kuwait: 'Kuwait',
  Qatar: 'Qatar',
  Singapore: 'Majlis Ugama Islam Singapura',
  Tehran: 'Institute of Geophysics, University of Tehran',
  Turkey: 'Diyanet (Turkey, approximation)',
};

/** Fajr/Isha parameters straight from the library's method definitions (not typed by hand). */
export function methodParameters(method: CalculationMethodName) {
  const p = CalculationMethod[method]();
  return { fajrAngle: p.fajrAngle, ishaAngle: p.ishaAngle, ishaIntervalMinutes: p.ishaInterval };
}

const RULE_FROM_ADHAN: Record<string, Exclude<HighLatitudeRuleName, 'Automatic'>> = {
  [HighLatitudeRule.MiddleOfTheNight]: 'MiddleOfTheNight',
  [HighLatitudeRule.SeventhOfTheNight]: 'SeventhOfTheNight',
  [HighLatitudeRule.TwilightAngle]: 'TwilightAngle',
};

const RULE_TO_ADHAN = {
  MiddleOfTheNight: HighLatitudeRule.MiddleOfTheNight,
  SeventhOfTheNight: HighLatitudeRule.SeventhOfTheNight,
  TwilightAngle: HighLatitudeRule.TwilightAngle,
} as const;

export interface DayTimes {
  date: LocalDate;
  fajr: Date;
  sunrise: Date;
  dhuhr: Date;
  asr: Date;
  maghrib: Date;
  isha: Date;
  appliedHighLatitudeRule: Exclude<HighLatitudeRuleName, 'Automatic'>;
}

function parameters(config: Pick<PrayerConfiguration, 'method' | 'asrMethod' | 'highLatitudeRule' | 'adjustments'>, coordinates: Coordinates) {
  const params: CalculationParameters = CalculationMethod[config.method]();
  params.madhab = config.asrMethod === 'Hanafi' ? Madhab.Hanafi : Madhab.Shafi;
  params.highLatitudeRule =
    config.highLatitudeRule === 'Automatic'
      ? HighLatitudeRule.recommended(coordinates)
      : RULE_TO_ADHAN[config.highLatitudeRule];
  params.adjustments = { ...config.adjustments };
  return params;
}

/**
 * Times for one LOCAL date of the user. adhan reads the calendar day from the
 * Date's year/month/day components and returns real UTC instants, so the
 * result does not depend on the device's own time zone.
 */
export function calculateDay(
  date: LocalDate,
  config: Pick<PrayerConfiguration, 'method' | 'asrMethod' | 'highLatitudeRule' | 'adjustments'>,
  location: { latitude: number; longitude: number },
): DayTimes {
  const { year, month, day } = parseLocalDate(date);
  const coordinates = new Coordinates(location.latitude, location.longitude);
  const params = parameters(config, coordinates);
  const times = new PrayerTimes(coordinates, new Date(year, month - 1, day), params);
  return {
    date,
    fajr: times.fajr,
    sunrise: times.sunrise,
    dhuhr: times.dhuhr,
    asr: times.asr,
    maghrib: times.maghrib,
    isha: times.isha,
    appliedHighLatitudeRule: RULE_FROM_ADHAN[String(params.highLatitudeRule)] ?? 'MiddleOfTheNight',
  };
}

/** Payload for PUT /prayer/times/{date}: the times plus every input used. */
export function toSubmission(day: DayTimes, config: PrayerConfiguration, generatedAt: Date = new Date()): SubmitPrayerTimesRequest {
  return {
    fajrUtc: day.fajr.toISOString(),
    sunriseUtc: day.sunrise.toISOString(),
    dhuhrUtc: day.dhuhr.toISOString(),
    asrUtc: day.asr.toISOString(),
    maghribUtc: day.maghrib.toISOString(),
    ishaUtc: day.isha.toISOString(),
    configurationVersion: config.version,
    method: config.method,
    asrMethod: config.asrMethod,
    appliedHighLatitudeRule: day.appliedHighLatitudeRule,
    adjustments: config.adjustments,
    latitude: config.location.latitude,
    longitude: config.location.longitude,
    timeZoneId: config.location.timeZoneId,
    engine: ENGINE,
    generatedAtUtc: generatedAt.toISOString(),
  };
}

export type TimedPrayer = 'Fajr' | 'Sunrise' | 'Dhuhr' | 'Asr' | 'Maghrib' | 'Isha';

/** The next prayer time after `now`, or null if all of today's have passed. */
export function nextPrayer(day: DayTimes, now: Date = new Date()): { prayer: TimedPrayer; at: Date } | null {
  const ordered: [TimedPrayer, Date][] = [
    ['Fajr', day.fajr],
    ['Sunrise', day.sunrise],
    ['Dhuhr', day.dhuhr],
    ['Asr', day.asr],
    ['Maghrib', day.maghrib],
    ['Isha', day.isha],
  ];
  const found = ordered.find(([, at]) => at.getTime() > now.getTime());
  return found ? { prayer: found[0], at: found[1] } : null;
}
