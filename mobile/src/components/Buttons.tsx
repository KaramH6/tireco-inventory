import { Pressable, StyleSheet, Text } from 'react-native';
import { colors, radius, typography } from '@/theme';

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
      <Text style={[styles.label, { color: colors.text }]}>{label}</Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  base: { height: 48, alignItems: 'center', justifyContent: 'center', borderRadius: radius.sm, borderWidth: 1 },
  primary: { backgroundColor: colors.primary, borderColor: colors.primary },
  outline: { backgroundColor: colors.surface, borderColor: colors.border },
  dimmed: { opacity: 0.6 },
  label: typography.button,
});
