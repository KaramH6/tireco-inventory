import { Pressable, StyleSheet, Text, View } from 'react-native';
import { colors, radius, spacing, typography } from '@/theme';

type Option<T> = { label: string; value: T };
type Props<T> = { options: Option<T>[]; value: T; onChange: (v: T) => void };

// Single-choice filter chips; the selected one is filled amber.
export function Chips<T extends string | undefined>({ options, value, onChange }: Props<T>) {
  return (
    <View style={styles.row}>
      {options.map((o) => {
        const selected = o.value === value;
        return (
          <Pressable
            key={o.label} accessibilityRole="button" accessibilityLabel={o.label} accessibilityState={{ selected }} hitSlop={6}
            onPress={() => onChange(o.value)} style={[styles.chip, selected && styles.selected]}>
            <Text style={[styles.label, selected && { color: colors.charcoal }]}>{o.label}</Text>
          </Pressable>
        );
      })}
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  chip: { paddingHorizontal: spacing.md, paddingVertical: 7, borderRadius: radius.pill, borderWidth: 1, borderColor: colors.border, backgroundColor: colors.surface },
  selected: { backgroundColor: colors.selection, borderColor: colors.selection },
  label: { ...typography.label, color: colors.textMuted },
});
