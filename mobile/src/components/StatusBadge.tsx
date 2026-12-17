import { StyleSheet, Text } from 'react-native';
import { colors, radius, typography } from '@/theme';

export type Tone = 'success' | 'warning' | 'danger' | 'neutral' | 'accent';
const tones: Record<Tone, { fg: string; bg: string }> = {
  success: { fg: colors.success, bg: colors.successBg },
  warning: { fg: colors.warning, bg: colors.warningBg },
  danger: { fg: colors.danger, bg: colors.dangerBg },
  neutral: { fg: colors.charcoal, bg: colors.surfaceMuted },
  accent: { fg: colors.charcoal, bg: colors.selection },
};

// Always shows the word, so meaning never depends on colour alone.
export function StatusBadge({ label, tone }: { label: string; tone: Tone }) {
  return <Text style={[styles.badge, { color: tones[tone].fg, backgroundColor: tones[tone].bg }]}>{label}</Text>;
}

const styles = StyleSheet.create({
  badge: { ...typography.label, alignSelf: 'flex-start', paddingHorizontal: 10, paddingVertical: 4, borderRadius: radius.pill, overflow: 'hidden' },
});
