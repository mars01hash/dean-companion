import { Redirect } from 'expo-router';

import { useSession } from '../core/auth/session';
import { usePreferences } from '../core/state/preferences';

/** Entry route: welcome (first launch) → sign-in → onboarding → home. */
export default function Index() {
  const status = useSession((s) => s.status);
  const me = useSession((s) => s.me);
  const languageChosen = usePreferences((s) => s.languageChosen);

  if (status !== 'signedIn') return <Redirect href={languageChosen ? '/login' : '/welcome'} />;
  if (!me?.profile.onboardingCompletedAtUtc) return <Redirect href="/onboarding" />;
  return <Redirect href="/home" />;
}
