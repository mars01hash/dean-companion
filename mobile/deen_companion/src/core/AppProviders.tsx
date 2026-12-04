import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { StatusBar } from 'expo-status-bar';
import { useEffect, useState, type ReactNode } from 'react';
import { I18nextProvider } from 'react-i18next';
import { StyleSheet, View } from 'react-native';

import { i18n } from './i18n';
import { applyDocumentDirection, directionFor } from './i18n/direction';
import { usePreferences } from './state/preferences';
import { useAppTheme } from './theme/useAppTheme';

export function createQueryClient(): QueryClient {
  return new QueryClient({
    defaultOptions: {
      queries: { retry: 1, staleTime: 30_000 },
    },
  });
}

/**
 * App-wide providers: server-state cache, translations, theme background and
 * layout direction. Shared by the router root layout and by tests.
 */
export function AppProviders({ children, queryClient }: { children: ReactNode; queryClient?: QueryClient }) {
  const [client] = useState(() => queryClient ?? createQueryClient());
  const language = usePreferences((s) => s.language);
  const theme = useAppTheme();
  const direction = directionFor(language);

  useEffect(() => {
    applyDocumentDirection(language);
  }, [language]);

  return (
    <QueryClientProvider client={client}>
      <I18nextProvider i18n={i18n}>
        <View
          testID="app-root"
          style={[styles.root, { direction, backgroundColor: theme.colors.background }]}
        >
          {children}
        </View>
        <StatusBar style={theme.dark ? 'light' : 'dark'} />
      </I18nextProvider>
    </QueryClientProvider>
  );
}

const styles = StyleSheet.create({
  root: { flex: 1 },
});
