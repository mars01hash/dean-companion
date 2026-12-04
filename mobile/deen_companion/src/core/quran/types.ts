/** DTOs mirroring DeenCompanion.Modules.Quran. */
export interface ContentSource {
  contentVersionId: string;
  contentType: 'QuranText' | 'QuranTranslation' | 'QuranTafsir';
  sourceKey: string;
  name: string;
  provider: string;
  edition: string;
  version: string;
  language: string;
  license: string;
  licenseUrl: string;
  attribution: string;
  sourceUrl: string;
  updatesUrl: string | null;
  notice: string;
  isFixture: boolean;
  importedAtUtc: string;
}

export interface QuranSources {
  text: ContentSource | null;
  translations: ContentSource[];
  tafsir: ContentSource[];
}

export interface Surah {
  number: number;
  arabicName: string;
  transliteratedName: string;
  englishName: string;
  ayahCount: number;
  revelationType: 'Meccan' | 'Medinan';
  revelationOrder: number;
}

export interface SurahList {
  text: ContentSource;
  surahs: Surah[];
}

export interface Ayah {
  surah: number;
  ayah: number;
  reference: string;
  text: string;
  bismillah: string | null;
}

export interface TranslationItem {
  surah: number;
  ayah: number;
  text: string;
  footnotes: string | null;
}

export interface TranslationBlock {
  source: ContentSource;
  items: TranslationItem[];
}

export interface AyahRange {
  surah: Surah;
  text: ContentSource;
  ayahs: Ayah[];
  translations: TranslationBlock[];
}

export interface Bookmark {
  id: string;
  surah: number;
  ayah: number;
  reference: string;
  note: string | null;
  createdAtUtc: string;
}

export interface ReadingSession {
  id: string;
  localDate: string;
  startSurah: number;
  startAyah: number;
  endSurah: number;
  endAyah: number;
  durationSeconds: number;
  startedAtUtc: string;
  lastActivityAtUtc: string;
  kind: 'AppRecordedReading';
}

/** Data plus where it came from, so the UI can show "saved for offline". */
export interface WithOrigin<T> {
  data: T;
  fromCache: boolean;
}
