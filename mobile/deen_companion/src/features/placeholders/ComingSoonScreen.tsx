import Ionicons from '@expo/vector-icons/Ionicons';
import type { ComponentProps } from 'react';
import { useTranslation } from 'react-i18next';
import { View } from 'react-native';

import { useAppTheme } from '../../core/theme/useAppTheme';
import { AppText, EmptyState, Screen } from '../../core/ui';

/**
 * Clearly labelled placeholder for a tab whose feature is built in a later
 * phase. It shows no sample content (in particular no Quran text).
 */
export function ComingSoonScreen(props: {
  testID: string;
  icon: ComponentProps<typeof Ionicons>['name'];
  titleKey: string;
  messageKey: string;
}) {
  const { t } = useTranslation();
  const theme = useAppTheme();
  return (
    <Screen testID={props.testID}>
      <AppText variant="title">{t(props.titleKey)}</AppText>
      <View
        style={{
          alignSelf: 'flex-start',
          backgroundColor: theme.colors.accentSoft,
          borderRadius: theme.radius.pill,
          paddingHorizontal: theme.spacing(1.5),
          paddingVertical: theme.spacing(0.5),
        }}
      >
        <AppText variant="caption" testID={`${props.testID}-badge`}>
          {t('placeholder.badge')}
        </AppText>
      </View>
      <EmptyState icon={props.icon} title={t(props.titleKey)} message={t(props.messageKey)} />
    </Screen>
  );
}
