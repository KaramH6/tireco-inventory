import { StyleSheet, Text } from 'react-native';
import { colors, radius, typography } from '@/theme';

export type Tone = 'success' | 'warning' | 'danger' | 'neutral';
const toneColor: Record<Tone, string> = {
  success: colors.success, warning: colors.warning, danger: colors.danger, neutral: colors.textMuted,
};

// Always shows the word, so meaning never depends on colour alone.
export function StatusBadge({ label, tone }: { label: string; tone: Tone }) {
  return <Text style={[styles.badge, { color: toneColor[tone], borderColor: toneColor[tone] }]}>{label}</Text>;
}

const styles = StyleSheet.create({
  badge: { ...typography.label, alignSelf: 'flex-start', paddingHorizontal: 10, paddingVertical: 4, borderWidth: 1, borderRadius: radius.pill, overflow: 'hidden' },
});
