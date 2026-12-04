import Ionicons from '@expo/vector-icons/Ionicons';
import type { ComponentProps } from 'react';
import { ActivityIndicator, Modal, Pressable, View } from 'react-native';

import { useAppTheme } from '../theme/useAppTheme';
import { AppText } from './AppText';
import { Button } from './Button';

type IconName = ComponentProps<typeof Ionicons>['name'];

export function LoadingState({ label, testID = 'loading-state' }: { label: string; testID?: string }) {
  const theme = useAppTheme();
  return (
    <View
      testID={testID}
      accessibilityRole="progressbar"
      accessibilityLabel={label}
      accessibilityState={{ busy: true }}
      style={{ alignItems: 'center', justifyContent: 'center', padding: theme.spacing(4), gap: theme.spacing(1.5) }}
    >
      <ActivityIndicator size="large" color={theme.colors.primary} />
      <AppText tone="muted">{label}</AppText>
    </View>
  );
}

export function ErrorState(props: { title: string; message?: string; retryLabel?: string; onRetry?: () => void; testID?: string }) {
  const { title, message, retryLabel, onRetry, testID = 'error-state' } = props;
  const theme = useAppTheme();
  return (
    <View testID={testID} accessibilityRole="alert" style={{ alignItems: 'center', padding: theme.spacing(3), gap: theme.spacing(1.5) }}>
      <Ionicons name="cloud-offline-outline" size={40} color={theme.colors.danger} accessibilityElementsHidden importantForAccessibility="no" />
      <AppText variant="heading" align="center">
        {title}
      </AppText>
      {message ? (
        <AppText tone="muted" align="center">
          {message}
        </AppText>
      ) : null}
      {onRetry && retryLabel ? <Button label={retryLabel} onPress={onRetry} variant="secondary" fullWidth={false} testID={`${testID}-retry`} /> : null}
    </View>
  );
}

export function EmptyState(props: {
  icon: IconName;
  title: string;
  message: string;
  actionLabel?: string;
  onAction?: () => void;
  testID?: string;
}) {
  const { icon, title, message, actionLabel, onAction, testID = 'empty-state' } = props;
  const theme = useAppTheme();
  return (
    <View testID={testID} style={{ alignItems: 'center', padding: theme.spacing(3), gap: theme.spacing(1.5) }}>
      <View
        style={{
          width: 72,
          height: 72,
          borderRadius: theme.radius.pill,
          backgroundColor: theme.colors.accentSoft,
          alignItems: 'center',
          justifyContent: 'center',
        }}
      >
        <Ionicons name={icon} size={34} color={theme.colors.accent} accessibilityElementsHidden importantForAccessibility="no" />
      </View>
      <AppText variant="heading" align="center">
        {title}
      </AppText>
      <AppText tone="muted" align="center">
        {message}
      </AppText>
      {onAction && actionLabel ? <Button label={actionLabel} onPress={onAction} variant="secondary" fullWidth={false} /> : null}
    </View>
  );
}

/** Accessible confirmation dialog. Use `destructive` for actions such as signing out or deleting. */
export function ConfirmDialog(props: {
  visible: boolean;
  title: string;
  message: string;
  confirmLabel: string;
  cancelLabel: string;
  onConfirm: () => void;
  onCancel: () => void;
  destructive?: boolean;
  testID?: string;
}) {
  const { visible, title, message, confirmLabel, cancelLabel, onConfirm, onCancel, destructive, testID = 'confirm-dialog' } = props;
  const theme = useAppTheme();
  return (
    <Modal visible={visible} transparent animationType="fade" onRequestClose={onCancel} accessibilityViewIsModal>
      <Pressable
        accessibilityLabel={cancelLabel}
        onPress={onCancel}
        style={{ flex: 1, backgroundColor: theme.colors.overlay, justifyContent: 'center', padding: theme.spacing(3) }}
      >
        <Pressable
          testID={testID}
          accessibilityRole="alert"
          onPress={() => undefined}
          style={{
            alignSelf: 'center',
            width: '100%',
            maxWidth: 420,
            backgroundColor: theme.colors.surface,
            borderRadius: theme.radius.lg,
            padding: theme.spacing(3),
            gap: theme.spacing(2),
          }}
        >
          <AppText variant="heading">{title}</AppText>
          <AppText tone="muted">{message}</AppText>
          <View style={{ gap: theme.spacing(1) }}>
            <Button label={confirmLabel} onPress={onConfirm} variant={destructive ? 'danger' : 'primary'} testID={`${testID}-confirm`} />
            <Button label={cancelLabel} onPress={onCancel} variant="ghost" testID={`${testID}-cancel`} />
          </View>
        </Pressable>
      </Pressable>
    </Modal>
  );
}
