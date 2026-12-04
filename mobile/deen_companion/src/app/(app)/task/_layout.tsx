import { Stack } from 'expo-router';

/** Task detail and history screens (the task list itself is the Tasks tab). */
export default function TaskLayout() {
  return <Stack screenOptions={{ headerShown: false }} />;
}
