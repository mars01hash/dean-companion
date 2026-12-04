import Ionicons from '@expo/vector-icons/Ionicons';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Pressable, View } from 'react-native';

import type { Ayah, Bookmark, ContentSource, TranslationItem } from '../../core/quran/types';
import { scriptForLanguage } from '../../core/theme/fonts';
import { useAppTheme } from '../../core/theme/useAppTheme';
import { AppText } from '../../core/ui';

/** Shown whenever content comes from a test fixture: never presented as real Quran text. */
export function FixtureBanner() {
  const { t } = useTranslation();
  const theme = useAppTheme();
  return (
    <View testID="fixture-banner" accessibilityRole="alert" style={{ backgroundColor: theme.colors.dangerSoft, padding: theme.spacing(1.5), borderRadius: theme.radius.sm }}>
      <AppText weight="bold" tone="danger" align="center">
        {t('quran.fixtureBanner')}
      </AppText>
    </View>
  );
}

/** One ayah: verbatim Arabic in the Quran font (RTL), its number, bookmark toggle and translations. */
export function AyahItem(props: {
  ayah: Ayah;
  translations: { source: ContentSource; item: TranslationItem | undefined }[];
  quranFontSize: number;
  translationFontSize: number;
  bookmark: Bookmark | undefined;
  onToggleBookmark: () => void;
}) {
  const { ayah, translations, quranFontSize, translationFontSize, bookmark, onToggleBookmark } = props;
  const { t } = useTranslation();
  const theme = useAppTheme();

  return (
    <View testID={`ayah-${ayah.reference}`} style={{ paddingVertical: theme.spacing(2), borderBottomWidth: 1, borderBottomColor: theme.colors.border, gap: theme.spacing(1) }}>
      {ayah.bismillah ? (
        <AppText testID={`bismillah-${ayah.surah}`} script="quran" align="center" style={{ fontSize: quranFontSize, lineHeight: Math.round(quranFontSize * 2.1) }}>
          {ayah.bismillah}
        </AppText>
      ) : null}

      <View style={{ flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' }}>
        <View
          accessibilityLabel={t('quran.ayahLabel', { n: ayah.ayah })}
          style={{ minWidth: 34, height: 34, borderRadius: 17, borderWidth: 1, borderColor: theme.colors.accent, alignItems: 'center', justifyContent: 'center', paddingHorizontal: 6 }}
        >
          <AppText variant="caption" testID={`ayah-${ayah.reference}-number`}>
            {ayah.reference}
          </AppText>
        </View>
        <Pressable
          testID={`bookmark-${ayah.reference}`}
          onPress={onToggleBookmark}
          accessibilityRole="button"
          accessibilityLabel={bookmark ? t('quran.removeBookmark', { ref: ayah.reference }) : t('quran.bookmark', { ref: ayah.reference })}
          accessibilityState={{ selected: !!bookmark }}
          style={{ width: theme.touchTarget, height: theme.touchTarget, alignItems: 'center', justifyContent: 'center' }}
        >
          <Ionicons name={bookmark ? 'bookmark' : 'bookmark-outline'} size={22} color={theme.colors.primary} />
        </Pressable>
      </View>

      {/* Arabic text exactly as provided by the source; always right-to-left. */}
      <AppText
        testID={`ayah-${ayah.reference}-text`}
        script="quran"
        align="right"
        selectable
        style={{ fontSize: quranFontSize, lineHeight: Math.round(quranFontSize * 2.1), writingDirection: 'rtl' }}
      >
        {ayah.text}
      </AppText>

      {translations.map(({ source, item }) =>
        item ? <TranslationText key={source.contentVersionId} source={source} item={item} fontSize={translationFontSize} /> : null,
      )}
    </View>
  );
}

function TranslationText({ source, item, fontSize }: { source: ContentSource; item: TranslationItem; fontSize: number }) {
  const { t } = useTranslation();
  const theme = useAppTheme();
  const [showNotes, setShowNotes] = useState(false);
  const script = scriptForLanguage(source.language === 'bn' ? 'bn' : 'en');
  const testID = `translation-${source.language}-${item.surah}:${item.ayah}`;

  return (
    <View style={{ gap: 4 }}>
      <AppText testID={testID} script={script} selectable style={{ fontSize, lineHeight: Math.round(fontSize * (script === 'bengali' ? 1.7 : 1.5)) }}>
        {item.text}
      </AppText>
      {item.footnotes ? (
        <>
          <Pressable testID={`${testID}-notes-toggle`} onPress={() => setShowNotes(!showNotes)} accessibilityRole="button" style={{ minHeight: 32, justifyContent: 'center' }}>
            <AppText variant="caption" tone="primary">
              {showNotes ? t('quran.hideNotes') : t('quran.notes')}
            </AppText>
          </Pressable>
          {showNotes ? (
            <AppText testID={`${testID}-notes`} variant="caption" tone="muted" script={script} style={{ paddingStart: theme.spacing(1) }}>
              {item.footnotes}
            </AppText>
          ) : null}
        </>
      ) : null}
    </View>
  );
}
