import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useEffect, useMemo, useState } from 'react';

import { ApiError } from '../api/client';
import { useSession } from '../auth/session';
import { calculateDay, toSubmission, type DayTimes } from './calculator';
import { prayerApi } from './prayerApi';
import { todayIn, type LocalDate } from './time';
import type { DailyPrayer, PrayerConfiguration, PrayerLog, PrayerStatus, UpdatePrayerConfigurationRequest } from './types';

export const prayerKeys = {
  configuration: ['prayer', 'configuration'] as const,
  logs: (from: LocalDate, to: LocalDate) => ['prayer', 'logs', from, to] as const,
  allLogs: ['prayer', 'logs'] as const,
  month: (year: number, month: number) => ['prayer', 'month', year, month] as const,
  allMonths: ['prayer', 'month'] as const,
};

/** The user's calculation settings; `data === null` means "not chosen yet" (no default, D-043). */
export function usePrayerConfiguration() {
  return useQuery({ queryKey: prayerKeys.configuration, queryFn: prayerApi.getConfiguration });
}

export function useSavePrayerConfiguration() {
  const client = useQueryClient();
  return useMutation({
    mutationFn: (body: UpdatePrayerConfigurationRequest) => prayerApi.updateConfiguration(body),
    onSuccess: (config) => client.setQueryData(prayerKeys.configuration, config),
  });
}

/** Location and time zone always come from the user's current preferences. */
export function usePrayerLocation() {
  const prefs = useSession((s) => s.me?.preferences);
  return prefs
    ? { latitude: prefs.location.latitude, longitude: prefs.location.longitude, name: prefs.location.name, timeZoneId: prefs.timeZoneId }
    : null;
}

/** Ticks once a minute so "today" and "next prayer" stay current. */
export function useNow(intervalMs = 60_000) {
  const [now, setNow] = useState(() => new Date());
  useEffect(() => {
    const id = setInterval(() => setNow(new Date()), intervalMs);
    return () => clearInterval(id);
  }, [intervalMs]);
  return now;
}

/**
 * Today's times for the user, computed on the device. Each computed day is
 * also stored on the server with its inputs (once per date and input set).
 */
export function useTodayPrayerTimes(config: PrayerConfiguration | null | undefined, now: Date) {
  const location = usePrayerLocation();
  const latitude = location?.latitude;
  const longitude = location?.longitude;
  const timeZoneId = location?.timeZoneId ?? null;
  const date = timeZoneId ? todayIn(timeZoneId, now) : null;

  const day = useMemo<DayTimes | null>(() => {
    if (!config || latitude === undefined || longitude === undefined || !date) return null;
    return calculateDay(date, config, { latitude, longitude });
  }, [config, latitude, longitude, date]);

  useEffect(() => {
    if (!day || !config || latitude === undefined || longitude === undefined || !timeZoneId) return;
    // The server keeps the times with the inputs used; it rejects stale inputs (409), which is fine to ignore.
    const submission = toSubmission(day, { ...config, location: { ...config.location, latitude, longitude, timeZoneId } });
    void prayerApi.submitTimes(day.date, submission).catch(() => undefined);
  }, [day, config, latitude, longitude, timeZoneId]);

  return { date, day, timeZoneId };
}

export function usePrayerLogs(from: LocalDate | null, to: LocalDate | null) {
  return useQuery({
    queryKey: prayerKeys.logs(from ?? '', to ?? ''),
    queryFn: () => prayerApi.getLogs(from!, to!),
    enabled: !!from && !!to,
  });
}

/**
 * Sets a prayer's status: creates the day's record or updates it. A 409 from
 * a concurrent create is resolved by updating the existing record.
 */
export function useSetPrayerStatus() {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async ({ date, prayer, status, existing }: { date: LocalDate; prayer: DailyPrayer; status: PrayerStatus; existing?: PrayerLog }) => {
      if (existing) return prayerApi.updateLog(existing.id, status);
      try {
        return await prayerApi.createLog(date, prayer, status);
      } catch (error) {
        const existingId = error instanceof ApiError && error.status === 409 ? (error.body as { existingId?: string })?.existingId : undefined;
        if (existingId) return prayerApi.updateLog(existingId, status);
        throw error;
      }
    },
    onSettled: () => {
      void client.invalidateQueries({ queryKey: prayerKeys.allLogs });
      void client.invalidateQueries({ queryKey: prayerKeys.allMonths });
    },
  });
}

export function useMonthlySummary(year: number, month: number) {
  return useQuery({ queryKey: prayerKeys.month(year, month), queryFn: () => prayerApi.getMonthlySummary(year, month) });
}
