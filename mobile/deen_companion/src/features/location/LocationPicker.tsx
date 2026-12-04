import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { View } from 'react-native';

import type { LocationDto } from '../../core/api/types';
import { requestDeviceLocation } from '../../core/location/deviceLocation';
import { findPreset, LOCATION_PRESETS, presetToLocation } from '../../core/location/presets';
import { Button, FormError, Notice, OptionRow, TextField } from '../../core/ui';

/** Localised label for a stored location ("ঢাকা, বাংলাদেশ", "Current location", …). */
export function useLocationLabel() {
  const { t } = useTranslation();
  return (location: LocationDto | null | undefined): string => {
    if (!location) return '';
    const preset = findPreset(location);
    if (preset) return t('cities.cityCountry', { city: t(preset.nameKey), country: t('cities.bangladesh') });
    if (location.source === 'Device') return t('onboarding.deviceLocationName');
    return location.name;
  };
}

/** Parses a coordinate typed with either "." or "," as decimal separator. */
export function parseCoordinate(text: string, limit: 90 | 180): number | null {
  const value = Number(text.trim().replace(',', '.'));
  return text.trim() !== '' && Number.isFinite(value) && Math.abs(value) <= limit ? Math.round(value * 10_000) / 10_000 : null;
}

/** Manual entry of a place name and coordinates (Phase 4: user-configurable latitude/longitude). */
function ManualCoordinates({ onSubmit }: { onSubmit: (location: LocationDto) => void }) {
  const { t } = useTranslation();
  const [open, setOpen] = useState(false);
  const [name, setName] = useState('');
  const [lat, setLat] = useState('');
  const [lon, setLon] = useState('');
  const [error, setError] = useState(false);

  if (!open) {
    return <Button testID="manual-coordinates-open" variant="ghost" icon="create-outline" label={t('prayer.coordinates')} onPress={() => setOpen(true)} />;
  }

  const submit = () => {
    const latitude = parseCoordinate(lat, 90);
    const longitude = parseCoordinate(lon, 180);
    if (latitude === null || longitude === null || !name.trim()) {
      setError(true);
      return;
    }
    setError(false);
    setOpen(false);
    onSubmit({ name: name.trim().slice(0, 100), latitude, longitude, source: 'Manual' });
  };

  return (
    <View style={{ gap: 8 }} testID="manual-coordinates">
      <FormError message={error ? t('prayer.coordinatesInvalid') : null} />
      <TextField testID="manual-name" label={t('prayer.placeName')} value={name} onChangeText={setName} maxLength={100} />
      <TextField testID="manual-latitude" label={t('prayer.latitude')} value={lat} onChangeText={setLat} keyboardType="numbers-and-punctuation" inputMode="decimal" />
      <TextField testID="manual-longitude" label={t('prayer.longitude')} value={lon} onChangeText={setLon} keyboardType="numbers-and-punctuation" inputMode="decimal" />
      <Button testID="manual-coordinates-use" label={t('prayer.useCoordinates')} onPress={submit} />
    </View>
  );
}

/**
 * Choose a city from the list or (optionally) the device location. Location
 * permission is requested only when the user taps the button; if it is denied
 * the picker explains that and the city list keeps working.
 */
export function LocationPicker({ value, onChange }: { value: LocationDto; onChange: (location: LocationDto) => void }) {
  const { t } = useTranslation();
  const [locating, setLocating] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);
  const [deviceLocation, setDeviceLocation] = useState<LocationDto | null>(value.source === 'Device' ? value : null);

  const locateDevice = async () => {
    setLocating(true);
    setNotice(null);
    const result = await requestDeviceLocation();
    setLocating(false);
    if (result.status === 'granted') {
      const location: LocationDto = {
        name: 'Current location',
        latitude: result.latitude,
        longitude: result.longitude,
        source: 'Device',
      };
      setDeviceLocation(location);
      onChange(location);
    } else {
      setNotice(t(result.status === 'denied' ? 'onboarding.locationDenied' : 'onboarding.locationUnavailable'));
    }
  };

  const selectedPresetId = value.source === 'Device' ? null : findPreset(value)?.id;

  return (
    <View style={{ gap: 8 }}>
      <Button
        testID="use-device-location"
        variant="secondary"
        icon="locate-outline"
        label={locating ? t('onboarding.locating') : t('onboarding.useDeviceLocation')}
        busy={locating}
        onPress={() => void locateDevice()}
      />
      {notice ? <Notice message={notice} testID="location-notice" /> : null}
      <View accessibilityRole="radiogroup" style={{ gap: 8 }}>
        {deviceLocation ? (
          <OptionRow
            testID="location-device"
            title={t('onboarding.deviceLocationName')}
            description={t('onboarding.deviceLocationDetail', {
              latitude: deviceLocation.latitude.toFixed(4),
              longitude: deviceLocation.longitude.toFixed(4),
            })}
            selected={value.source === 'Device'}
            onPress={() => onChange(deviceLocation)}
          />
        ) : null}
        {LOCATION_PRESETS.map((preset) => (
          <OptionRow
            key={preset.id}
            testID={`location-${preset.id}`}
            title={t(preset.nameKey)}
            description={t('cities.bangladesh')}
            selected={selectedPresetId === preset.id}
            onPress={() => onChange(presetToLocation(preset))}
          />
        ))}
        {value.source === 'Manual' ? (
          <OptionRow
            testID="location-manual"
            title={value.name}
            description={`${value.latitude.toFixed(4)}, ${value.longitude.toFixed(4)}`}
            selected
            onPress={() => onChange(value)}
          />
        ) : null}
      </View>
      <ManualCoordinates onSubmit={onChange} />
    </View>
  );
}
