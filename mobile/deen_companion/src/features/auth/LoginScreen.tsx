import { router } from 'expo-router';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { useSession } from '../../core/auth/session';
import { AppText, Button, FormError, Screen, TextField } from '../../core/ui';
import { authErrorKey, isValidEmail } from './authForm';

export function LoginScreen() {
  const { t } = useTranslation();
  const signIn = useSession((s) => s.signIn);
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [errors, setErrors] = useState<{ email?: string; password?: string }>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const submit = async () => {
    const next: typeof errors = {};
    if (!isValidEmail(email)) next.email = t('auth.validation.emailInvalid');
    if (!password) next.password = t('auth.validation.passwordRequired');
    setErrors(next);
    setFormError(null);
    if (Object.keys(next).length > 0) return;

    setBusy(true);
    try {
      await signIn(email, password);
      // Navigation happens in the (auth) layout once the session is signed in.
    } catch (error) {
      setFormError(t(authErrorKey(error)));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Screen testID="login-screen">
      <AppText variant="display" tone="primary">
        {t('app.name')}
      </AppText>
      <AppText tone="muted">{t('app.tagline')}</AppText>
      <AppText variant="title">{t('auth.loginTitle')}</AppText>
      <FormError message={formError} />
      <TextField
        testID="login-email"
        label={t('auth.email')}
        value={email}
        onChangeText={setEmail}
        error={errors.email}
        autoCapitalize="none"
        autoComplete="email"
        keyboardType="email-address"
        inputMode="email"
        textContentType="emailAddress"
      />
      <TextField
        testID="login-password"
        label={t('auth.password')}
        value={password}
        onChangeText={setPassword}
        error={errors.password}
        secureTextEntry
        autoComplete="current-password"
        textContentType="password"
        onSubmitEditing={() => void submit()}
      />
      <Button
        testID="login-submit"
        label={busy ? t('auth.signingIn') : t('auth.signIn')}
        onPress={() => void submit()}
        busy={busy}
      />
      <Button variant="ghost" label={t('auth.noAccount')} onPress={() => router.replace('/register')} testID="go-register" />
    </Screen>
  );
}
