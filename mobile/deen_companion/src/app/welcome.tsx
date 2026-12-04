import { Redirect } from 'expo-router';

import { useSession } from '../core/auth/session';
import { WelcomeScreen } from '../features/welcome/WelcomeScreen';

export default function WelcomeRoute() {
  const status = useSession((s) => s.status);
  if (status === 'signedIn') return <Redirect href="/" />;
  return <WelcomeScreen />;
}
