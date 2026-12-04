import { useFonts } from 'expo-font';
import { DarkTheme, DefaultTheme, Stack, ThemeProvider } from 'expo-router';
import * as SplashScreen from 'expo-splash-screen';
import { useEffect, useMemo, useSyncExternalStore } from 'react';
import { ActivityIndicator, View } from 'react-native';

import { AppProviders } from '../core/AppProviders';
import { useSession } from '../core/auth/session';
import { usePreferences } from '../core/state/preferences';
import { FONT_ASSETS } from '../core/theme/fonts';
import { useAppTheme } from '../core/theme/useAppTheme';

// Keep the native splash visible until fonts, stored preferences and the session are ready.
void SplashScreen.preventAutoHideAsync().catch(() => undefined);

/** True once locally stored preferences (language, theme) have been loaded. */
function usePreferencesHydrated() {
  return useSyncExternalStore(
    (onChange) => usePreferences.persist.onFinishHydration(onChange),
    () => usePreferences.persist.hasHydrated(),
  );
}

function ThemedNavigator() {
  const theme = useAppTheme();
  const [fontsLoaded, fontError] = useFonts(FONT_ASSETS);
  const hydrated = usePreferencesHydrated();
  const status = useSession((s) => s.status);
  const bootstrap = useSession((s) => s.bootstrap);

  useEffect(() => {
    void bootstrap();
  }, [bootstrap]);

  // If fonts fail to load, continue with system fonts rather than blocking the app.
  const ready = (fontsLoaded || !!fontError) && hydrated && status !== 'initializing';

  useEffect(() => {
    if (ready) void SplashScreen.hideAsync().catch(() => undefined);
  }, [ready]);

  const navigationTheme = useMemo(() => {
    const base = theme.dark ? DarkTheme : DefaultTheme;
    return {
      ...base,
      colors: {
        ...base.colors,
        primary: theme.colors.primary,
        background: theme.colors.background,
        card: theme.colors.surface,
        text: theme.colors.text,
        border: theme.colors.border,
        notification: theme.colors.accent,
      },
    };
  }, [theme]);

  if (!ready) {
    // Shown on web (no native splash) while start-up work finishes.
    return (
      <View style={{ flex: 1, alignItems: 'center', justifyContent: 'center', backgroundColor: theme.colors.background }}>
        <ActivityIndicator color={theme.colors.primary} accessibilityLabel="Loading" />
      </View>
    );
  }

  return (
    <ThemeProvider value={navigationTheme}>
      <Stack screenOptions={{ headerShown: false }} />
    </ThemeProvider>
  );
}

export default function RootLayout() {
  return (
    <AppProviders>
      <ThemedNavigator />
    </AppProviders>
  );
}
