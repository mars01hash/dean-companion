import { Stack } from 'expo-router';

/** Quran reader, bookmarks and sources (the surah list itself is the Quran tab). */
export default function ReadLayout() {
  return <Stack screenOptions={{ headerShown: false }} />;
}
