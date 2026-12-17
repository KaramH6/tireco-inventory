import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { colors, radius, spacing, typography } from '@/theme';

type Option<T> = { label: string; value: T };
type Props<T> = { label: string; options: Option<T>[]; value: T; onChange: (v: T) => void; error?: string };

// Dropdown that opens inline, so it behaves the same on the phone and in the browser.
export function Select<T extends string | number | undefined>({ label, options, value, onChange, error }: Props<T>) {
  const [open, setOpen] = useState(false);
  const current = options.find((o) => o.value === value)?.label ?? '';
  return (
    <View style={styles.field}>
      <Text style={styles.label}>{label}</Text>
      <Pressable
        accessibilityRole="button" accessibilityLabel={`${label}: ${current}`} accessibilityState={{ expanded: open }}
        onPress={() => setOpen(!open)} style={[styles.box, !!error && { borderColor: colors.danger }]}>
        <Text style={styles.value}>{current || 'Select'}</Text>
        <Ionicons name={open ? 'chevron-up' : 'chevron-down'} size={16} color={colors.textMuted} />
      </Pressable>
      {open && (
        <View style={styles.menu}>
          {options.map((o) => (
            <Pressable
              key={String(o.value)} accessibilityRole="button" accessibilityLabel={o.label}
              onPress={() => { onChange(o.value); setOpen(false); }}
              style={[styles.option, o.value === value && { backgroundColor: colors.selection }]}>
              <Text style={styles.value}>{o.label}</Text>
            </Pressable>
          ))}
        </View>
      )}
      {!!error && <Text accessibilityLiveRegion="polite" style={styles.error}>{error}</Text>}
    </View>
  );
}

const styles = StyleSheet.create({
  field: { gap: spacing.xs },
  label: { ...typography.label, color: colors.text },
  box: {
    flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', height: 44, paddingHorizontal: spacing.md,
    backgroundColor: colors.surface, borderColor: colors.border, borderWidth: 1, borderRadius: radius.sm,
  },
  value: { ...typography.input, color: colors.text },
  menu: { backgroundColor: colors.surface, borderColor: colors.border, borderWidth: 1, borderRadius: radius.sm, overflow: 'hidden' },
  option: { padding: spacing.md },
  error: { ...typography.label, color: colors.danger },
});
