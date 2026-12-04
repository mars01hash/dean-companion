import Ionicons from '@expo/vector-icons/Ionicons';
import { Tabs } from 'expo-router';
import type { ComponentProps } from 'react';
import { useTranslation } from 'react-i18next';

import { useAppTheme, useTypography } from '../../../core/theme/useAppTheme';

type IconName = ComponentProps<typeof Ionicons>['name'];

const TABS: { name: string; labelKey: string; icon: IconName; activeIcon: IconName }[] = [
  { name: 'home', labelKey: 'tabs.home', icon: 'home-outline', activeIcon: 'home' },
  { name: 'quran', labelKey: 'tabs.quran', icon: 'book-outline', activeIcon: 'book' },
  { name: 'tasks', labelKey: 'tabs.tasks', icon: 'checkbox-outline', activeIcon: 'checkbox' },
  { name: 'companion', labelKey: 'tabs.companion', icon: 'chatbubbles-outline', activeIcon: 'chatbubbles' },
  { name: 'profile', labelKey: 'tabs.profile', icon: 'person-circle-outline', activeIcon: 'person-circle' },
];

/** Bottom navigation: Home · Quran · Tasks · AI Companion · Profile. */
export default function TabsLayout() {
  const { t } = useTranslation();
  const theme = useAppTheme();
  const typography = useTypography();

  return (
    <Tabs
      screenOptions={{
        headerShown: false,
        tabBarActiveTintColor: theme.colors.primary,
        tabBarInactiveTintColor: theme.colors.textMuted,
        tabBarStyle: { backgroundColor: theme.colors.surface, borderTopColor: theme.colors.border, minHeight: 60 },
        tabBarLabelStyle: { fontFamily: typography.font('semibold'), fontSize: 12 },
        sceneStyle: { backgroundColor: theme.colors.background },
      }}
    >
      {TABS.map((tab) => (
        <Tabs.Screen
          key={tab.name}
          name={tab.name}
          options={{
            title: t(tab.labelKey),
            tabBarButtonTestID: `tab-${tab.name}`,
            tabBarAccessibilityLabel: t(tab.labelKey),
            tabBarIcon: ({ color, size, focused }) => (
              <Ionicons name={focused ? tab.activeIcon : tab.icon} color={String(color)} size={size} />
            ),
          }}
        />
      ))}
    </Tabs>
  );
}
