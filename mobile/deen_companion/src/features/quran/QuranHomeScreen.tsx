import Ionicons from '@expo/vector-icons/Ionicons';
import { router } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { Pressable, View } from 'react-native';

import { useDownloadedSurahs, useLatestReadingSession, useSurahList } from '../../core/quran/hooks';
import { useReaderSettings } from '../../core/quran/readerSettings';
import type { Surah } from '../../core/quran/types';
import { useAppTheme } from '../../core/theme/useAppTheme';
import { AppText, Button, Card, EmptyState, ErrorState, LoadingState, Notice, Screen } from '../../core/ui';
import { FixtureBanner } from './QuranParts';

/** Quran tab: continue reading, bookmarks, and the list of surahs. */
export function QuranHomeScreen() {
  const { t } = useTranslation();
  const theme = useAppTheme();
  const list = useSurahList();
  const latest = useLatestReadingSession();
  const downloaded = useDownloadedSurahs();
  const localPosition = useReaderSettings((s) => s.lastPosition);

  const surahs = list.data?.data.surahs ?? [];
  const position = latest.data ? { surah: latest.data.endSurah, ayah: latest.data.endAyah } : localPosition;
  const positionSurah = position ? surahs.find((s) => s.number === position.surah) : undefined;

  return (
    <Screen testID="quran-screen">
      <AppText variant="title">{t('quran.title')}</AppText>

      {list.isPending ? (
        <LoadingState label={t('common.loading')} />
      ) : list.isError ? (
        <ErrorState title={t('quran.noText')} message={t('quran.loadError')} retryLabel={t('common.retry')} onRetry={() => void list.refetch()} />
      ) : (
        <>
          {list.data.data.text.isFixture ? <FixtureBanner /> : null}
          {list.data.fromCache ? <Notice testID="quran-list-offline" message={t('quran.listOffline')} /> : null}

          {position && positionSurah ? (
            <Card tone="soft" testID="continue-reading">
              <AppText variant="label" tone="muted">
                {t('quran.continue')}
              </AppText>
              <AppText weight="semibold">{t('quran.continueAt', { surah: `${positionSurah.number}. ${positionSurah.transliteratedName}`, ayah: position.ayah })}</AppText>
              <Button
                testID="continue-reading-open"
                icon="book-outline"
                label={t('quran.continue')}
                onPress={() => router.push({ pathname: '/read/[surah]', params: { surah: String(position.surah), ayah: String(position.ayah) } })}
              />
            </Card>
          ) : null}

          <View style={{ flexDirection: 'row', gap: theme.spacing(1) }}>
            <View style={{ flex: 1 }}>
              <Button testID="open-bookmarks" variant="secondary" icon="bookmark-outline" label={t('quran.bookmarks')} onPress={() => router.push('/read/bookmarks')} />
            </View>
            <View style={{ flex: 1 }}>
              <Button testID="open-sources" variant="secondary" icon="information-circle-outline" label={t('quran.attribution')} onPress={() => router.push('/read/sources')} />
            </View>
          </View>
          <Button testID="open-quizzes" variant="secondary" icon="help-circle-outline" label={t('quran.quizzes')} onPress={() => router.push('/quiz/history')} />

          {surahs.length === 0 ? (
            <EmptyState icon="book-outline" title={t('quran.title')} message={t('quran.noText')} />
          ) : (
            <View accessibilityRole="list" style={{ gap: theme.spacing(1) }}>
              {surahs.map((surah) => (
                <SurahRow key={surah.number} surah={surah} saved={downloaded.data?.has(surah.number) ?? false} />
              ))}
            </View>
          )}

          <AppText variant="caption" tone="muted" testID="quran-text-attribution">
            {list.data.data.text.attribution}
          </AppText>
        </>
      )}
    </Screen>
  );
}

function SurahRow({ surah, saved }: { surah: Surah; saved: boolean }) {
  const { t } = useTranslation();
  const theme = useAppTheme();
  return (
    <Pressable
      testID={`surah-${surah.number}`}
      onPress={() => router.push({ pathname: '/read/[surah]', params: { surah: String(surah.number) } })}
      accessibilityRole="button"
      accessibilityLabel={`${surah.number}. ${surah.transliteratedName}, ${surah.englishName}, ${t('quran.ayahs', { count: surah.ayahCount })}`}
      style={({ pressed }) => ({
        flexDirection: 'row',
        alignItems: 'center',
        gap: theme.spacing(1.5),
        padding: theme.spacing(1.5),
        borderRadius: theme.radius.sm,
        borderWidth: 1,
        borderColor: theme.colors.border,
        backgroundColor: theme.colors.surface,
        opacity: pressed ? 0.85 : 1,
      })}
    >
      <View style={{ width: 36, height: 36, borderRadius: 18, backgroundColor: theme.colors.primarySoft, alignItems: 'center', justifyContent: 'center' }}>
        <AppText variant="label" tone="primary">
          {String(surah.number)}
        </AppText>
      </View>
      <View style={{ flex: 1 }}>
        <AppText weight="semibold">{surah.transliteratedName}</AppText>
        <AppText variant="caption" tone="muted">
          {`${surah.englishName} · ${t(`quran.${surah.revelationType}`)} · ${t('quran.ayahs', { count: surah.ayahCount })}`}
        </AppText>
      </View>
      {saved ? (
        <Ionicons
          testID={`surah-${surah.number}-saved`}
          name="cloud-done-outline"
          size={18}
          color={theme.colors.success}
          accessibilityLabel={t('quran.downloaded')}
        />
      ) : null}
      <AppText script="quran" style={{ fontSize: 22, lineHeight: 40 }}>
        {surah.arabicName}
      </AppText>
    </Pressable>
  );
}
