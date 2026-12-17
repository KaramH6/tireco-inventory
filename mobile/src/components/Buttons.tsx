import { Pressable, StyleSheet, Text } from 'react-native';
import { colors, radius, spacing, typography } from '@/theme';

type Props = { label: string; onPress: () => void; disabled?: boolean; accessibilityLabel?: string };

export function PrimaryButton({ label, onPress, disabled, accessibilityLabel }: Props) {
  return (
    <Pressable
      accessibilityRole="button" accessibilityLabel={accessibilityLabel ?? label} accessibilityState={{ disabled }}
      disabled={disabled} onPress={onPress}
      style={({ pressed }) => [styles.base, styles.primary, (pressed || disabled) && styles.dimmed]}>
      <Text style={[styles.label, { color: colors.primaryText }]}>{label}</Text>
    </Pressable>
  );
}

export function OutlineButton({ label, onPress, disabled, accessibilityLabel }: Props) {
  return (
    <Pressable
      accessibilityRole="button" accessibilityLabel={accessibilityLabel ?? label} accessibilityState={{ disabled }}
      disabled={disabled} onPress={onPress}
      style={({ pressed }) => [styles.base, styles.outline, (pressed || disabled) && styles.dimmed]}>
      <Text style={[styles.label, { color: colors.primary }]}>{label}</Text>
    </Pressable>
  );
}

// Small charcoal button for header actions such as "+ Add Product".
export function DarkButton({ label, onPress, accessibilityLabel }: Props) {
  return (
    <Pressable accessibilityRole="button" accessibilityLabel={accessibilityLabel ?? label} onPress={onPress}
      style={({ pressed }) => [styles.dark, pressed && styles.dimmed]}>
      <Text style={[styles.label, { color: colors.primaryText }]}>{label}</Text>
    </Pressable>
  );
}

export function TextButton({ label, onPress, accessibilityLabel }: Props) {
  return (
    <Pressable accessibilityRole="button" accessibilityLabel={accessibilityLabel ?? label} onPress={onPress} hitSlop={8}>
      <Text style={styles.link}>{label}</Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  base: { height: 48, alignItems: 'center', justifyContent: 'center', borderRadius: radius.sm, borderWidth: 1 },
  primary: { backgroundColor: colors.primary, borderColor: colors.primary },
  outline: { backgroundColor: colors.surface, borderColor: colors.primary },
  dark: { paddingHorizontal: spacing.md, minHeight: 44, justifyContent: 'center', borderRadius: radius.sm, backgroundColor: colors.charcoal },
  dimmed: { opacity: 0.6 },
  label: typography.button,
  link: { ...typography.button, color: colors.primary },
});
