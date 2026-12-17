import { StyleSheet, Text, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { colors, radius, spacing, typography } from '@/theme';

export function ErrorBanner({ message }: { message: string }) {
  return (
    <View accessibilityRole="alert" accessibilityLiveRegion="assertive" style={styles.banner}>
      <Ionicons name="warning-outline" size={16} color={colors.text} />
      <Text style={styles.text}>{message}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  banner: {
    flexDirection: 'row', gap: spacing.sm, padding: spacing.md, backgroundColor: colors.surfaceMuted,
    borderColor: colors.border, borderWidth: 1, borderRadius: radius.sm,
  },
  text: { flex: 1, ...typography.input, color: colors.text },
});
