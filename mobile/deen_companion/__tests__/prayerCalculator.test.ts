import {
  ADHAN_VERSION,
  CALCULATION_METHODS,
  calculateDay,
  methodParameters,
  nextPrayer,
  toSubmission,
} from '../src/core/prayer/calculator';
import { addDays, daysInMonth, formatTime, localDateOf, todayIn } from '../src/core/prayer/time';
import { NO_ADJUSTMENTS, type PrayerConfiguration } from '../src/core/prayer/types';

const DHAKA = { latitude: 23.8103, longitude: 90.4125 };
const base = { method: 'Karachi', asrMethod: 'Hanafi', highLatitudeRule: 'Automatic', adjustments: NO_ADJUSTMENTS } as const;

describe('calculation engine', () => {
  it('reports the installed adhan version (stored with every calculated day)', () => {
    const pkg = jest.requireActual<{ version: string }>('../node_modules/adhan/package.json');
    expect(ADHAN_VERSION).toBe(pkg.version);
  });

  it('produces times in chronological order for every method', () => {
    for (const method of CALCULATION_METHODS) {
      const d = calculateDay('2026-12-05', { ...base, method }, DHAKA);
      const order = [d.fajr, d.sunrise, d.dhuhr, d.asr, d.maghrib, d.isha].map((x) => x.getTime());
      expect(order).toEqual([...order].sort((a, b) => a - b));
    }
  });

  it('computes the requested LOCAL date in the user time zone', () => {
    const d = calculateDay('2026-12-05', base, DHAKA);

    expect(localDateOf(d.dhuhr, 'Asia/Dhaka')).toBe('2026-12-05');
    expect(localDateOf(d.fajr, 'Asia/Dhaka')).toBe('2026-12-05');
    expect(localDateOf(d.isha, 'Asia/Dhaka')).toBe('2026-12-05');
    // Dhaka is UTC+6: Fajr on 5 Dec local falls on 4 Dec in UTC.
    expect(d.fajr.toISOString().slice(0, 10)).toBe('2026-12-04');
  });

  it('Hanafi Asr is later than Standard Asr; other times are unchanged', () => {
    const hanafi = calculateDay('2026-12-05', base, DHAKA);
    const standard = calculateDay('2026-12-05', { ...base, asrMethod: 'Standard' }, DHAKA);

    expect(hanafi.asr.getTime()).toBeGreaterThan(standard.asr.getTime());
    expect(hanafi.dhuhr.getTime()).toBe(standard.dhuhr.getTime());
    expect(hanafi.fajr.getTime()).toBe(standard.fajr.getTime());
  });

  it('a different method changes Fajr (Egyptian 19.5° is earlier than Karachi 18°)', () => {
    const karachi = calculateDay('2026-12-05', base, DHAKA);
    const egyptian = calculateDay('2026-12-05', { ...base, method: 'Egyptian' }, DHAKA);

    expect(egyptian.fajr.getTime()).toBeLessThan(karachi.fajr.getTime());
  });

  it('applies per-prayer minute adjustments', () => {
    const plain = calculateDay('2026-12-05', base, DHAKA);
    const adjusted = calculateDay('2026-12-05', { ...base, adjustments: { ...NO_ADJUSTMENTS, maghrib: 3, fajr: -2 } }, DHAKA);

    expect(adjusted.maghrib.getTime() - plain.maghrib.getTime()).toBe(3 * 60_000);
    expect(adjusted.fajr.getTime() - plain.fajr.getTime()).toBe(-2 * 60_000);
    expect(adjusted.isha.getTime()).toBe(plain.isha.getTime());
  });

  it('a different location changes the times', () => {
    const dhaka = calculateDay('2026-12-05', base, DHAKA);
    const sylhet = calculateDay('2026-12-05', base, { latitude: 24.8949, longitude: 91.8687 });

    expect(sylhet.dhuhr.getTime()).not.toBe(dhaka.dhuhr.getTime());
  });

  it('resolves the Automatic high-latitude rule to a concrete rule', () => {
    expect(calculateDay('2026-12-05', base, DHAKA).appliedHighLatitudeRule).toBe('MiddleOfTheNight');
    expect(calculateDay('2026-06-21', base, { latitude: 59.33, longitude: 18.07 }).appliedHighLatitudeRule).toBe('SeventhOfTheNight');
    expect(calculateDay('2026-12-05', { ...base, highLatitudeRule: 'TwilightAngle' }, DHAKA).appliedHighLatitudeRule).toBe('TwilightAngle');
  });

  it('method descriptions come from the library parameters', () => {
    expect(methodParameters('Karachi')).toEqual({ fajrAngle: 18, ishaAngle: 18, ishaIntervalMinutes: 0 });
    expect(methodParameters('UmmAlQura').ishaIntervalMinutes).toBe(90);
  });

  it('builds a server submission with every calculation input', () => {
    const config: PrayerConfiguration = {
      ...base,
      version: 3,
      location: { name: 'Dhaka, Bangladesh', ...DHAKA, timeZoneId: 'Asia/Dhaka' },
      updatedAtUtc: '2026-12-04T00:00:00Z',
    };
    const day = calculateDay('2026-12-05', config, DHAKA);

    expect(toSubmission(day, config, new Date('2026-12-04T12:00:00Z'))).toMatchObject({
      configurationVersion: 3,
      method: 'Karachi',
      asrMethod: 'Hanafi',
      appliedHighLatitudeRule: 'MiddleOfTheNight',
      latitude: 23.8103,
      timeZoneId: 'Asia/Dhaka',
      engine: `adhan-js ${ADHAN_VERSION}`,
      generatedAtUtc: '2026-12-04T12:00:00.000Z',
    });
  });

  it('finds the next prayer and reports none after Isha', () => {
    const d = calculateDay('2026-12-05', base, DHAKA);

    expect(nextPrayer(d, new Date(d.dhuhr.getTime() - 1000))?.prayer).toBe('Dhuhr');
    expect(nextPrayer(d, new Date(d.dhuhr.getTime() + 1000))?.prayer).toBe('Asr');
    expect(nextPrayer(d, new Date(d.isha.getTime() + 1000))).toBeNull();
  });
});

describe('time zone calendar helpers', () => {
  it('today in Dhaka changes at 18:00 UTC', () => {
    expect(todayIn('Asia/Dhaka', new Date('2026-12-04T17:59:59Z'))).toBe('2026-12-04');
    expect(todayIn('Asia/Dhaka', new Date('2026-12-04T18:00:00Z'))).toBe('2026-12-05');
    expect(todayIn('Asia/Dhaka', new Date('2026-12-31T18:30:00Z'))).toBe('2027-01-01');
  });

  it('date arithmetic handles month, year and leap boundaries', () => {
    expect(addDays('2026-12-31', 1)).toBe('2027-01-01');
    expect(addDays('2028-03-01', -1)).toBe('2028-02-29');
    expect(daysInMonth(2028, 2)).toBe(29);
    expect(daysInMonth(2026, 12)).toBe(31);
  });

  it('formats times in the user time zone, not the device time zone', () => {
    const instant = new Date('2026-12-05T05:52:00Z');

    expect(formatTime(instant, 'Asia/Dhaka', 'en')).toMatch(/11:52/);
    expect(formatTime(instant, 'Europe/London', 'en')).toMatch(/05:52|5:52/);
    expect(formatTime(instant, 'Asia/Dhaka', 'bn')).toMatch(/11:52/); // Western digits (Q7)
  });
});
