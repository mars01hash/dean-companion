import { Redirect, Stack } from 'expo-router';

import { useSession } from '../../core/auth/session';

/** Sign-in and registration. Signed-in users are sent to the entry route. */
export default function AuthLayout() {
  const status = useSession((s) => s.status);
  if (status === 'signedIn') return <Redirect href="/" />;
  return <Stack screenOptions={{ headerShown: false }} />;
}
