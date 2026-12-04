import { Redirect, Stack, useSegments } from 'expo-router';

import { useSession } from '../../core/auth/session';

/**
 * Screens that require a signed-in user. Users who have not finished
 * onboarding are sent to it before they can reach the tabs.
 */
export default function AppLayout() {
  const status = useSession((s) => s.status);
  const onboarded = useSession((s) => !!s.me?.profile.onboardingCompletedAtUtc);
  const segments = useSegments();
  const inOnboarding = segments[segments.length - 1] === 'onboarding';

  if (status !== 'signedIn') return <Redirect href="/login" />;
  if (!onboarded && !inOnboarding) return <Redirect href="/onboarding" />;
  return <Stack screenOptions={{ headerShown: false }} />;
}
