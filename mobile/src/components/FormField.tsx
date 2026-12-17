import { useState } from 'react';
import { Pressable, StyleSheet, Text, TextInput, View, type TextInputProps } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { colors, radius, spacing, typography } from '@/theme';

type Props = TextInputProps & { label: string; error?: string };

// Labelled input with an inline error; password fields get a show/hide toggle.
export function FormField({ label, error, secureTextEntry, ...input }: Props) {
  const [hidden, setHidden] = useState(true);
  return (
    <View style={styles.field}>
      <Text style={styles.label}>{label}</Text>
      <View style={[styles.box, !!error && { borderColor: colors.danger }]}>
        <TextInput
          {...input} accessibilityLabel={label} placeholderTextColor={colors.textMuted}
          secureTextEntry={secureTextEntry && hidden} style={styles.input}
        />
        {secureTextEntry && (
          <Pressable accessibilityRole="button" accessibilityLabel={hidden ? 'Show password' : 'Hide password'} onPress={() => setHidden(!hidden)}>
            <Ionicons name={hidden ? 'eye-outline' : 'eye-off-outline'} size={18} color={colors.textMuted} />
          </Pressable>
        )}
      </View>
      {!!error && <Text accessibilityLiveRegion="polite" style={styles.error}>{error}</Text>}
    </View>
  );
}

const styles = StyleSheet.create({
  field: { gap: spacing.xs },
  label: { ...typography.label, color: colors.text },
  box: {
    flexDirection: 'row', alignItems: 'center', height: 44, paddingHorizontal: spacing.md,
    backgroundColor: colors.surface, borderColor: colors.border, borderWidth: 1, borderRadius: radius.sm,
  },
  input: { flex: 1, ...typography.input, color: colors.text, height: '100%' },
  error: { ...typography.label, color: colors.danger },
});
