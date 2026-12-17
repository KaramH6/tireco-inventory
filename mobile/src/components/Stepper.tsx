import { Pressable, StyleSheet, TextInput, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { colors, radius, typography } from '@/theme';

const MAX = 1_000_000; // same cap as the API, so a typo cannot become a server error
type Props = { value: number; onChange: (n: number) => void; min?: number; label: string };

export function Stepper({ value, onChange, min = 1, label }: Props) {
  const step = (delta: number) => onChange(Math.min(MAX, Math.max(min, (Number.isFinite(value) ? value : min) + delta)));
  return (
    <View style={styles.row}>
      <Pressable accessibilityRole="button" accessibilityLabel={`Decrease ${label}`} onPress={() => step(-1)} style={styles.button}>
        <Ionicons name="remove" size={18} color={colors.primary} />
      </Pressable>
      <TextInput
        accessibilityLabel={label} keyboardType="number-pad" style={styles.input}
        value={Number.isFinite(value) ? String(value) : ''} onChangeText={(t) => onChange(t === '' ? NaN : Math.min(MAX, Math.floor(Number(t))))}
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
