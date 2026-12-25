import { useState } from 'react';
import { Pressable, StyleSheet, TextInput, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { colors, radius, typography } from '@/theme';

const MAX = 1_000_000; // same cap as the API, so a typo cannot become a server error
// value is NaN while the box is empty or does not hold a whole number, so a form can refuse to save.
type Props = { value: number; onChange: (n: number) => void; min?: number; label: string };

export function Stepper({ value, onChange, min = 1, label }: Props) {
  const [text, setText] = useState(''); // what was typed, shown while it is not a whole number yet
  const step = (delta: number) => onChange(Math.min(MAX, Math.max(min, (Number.isFinite(value) ? value : min) + delta)));
  return (
    <View style={styles.row}>
      <Pressable accessibilityRole="button" accessibilityLabel={`Decrease ${label}`} onPress={() => step(-1)} style={styles.button}>
        <Ionicons name="remove" size={18} color={colors.primary} />
      </Pressable>
      <TextInput
        accessibilityLabel={label} keyboardType="number-pad" style={styles.input}
        value={Number.isFinite(value) ? String(value) : text}
        onChangeText={(t) => { setText(t); onChange(/^\d+$/.test(t) ? Math.min(MAX, Number(t)) : NaN); }}
      />
      <Pressable accessibilityRole="button" accessibilityLabel={`Increase ${label}`} onPress={() => step(1)} style={styles.button}>
        <Ionicons name="add" size={18} color={colors.primary} />
      </Pressable>
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center', alignSelf: 'flex-start', borderColor: colors.border, borderWidth: 1, borderRadius: radius.sm, backgroundColor: colors.surface },
  button: { width: 44, height: 44, alignItems: 'center', justifyContent: 'center' },
  input: { ...typography.heading, width: 64, height: 44, textAlign: 'center', color: colors.text, borderColor: colors.border, borderLeftWidth: 1, borderRightWidth: 1 },
});
