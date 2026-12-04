import { useTranslation } from 'react-i18next';

import { METHOD_NAMES, methodParameters, type TimedPrayer } from '../../core/prayer/calculator';
import type { AsrMethod, CalculationMethodName, HighLatitudeRuleName, PrayerStatus } from '../../core/prayer/types';

export const MARKABLE_STATUSES: PrayerStatus[] = ['Completed', 'CompletedLate', 'Missed', 'Excused'];

export const HIGH_LATITUDE_RULES: { rule: HighLatitudeRuleName; labelKey: string }[] = [
  { rule: 'Automatic', labelKey: 'prayer.ruleAutomatic' },
  { rule: 'MiddleOfTheNight', labelKey: 'prayer.ruleMiddle' },
  { rule: 'SeventhOfTheNight', labelKey: 'prayer.ruleSeventh' },
  { rule: 'TwilightAngle', labelKey: 'prayer.ruleTwilight' },
];

export function usePrayerLabels() {
  const { t } = useTranslation();
  return {
    prayer: (name: TimedPrayer) => t(`prayers.${name}`),
    status: (status: PrayerStatus) => t(`prayerStatus.${status}`),
    asr: (method: AsrMethod) => t(method === 'Hanafi' ? 'prayer.asrHanafi' : 'prayer.asrStandard'),
    methodName: (method: CalculationMethodName) => METHOD_NAMES[method],
    /** Angles/interval come from the calculation library itself. */
    methodDetail: (method: CalculationMethodName) => {
      const p = methodParameters(method);
      return p.ishaIntervalMinutes > 0
        ? t('prayer.methodInterval', { fajr: p.fajrAngle, minutes: p.ishaIntervalMinutes })
        : t('prayer.methodAngles', { fajr: p.fajrAngle, isha: p.ishaAngle });
    },
  };
}
