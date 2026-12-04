import { router } from 'expo-router';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { useSession } from '../../core/auth/session';
import { LANGUAGE_NATIVE_NAMES, SUPPORTED_LANGUAGES } from '../../core/i18n/languages';
import { usePreferences } from '../../core/state/preferences';
import { AppText, Button, Chip, ChipRow, FormError, Screen, Section, TextField } from '../../core/ui';
import { authErrorKey, isValidEmail, PASSWORD_MIN_LENGTH } from './authForm';

export function RegisterScreen() {
  const { t } = useTranslation();
  const signUp = useSession((s) => s.signUp);
  const { language, setLanguage } = usePreferences();
  const [displayName, setDisplayName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [errors, setErrors] = useState<{ email?: string; password?: string }>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const submit = async () => {
    const next: typeof errors = {};
    if (!isValidEmail(email)) next.email = t('auth.validation.emailInvalid');
    if (password.length < PASSWORD_MIN_LENGTH) next.password = t('auth.validation.passwordTooShort');
    setErrors(next);
    setFormError(null);
    if (Object.keys(next).length > 0) return;

    setBusy(true);
    try {
      await signUp({ email, password, displayName });
    } catch (error) {
      setFormError(t(authErrorKey(error)));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Screen testID="register-screen">
      <AppText variant="title">{t('auth.registerTitle')}</AppText>

      <Section title={t('home.language')}>
        <ChipRow label={t('home.language')}>
          {SUPPORTED_LANGUAGES.map((code) => (
            <Chip
              key={code}
              testID={`register-language-${code}`}
              label={LANGUAGE_NATIVE_NAMES[code]}
              selected={language === code}
              onPress={() => setLanguage(code)}
            />
          ))}
        </ChipRow>
      </Section>

      <FormError message={formError} />
      <TextField
        testID="register-name"
        label={`${t('auth.displayName')} (${t('common.optional')})`}
        value={displayName}
        onChangeText={setDisplayName}
        autoComplete="name"
        maxLength={100}
      />
      <TextField
        testID="register-email"
        label={t('auth.email')}
        value={email}
        onChangeText={setEmail}
        error={errors.email}
        autoCapitalize="none"
        autoComplete="email"
        keyboardType="email-address"
        inputMode="email"
      />
      <TextField
        testID="register-password"
        label={t('auth.password')}
        value={password}
        onChangeText={setPassword}
        error={errors.password}
        hint={t('auth.passwordHint')}
        secureTextEntry
        autoComplete="new-password"
        textContentType="newPassword"
      />
      <Button
        testID="register-submit"
        label={busy ? t('auth.creatingAccount') : t('auth.createAccount')}
        onPress={() => void submit()}
        busy={busy}
      />
      <Button variant="ghost" label={t('auth.haveAccount')} onPress={() => router.replace('/login')} testID="go-login" />
    </Screen>
  );
}
