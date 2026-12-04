import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { View } from 'react-native';

import { CALCULATION_METHODS } from '../../core/prayer/calculator';
import { useSavePrayerConfiguration } from '../../core/prayer/hooks';
import {
  NO_ADJUSTMENTS,
  type AsrMethod,
  type CalculationMethodName,
  type HighLatitudeRuleName,
  type PrayerAdjustments,
  type PrayerConfiguration,
} from '../../core/prayer/types';
import { useAppTheme } from '../../core/theme/useAppTheme';
import { AppText, Button, Card, FormError, OptionRow, Section, Stepper } from '../../core/ui';
import { HIGH_LATITUDE_RULES, usePrayerLabels } from './labels';

const ADJUSTED: { key: keyof PrayerAdjustments; prayer: 'Fajr' | 'Sunrise' | 'Dhuhr' | 'Asr' | 'Maghrib' | 'Isha' }[] = [
  { key: 'fajr', prayer: 'Fajr' },
  { key: 'sunrise', prayer: 'Sunrise' },
  { key: 'dhuhr', prayer: 'Dhuhr' },
  { key: 'asr', prayer: 'Asr' },
  { key: 'maghrib', prayer: 'Maghrib' },
  { key: 'isha', prayer: 'Isha' },
];

/**
 * Calculation settings. In "setup" mode nothing is pre-selected: the user
 * must choose a method and an Asr time before saving (no default, D-043).
 */
export function PrayerSettingsForm(props: { mode: 'setup' | 'full'; initial: PrayerConfiguration | null; onSaved: () => void }) {
  const { mode, initial, onSaved } = props;
  const { t } = useTranslation();
  const theme = useAppTheme();
  const labels = usePrayerLabels();
  const save = useSavePrayerConfiguration();

  const [method, setMethod] = useState<CalculationMethodName | null>(initial?.method ?? null);
  const [asr, setAsr] = useState<AsrMethod | null>(initial?.asrMethod ?? null);
  const [rule, setRule] = useState<HighLatitudeRuleName>(initial?.highLatitudeRule ?? 'Automatic');
  const [adjustments, setAdjustments] = useState<PrayerAdjustments>(initial?.adjustments ?? NO_ADJUSTMENTS);

  const ready = !!method && !!asr;
  const submit = () => {
    if (!method || !asr) return;
    save.mutate({ method, asrMethod: asr, highLatitudeRule: rule, adjustments }, { onSuccess: onSaved });
  };

  return (
    <View style={{ gap: theme.spacing(2) }}>
      <FormError message={save.isError ? t('prayer.saveError') : null} />

      <Section title={t('prayer.method')}>
        <View accessibilityRole="radiogroup" style={{ gap: theme.spacing(1) }}>
          {CALCULATION_METHODS.map((m) => (
            <OptionRow
              key={m}
              testID={`method-${m}`}
              title={labels.methodName(m)}
              description={labels.methodDetail(m)}
              selected={method === m}
              onPress={() => setMethod(m)}
            />
          ))}
        </View>
      </Section>

      <Section title={t('prayer.asr')}>
        <View accessibilityRole="radiogroup" style={{ gap: theme.spacing(1) }}>
          {(['Standard', 'Hanafi'] as const).map((a) => (
            <OptionRow key={a} testID={`asr-${a}`} title={labels.asr(a)} selected={asr === a} onPress={() => setAsr(a)} />
          ))}
        </View>
      </Section>

      {mode === 'full' ? (
        <>
          <Section title={t('prayer.highLatitude')}>
            <View accessibilityRole="radiogroup" style={{ gap: theme.spacing(1) }}>
              {HIGH_LATITUDE_RULES.map(({ rule: r, labelKey }) => (
                <OptionRow key={r} testID={`rule-${r}`} title={t(labelKey)} selected={rule === r} onPress={() => setRule(r)} />
              ))}
            </View>
          </Section>

          <Section title={t('prayer.adjustments')}>
            <AppText variant="caption" tone="muted">
              {t('prayer.adjustmentsHint')}
            </AppText>
            <Card>
              {ADJUSTED.map(({ key, prayer }) => (
                <View key={key} style={{ gap: theme.spacing(0.5) }}>
                  <AppText variant="label">{labels.prayer(prayer)}</AppText>
                  <Stepper
                    testID={`adjust-${key}`}
                    label={labels.prayer(prayer)}
                    value={adjustments[key]}
                    min={-30}
                    max={30}
                    onChange={(value) => setAdjustments({ ...adjustments, [key]: value })}
                    formatValue={(n) => t('prayer.adjustmentValue', { count: n > 0 ? `+${n}` : n })}
                    decreaseLabel={t('common.decrease')}
                    increaseLabel={t('common.increase')}
                  />
                </View>
              ))}
            </Card>
          </Section>
        </>
      ) : null}

      {!ready ? (
        <AppText variant="caption" tone="muted" testID="prayer-choose-both">
          {t('prayer.chooseBoth')}
        </AppText>
      ) : null}
      <Button testID="prayer-settings-save" label={save.isPending ? t('common.saving') : t('prayer.save')} busy={save.isPending} disabled={!ready} onPress={submit} />
    </View>
  );
}
