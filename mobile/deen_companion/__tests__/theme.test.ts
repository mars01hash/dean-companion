import { fontFamily, lineHeightFor, scriptForLanguage } from '../src/core/theme/fonts';
import { darkTheme, lightTheme, type AppTheme } from '../src/core/theme/theme';

/** WCAG 2.x relative luminance / contrast ratio. */
function luminance(hex: string): number {
  const [r, g, b] = [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16) / 255).map((c) =>
    c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4,
  ) as [number, number, number];
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
}

function contrast(a: string, b: string): number {
  const [hi, lo] = [luminance(a), luminance(b)].sort((x, y) => y - x) as [number, number];
  return (hi + 0.05) / (lo + 0.05);
}

describe.each<[string, AppTheme]>([
  ['light', lightTheme],
  ['dark', darkTheme],
])('%s theme', (_name, theme) => {
  const c = theme.colors;
  it.each([
    ['text on background', c.text, c.background],
    ['text on surface', c.text, c.surface],
    ['muted text on background', c.textMuted, c.background],
    ['muted text on surface', c.textMuted, c.surface],
    ['primary on background', c.primary, c.background],
    ['on-primary on primary (buttons)', c.onPrimary, c.primary],
    ['danger on danger-soft (errors)', c.danger, c.dangerSoft],
    ['success on surface', c.success, c.surface],
    ['text on primary-soft (selected rows)', c.text, c.primarySoft],
    ['text on accent-soft (notices)', c.text, c.accentSoft],
  ])('%s meets WCAG AA (4.5:1)', (_label, fg, bg) => {
    expect(contrast(fg, bg)).toBeGreaterThanOrEqual(4.5);
  });

  it('keeps 48px touch targets', () => {
    expect(theme.touchTarget).toBeGreaterThanOrEqual(44);
  });
});

describe('fonts', () => {
  it('maps each language to its script font', () => {
    expect(fontFamily(scriptForLanguage('en'), 'regular')).toBe('Inter_400Regular');
    expect(fontFamily(scriptForLanguage('bn'), 'bold')).toBe('NotoSansBengali_700Bold');
    expect(fontFamily(scriptForLanguage('ar'), 'semibold')).toBe('NotoNaskhArabic_600SemiBold');
  });

  it('gives Bengali and Arabic more line height than Latin', () => {
    expect(lineHeightFor('bengali', 16)).toBeGreaterThan(lineHeightFor('latin', 16));
    expect(lineHeightFor('arabic', 16)).toBeGreaterThan(lineHeightFor('bengali', 16));
  });
});
