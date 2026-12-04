import Ionicons from '@expo/vector-icons/Ionicons';
import { router } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { Linking, Pressable, View } from 'react-native';

import { useBookmarks, useQuranSources, useSurahList, useToggleBookmark } from '../../core/quran/hooks';
import type { ContentSource } from '../../core/quran/types';
import { useAppTheme } from '../../core/theme/useAppTheme';
import { AppText, Button, Card, EmptyState, ErrorState, LoadingState, Notice, Screen, ScreenHeader } from '../../core/ui';
import { FixtureBanner } from './QuranParts';

export function BookmarksScreen() {
  const { t } = useTranslation();
  const theme = useAppTheme();
  const bookmarks = useBookmarks();
  const list = useSurahList();
  const toggle = useToggleBookmark();
  const nameOf = (n: number) => list.data?.data.surahs.find((s) => s.number === n)?.transliteratedName ?? String(n);

  return (
    <Screen testID="bookmarks-screen">
      <ScreenHeader title={t('quran.bookmarks')} backLabel={t('common.back')} onBack={() => router.back()} />
      {bookmarks.isPending ? (
        <LoadingState label={t('common.loading')} />
      ) : bookmarks.isError ? (
        <ErrorState title={t('quran.loadError')} retryLabel={t('common.retry')} onRetry={() => void bookmarks.refetch()} />
      ) : bookmarks.data.length === 0 ? (
        <EmptyState icon="bookmark-outline" title={t('quran.bookmarks')} message={t('quran.noBookmarks')} />
      ) : (
        bookmarks.data.map((b) => (
          <View
            key={b.id}
            testID={`bookmark-row-${b.reference}`}
            style={{ flexDirection: 'row', alignItems: 'center', gap: theme.spacing(1), borderBottomWidth: 1, borderBottomColor: theme.colors.border, paddingVertical: theme.spacing(1) }}
          >
            <Pressable
              style={{ flex: 1, minHeight: theme.touchTarget, justifyContent: 'center' }}
              accessibilityRole="button"
              onPress={() => router.push({ pathname: '/read/[surah]', params: { surah: String(b.surah), ayah: String(b.ayah) } })}
            >
              <AppText weight="semibold">{`${nameOf(b.surah)} ${b.reference}`}</AppText>
              {b.note ? (
                <AppText variant="caption" tone="muted">
                  {b.note}
                </AppText>
              ) : null}
            </Pressable>
            <Pressable
              testID={`bookmark-remove-${b.reference}`}
              accessibilityRole="button"
              accessibilityLabel={t('quran.removeBookmark', { ref: b.reference })}
              onPress={() => toggle.mutate({ surah: b.surah, ayah: b.ayah, existing: b })}
              style={{ width: theme.touchTarget, height: theme.touchTarget, alignItems: 'center', justifyContent: 'center' }}
            >
              <Ionicons name="trash-outline" size={20} color={theme.colors.danger} />
            </Pressable>
          </View>
        ))
      )}
    </Screen>
  );
}

/** Every source with its licence, version, attribution and the publisher's notice, unchanged. */
export function SourcesScreen() {
  const { t } = useTranslation();
  const sources = useQuranSources();

  return (
    <Screen testID="sources-screen">
      <ScreenHeader title={t('quran.sources')} backLabel={t('common.back')} onBack={() => router.back()} />
      {sources.isPending ? (
        <LoadingState label={t('common.loading')} />
      ) : sources.isError ? (
        <ErrorState title={t('quran.loadError')} retryLabel={t('common.retry')} onRetry={() => void sources.refetch()} />
      ) : (
        <>
          {sources.data.text ? <SourceCard source={sources.data.text} /> : <Notice message={t('quran.noText')} />}
          {sources.data.translations.map((s) => (
            <SourceCard key={s.contentVersionId} source={s} />
          ))}
          <Notice testID="no-tafsir" message={t('quran.noTafsir')} />
        </>
      )}
    </Screen>
  );
}

function SourceCard({ source }: { source: ContentSource }) {
  const { t } = useTranslation();
  const row = (label: string, value: string) => (
    <View style={{ gap: 2 }}>
      <AppText variant="caption" tone="muted">
        {label}
      </AppText>
      <AppText variant="caption" selectable>
        {value}
      </AppText>
    </View>
  );
  return (
    <Card testID={`source-${source.sourceKey}`}>
      {source.isFixture ? <FixtureBanner /> : null}
      <AppText weight="semibold">{source.name}</AppText>
      <AppText variant="caption">{source.attribution}</AppText>
      {row(t('quran.provider'), source.provider)}
      {row(t('quran.version'), `${source.version} · ${source.edition}`)}
      {row(t('quran.license'), source.license)}
      <Button variant="ghost" fullWidth={false} label={source.licenseUrl} onPress={() => void Linking.openURL(source.licenseUrl)} />
      {source.updatesUrl ? (
        <Button variant="ghost" fullWidth={false} label={t('quran.updates')} onPress={() => void Linking.openURL(source.updatesUrl!)} />
      ) : null}
      <AppText variant="caption" tone="muted">
        {t('quran.notice')}
      </AppText>
      {/* Required by the publishers' terms: their notice is reproduced exactly. */}
      <AppText testID={`notice-${source.sourceKey}`} variant="caption" selectable style={{ fontFamily: 'monospace' }}>
        {source.notice}
      </AppText>
    </Card>
  );
}
