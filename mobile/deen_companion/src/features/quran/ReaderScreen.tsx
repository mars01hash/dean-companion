import { router, useLocalSearchParams } from 'expo-router';
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { FlatList, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';

import { useBookmarks, useReadingSession, useSurah, useToggleBookmark, useTranslationLanguages } from '../../core/quran/hooks';
import { QURAN_FONT_SIZES, TRANSLATION_FONT_SIZES, useReaderSettings } from '../../core/quran/readerSettings';
import type { Ayah, TranslationItem } from '../../core/quran/types';
import { useAppTheme } from '../../core/theme/useAppTheme';
import { AppText, Button, Card, Chip, ChipRow, ErrorState, LoadingState, Notice, ScreenHeader, Section, Stepper, TextField } from '../../core/ui';
import { AyahItem, FixtureBanner } from './QuranParts';

const TRANSLATION_OPTIONS = ['en', 'bn'] as const;

/** Surah reader: verbatim Arabic (Quran font, RTL) with chosen translations, bookmarks and reading tracking. */
export function ReaderScreen() {
  const { t } = useTranslation();
  const theme = useAppTheme();
  const params = useLocalSearchParams<{ surah: string; ayah?: string }>();
  const surahNumber = Number(params.surah);
  const surah = useSurah(surahNumber);
  const bookmarks = useBookmarks();
  const toggle = useToggleBookmark();
  const languages = useTranslationLanguages();
  const settings = useReaderSettings();
  const track = useReadingSession(surahNumber);
  const listRef = useRef<FlatList<Ayah>>(null);
  const [showSettings, setShowSettings] = useState(false);
  const [goTo, setGoTo] = useState('');

  // FlatList needs a stable viewability callback; it forwards to the latest tracker.
  const trackRef = useRef(track);
  useEffect(() => {
    trackRef.current = track;
  }, [track]);
  const onViewable = useCallback(({ viewableItems }: { viewableItems: { item?: Ayah | null }[] }) => {
    trackRef.current(viewableItems.map((v) => v.item?.ayah).filter((n): n is number => typeof n === 'number'));
  }, []);

  const data = surah.data?.data;
  const scrollTo = (ayah: number) => {
    if (!data) return;
    const index = Math.min(Math.max(ayah, 1), data.ayahs.length) - 1;
    listRef.current?.scrollToIndex({ index, animated: true, viewPosition: 0 });
  };

  // Open at a requested ayah (continue reading, bookmarks).
  const initialAyah = Number(params.ayah ?? '1');
  const ayahCount = data?.ayahs.length ?? 0;
  // The passage the reader opens at counts as shown (visibility events follow as the user scrolls).
  useEffect(() => {
    if (ayahCount > 0) trackRef.current([Math.min(Math.max(initialAyah, 1), ayahCount)]);
  }, [ayahCount, initialAyah]);
  useEffect(() => {
    if (ayahCount === 0 || initialAyah <= 1) return undefined;
    const index = Math.min(initialAyah, ayahCount) - 1;
    const id = setTimeout(() => listRef.current?.scrollToIndex({ index, animated: false, viewPosition: 0 }), 50);
    return () => clearTimeout(id);
  }, [ayahCount, initialAyah]);

  const translationsByAyah = useMemo(() => {
    const map = new Map<number, Map<string, TranslationItem>>();
    for (const block of data?.translations ?? []) {
      for (const item of block.items) {
        if (!map.has(item.ayah)) map.set(item.ayah, new Map());
        map.get(item.ayah)!.set(block.source.contentVersionId, item);
      }
    }
    return map;
  }, [data]);

  const header = (
    <View style={{ gap: theme.spacing(1.5), paddingBottom: theme.spacing(1) }}>
      <ScreenHeader title={data ? `${data.surah.number}. ${data.surah.transliteratedName}` : t('quran.title')} backLabel={t('common.back')} onBack={() => router.back()} />
      {data ? (
        <>
          {data.text.isFixture ? <FixtureBanner /> : null}
          <AppText testID="reader-surah-arabic" script="quran" align="center" style={{ fontSize: 32, lineHeight: 64 }}>
            {data.surah.arabicName}
          </AppText>
          <AppText align="center" tone="muted">
            {`${data.surah.englishName} · ${t(`quran.${data.surah.revelationType}`)} · ${t('quran.ayahs', { count: data.surah.ayahCount })}`}
          </AppText>
          {surah.data?.fromCache ? <Notice testID="reader-offline" message={t('quran.offlineCopy')} /> : null}
          <Button testID="reader-settings-toggle" variant="ghost" icon="options-outline" label={t('quran.settings')} onPress={() => setShowSettings(!showSettings)} />
          {showSettings ? (
            <Card testID="reader-settings">
              <Section title={t('quran.arabicSize')}>
                <Stepper
                  testID="quran-font"
                  label={t('quran.arabicSize')}
                  value={settings.quranFontSize}
                  min={QURAN_FONT_SIZES.min}
                  max={QURAN_FONT_SIZES.max}
                  step={QURAN_FONT_SIZES.step}
                  onChange={settings.setQuranFontSize}
                  decreaseLabel={t('quran.smaller')}
                  increaseLabel={t('quran.larger')}
                />
              </Section>
              <Section title={t('quran.translationSize')}>
                <Stepper
                  testID="translation-font"
                  label={t('quran.translationSize')}
                  value={settings.translationFontSize}
                  min={TRANSLATION_FONT_SIZES.min}
                  max={TRANSLATION_FONT_SIZES.max}
                  step={TRANSLATION_FONT_SIZES.step}
                  onChange={settings.setTranslationFontSize}
                  decreaseLabel={t('quran.smaller')}
                  increaseLabel={t('quran.larger')}
                />
              </Section>
              <Section title={t('quran.translation')}>
                <ChipRow label={t('quran.translation')}>
                  {TRANSLATION_OPTIONS.map((lang) => (
                    <Chip
                      key={lang}
                      testID={`translation-toggle-${lang}`}
                      label={lang === 'bn' ? 'বাংলা' : 'English'}
                      selected={languages.includes(lang)}
                      onPress={() => settings.setTranslationLanguages(languages.includes(lang) ? languages.filter((l) => l !== lang) : [...languages, lang])}
                    />
                  ))}
                  <Chip testID="translation-toggle-none" label={t('quran.arabicOnly')} selected={languages.length === 0} onPress={() => settings.setTranslationLanguages([])} />
                </ChipRow>
              </Section>
            </Card>
          ) : null}
          <View style={{ flexDirection: 'row', alignItems: 'flex-end', gap: theme.spacing(1) }}>
            <View style={{ flex: 1 }}>
              <TextField testID="go-to-ayah" label={t('quran.goToAyah')} value={goTo} onChangeText={setGoTo} keyboardType="number-pad" inputMode="numeric" />
            </View>
            <Button testID="go-to-ayah-submit" fullWidth={false} label={t('quran.go')} onPress={() => scrollTo(Number(goTo))} disabled={!Number(goTo)} />
          </View>
        </>
      ) : null}
    </View>
  );

  const footer = data ? (
    <View style={{ gap: theme.spacing(1.5), paddingVertical: theme.spacing(3) }}>
      <Button
        testID="reader-quiz"
        icon="help-circle-outline"
        label={t('quiz.quizYourself')}
        onPress={() => router.push({ pathname: '/quiz/new', params: { surah: String(data.surah.number), from: String(initialAyah) } })}
      />
      <View style={{ flexDirection: 'row', gap: theme.spacing(1) }}>
        {data.surah.number > 1 ? (
          <View style={{ flex: 1 }}>
            <Button testID="prev-surah" variant="secondary" label={t('quran.prevSurah')} onPress={() => router.replace({ pathname: '/read/[surah]', params: { surah: String(data.surah.number - 1) } })} />
          </View>
        ) : null}
        {data.surah.number < 114 ? (
          <View style={{ flex: 1 }}>
            <Button testID="next-surah" variant="secondary" label={t('quran.nextSurah')} onPress={() => router.replace({ pathname: '/read/[surah]', params: { surah: String(data.surah.number + 1) } })} />
          </View>
        ) : null}
      </View>
      <Card testID="reader-attribution">
        <AppText variant="label" tone="muted">
          {t('quran.attribution')}
        </AppText>
        <AppText variant="caption">{data.text.attribution}</AppText>
        {data.translations.map((block) => (
          <AppText key={block.source.contentVersionId} variant="caption" testID={`reader-attribution-${block.source.language}`}>
            {block.source.attribution}
          </AppText>
        ))}
        <Button variant="ghost" fullWidth={false} label={t('quran.sources')} onPress={() => router.push('/read/sources')} />
      </Card>
      <AppText variant="caption" tone="muted" testID="reading-note">
        {t('quran.readingNote')}
      </AppText>
    </View>
  ) : undefined;

  return (
    <SafeAreaView edges={['top', 'left', 'right']} style={{ flex: 1, backgroundColor: theme.colors.background }} testID="reader-screen">
      {surah.isPending ? (
        <View style={{ padding: theme.spacing(3) }}>
          {header}
          <LoadingState label={t('common.loading')} />
        </View>
      ) : surah.isError || !data ? (
        <View style={{ padding: theme.spacing(3) }}>
          {header}
          <ErrorState title={t('quran.loadError')} retryLabel={t('common.retry')} onRetry={() => void surah.refetch()} />
        </View>
      ) : (
        <FlatList
          ref={listRef}
          data={data.ayahs}
          keyExtractor={(a) => a.reference}
          ListHeaderComponent={header}
          ListFooterComponent={footer}
          contentContainerStyle={{ paddingHorizontal: theme.spacing(3), width: '100%', maxWidth: 760, alignSelf: 'center' }}
          initialNumToRender={Math.max(12, initialAyah + 3)}
          onViewableItemsChanged={onViewable}
          viewabilityConfig={{ itemVisiblePercentThreshold: 50 }}
          onScrollToIndexFailed={(info) => {
            listRef.current?.scrollToOffset({ offset: info.averageItemLength * info.index, animated: false });
            setTimeout(() => listRef.current?.scrollToIndex({ index: info.index, animated: false }), 100);
          }}
          renderItem={({ item }) => (
            <AyahItem
              ayah={item}
              quranFontSize={settings.quranFontSize}
              translationFontSize={settings.translationFontSize}
              translations={data.translations.map((block) => ({
                source: block.source,
                item: translationsByAyah.get(item.ayah)?.get(block.source.contentVersionId),
              }))}
              bookmark={bookmarks.data?.find((b) => b.surah === item.surah && b.ayah === item.ayah)}
              onToggleBookmark={() =>
                toggle.mutate({ surah: item.surah, ayah: item.ayah, existing: bookmarks.data?.find((b) => b.surah === item.surah && b.ayah === item.ayah) })
              }
            />
          )}
        />
      )}
    </SafeAreaView>
  );
}
