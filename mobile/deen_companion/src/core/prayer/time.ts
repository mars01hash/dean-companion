/**
 * Calendar helpers that work in the USER's time zone (from their preferences),
 * not the device's. Local dates are 'YYYY-MM-DD' strings.
 */
import type { AppLanguage } from '../i18n/languages';

export type LocalDate = string;

/** The current local date in `timeZoneId`, e.g. '2026-12-05' in Asia/Dhaka at 2026-12-04T19:30Z. */
export function todayIn(timeZoneId: string, now: Date = new Date()): LocalDate {
  return localDateOf(now, timeZoneId);
}

export function localDateOf(instant: Date, timeZoneId: string): LocalDate {
  const parts = new Intl.DateTimeFormat('en-CA', { timeZone: timeZoneId, year: 'numeric', month: '2-digit', day: '2-digit' })
    .formatToParts(instant)
    .reduce<Record<string, string>>((acc, p) => ({ ...acc, [p.type]: p.value }), {});
  return `${parts.year}-${parts.month}-${parts.day}`;
}

export function parseLocalDate(date: LocalDate): { year: number; month: number; day: number } {
  const [year, month, day] = date.split('-').map(Number) as [number, number, number];
  return { year, month, day };
}

export function addDays(date: LocalDate, days: number): LocalDate {
  const { year, month, day } = parseLocalDate(date);
  const d = new Date(Date.UTC(year, month - 1, day + days));
  return d.toISOString().slice(0, 10);
}

export function daysInMonth(year: number, month: number): number {
  return new Date(Date.UTC(year, month, 0)).getUTCDate();
}

const LOCALES: Record<AppLanguage, string> = { en: 'en-GB', bn: 'bn-BD', ar: 'ar' };

/**
 * Western digits are used in every language for now (open question Q7);
 * month and weekday names follow the UI language.
 */
function locale(language: AppLanguage) {
  return `${LOCALES[language]}-u-nu-latn`;
}

export function formatTime(instant: Date, timeZoneId: string, language: AppLanguage): string {
  return new Intl.DateTimeFormat(locale(language), { timeZone: timeZoneId, hour: 'numeric', minute: '2-digit' }).format(instant);
}

/** Long date for a local date, e.g. "Saturday 5 December 2026". */
export function formatLocalDate(date: LocalDate, language: AppLanguage): string {
  const { year, month, day } = parseLocalDate(date);
  return new Intl.DateTimeFormat(locale(language), {
    timeZone: 'UTC',
    weekday: 'long',
    day: 'numeric',
    month: 'long',
    year: 'numeric',
  }).format(new Date(Date.UTC(year, month - 1, day, 12)));
}

export function formatMonth(year: number, month: number, language: AppLanguage): string {
  return new Intl.DateTimeFormat(locale(language), { timeZone: 'UTC', month: 'long', year: 'numeric' }).format(
    new Date(Date.UTC(year, month - 1, 15)),
  );
}
