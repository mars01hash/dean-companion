import { fireEvent, render, screen } from '@testing-library/react-native';
import { StyleSheet } from 'react-native';

import { AppProviders } from '../src/core/AppProviders';
import { usePreferences } from '../src/core/state/preferences';
import {
  AppText,
  Button,
  Chip,
  ConfirmDialog,
  EmptyState,
  ErrorState,
  LoadingState,
  OptionRow,
  Stepper,
  TextField,
} from '../src/core/ui';

async function renderUi(ui: React.ReactElement) {
  return render(<AppProviders>{ui}</AppProviders>);
}

beforeEach(() => {
  usePreferences.setState({ themeMode: 'light' });
  usePreferences.getState().setLanguage('en');
});

describe('Button', () => {
  it('calls onPress and exposes its role and label', async () => {
    const onPress = jest.fn();
    await renderUi(<Button label="Save" onPress={onPress} testID="btn" />);

    await fireEvent.press(screen.getByRole('button', { name: 'Save' }));

    expect(onPress).toHaveBeenCalledTimes(1);
  });

  it('is disabled and announced as busy while loading', async () => {
    const onPress = jest.fn();
    await renderUi(<Button label="Save" onPress={onPress} busy testID="btn" />);

    await fireEvent.press(screen.getByTestId('btn'));

    expect(onPress).not.toHaveBeenCalled();
    expect(screen.getByTestId('btn')).toBeDisabled();
    expect(screen.getByTestId('btn')).toBeBusy();
  });

  it('meets the minimum touch target', async () => {
    await renderUi(<Button label="Save" onPress={() => undefined} testID="btn" />);

    const style = screen.getByTestId('btn').props.style;
    expect(StyleSheet.flatten(typeof style === 'function' ? style({ pressed: false }) : style).minHeight).toBeGreaterThanOrEqual(44);
  });
});

describe('TextField', () => {
  it('labels the input and shows errors', async () => {
    const onChange = jest.fn();
    await renderUi(<TextField label="Email" value="" onChangeText={onChange} error="Required" testID="email" />);

    await fireEvent.changeText(screen.getByLabelText('Email'), 'a@b.c');

    expect(onChange).toHaveBeenCalledWith('a@b.c');
    expect(screen.getByTestId('email-error')).toHaveTextContent('Required');
  });
});

describe('selection controls', () => {
  it('Chip and OptionRow expose radio selection state', async () => {
    await renderUi(
      <>
        <Chip label="Dark" selected onPress={() => undefined} testID="chip" />
        <OptionRow title="Dhaka" description="Bangladesh" selected={false} onPress={() => undefined} testID="row" />
      </>,
    );

    expect(screen.getByTestId('chip')).toBeSelected();
    expect(screen.getByTestId('row')).not.toBeSelected();
    expect(screen.getByRole('radio', { name: 'Dhaka, Bangladesh' })).toBeOnTheScreen();
  });

  it('Stepper respects min and max', async () => {
    const onChange = jest.fn();
    await renderUi(
      <Stepper label="Tasks" value={1} min={1} max={10} onChange={onChange} decreaseLabel="Decrease" increaseLabel="Increase" testID="s" />,
    );

    expect(screen.getByTestId('s-decrease')).toBeDisabled();
    await fireEvent.press(screen.getByTestId('s-increase'));

    expect(onChange).toHaveBeenCalledWith(2);
    expect(screen.getByTestId('s')).toHaveAccessibilityValue({ min: 1, max: 10, now: 1 });
  });
});

describe('feedback states', () => {
  it('LoadingState, EmptyState and ErrorState render with retry', async () => {
    const retry = jest.fn();
    await renderUi(
      <>
        <LoadingState label="Loading…" />
        <EmptyState icon="sunny-outline" title="Nothing yet" message="Tasks appear here." />
        <ErrorState title="Not reachable" retryLabel="Try again" onRetry={retry} />
      </>,
    );

    expect(screen.getByTestId('loading-state')).toBeBusy();
    expect(screen.getByText('Tasks appear here.')).toBeOnTheScreen();
    await fireEvent.press(screen.getByTestId('error-state-retry'));
    expect(retry).toHaveBeenCalled();
  });

  it('ConfirmDialog is hidden until visible and reports the choice', async () => {
    const onConfirm = jest.fn();
    const onCancel = jest.fn();
    const ui = (visible: boolean) => (
      <ConfirmDialog
        visible={visible}
        title="Sign out?"
        message="You will need to sign in again."
        confirmLabel="Sign out"
        cancelLabel="Cancel"
        onConfirm={onConfirm}
        onCancel={onCancel}
        destructive
      />
    );
    const { rerender } = await renderUi(ui(false));
    expect(screen.queryByText('Sign out?')).toBeNull();

    await rerender(<AppProviders>{ui(true)}</AppProviders>);
    await fireEvent.press(screen.getByTestId('confirm-dialog-cancel'));
    await fireEvent.press(screen.getByTestId('confirm-dialog-confirm'));

    expect(onCancel).toHaveBeenCalledTimes(1);
    expect(onConfirm).toHaveBeenCalledTimes(1);
  });
});

describe('AppText', () => {
  it('forces Arabic script with Naskh font and RTL writing inside an English UI', async () => {
    await renderUi(
      <>
        <AppText>Hello</AppText>
        <AppText script="arabic">بسم</AppText>
      </>,
    );

    expect(StyleSheet.flatten(screen.getByText('Hello').props.style).fontFamily).toBe('Inter_400Regular');
    const arabic = StyleSheet.flatten(screen.getByText('بسم').props.style);
    expect(arabic.fontFamily).toBe('NotoNaskhArabic_400Regular');
    expect(arabic.writingDirection).toBe('rtl');
  });

  it('headings are exposed as headers for screen readers', async () => {
    await renderUi(<AppText variant="title">Profile</AppText>);

    expect(screen.getByRole('header', { name: 'Profile' })).toBeOnTheScreen();
  });
});
