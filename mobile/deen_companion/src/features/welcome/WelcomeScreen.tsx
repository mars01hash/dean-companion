import { router } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { View } from 'react-native';

import { LANGUAGE_NATIVE_NAMES, SUPPORTED_LANGUAGES } from '../../core/i18n/languages';
import { usePreferences } from '../../core/state/preferences';
import { AppText, Button, OptionRow, Screen, Section } from '../../core/ui';

/** First launch: choose the app language before anything else. */
export function WelcomeScreen() {
  const { t } = useTranslation();
  const { language, setLanguage, markLanguageChosen } = usePreferences();

  const go = (path: '/register' | '/login') => {
    markLanguageChosen();
    router.replace(path);
  };

  return (
    <Screen testID="welcome-screen">
      <AppText variant="display" tone="primary">
        {t('app.name')}
      </AppText>
      <AppText variant="title">{t('welcome.title')}</AppText>
      <AppText tone="muted">{t('welcome.intro')}</AppText>

      <Section title={t('welcome.chooseLanguage')}>
        <View accessibilityRole="radiogroup" style={{ gap: 8 }}>
          {SUPPORTED_LANGUAGES.map((code) => (
            <OptionRow
              key={code}
              testID={`welcome-language-${code}`}
              title={LANGUAGE_NATIVE_NAMES[code]}
              selected={language === code}
              onPress={() => setLanguage(code)}
            />
          ))}
        </View>
      </Section>

      <Button testID="welcome-register" label={t('auth.createAccount')} onPress={() => go('/register')} />
      <Button testID="welcome-login" variant="ghost" label={t('auth.haveAccount')} onPress={() => go('/login')} />
    </Screen>
  );
}
