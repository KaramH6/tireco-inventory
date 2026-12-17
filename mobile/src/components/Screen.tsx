import type { ReactNode } from 'react';
import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { colors, spacing, typography } from '@/theme';

type Props = { title?: string; scroll?: boolean; children?: ReactNode };

// Common page frame: safe area, background and optional heading.
export function Screen({ title, scroll = true, children }: Props) {
  const content = (
    <>
      {title && <Text accessibilityRole="header" style={styles.title}>{title}</Text>}
      {children}
    </>
  );
  return (
    <SafeAreaView style={styles.safe} edges={['top', 'left', 'right']}>
      {scroll ? <ScrollView contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">{content}</ScrollView>
        : <View style={styles.content}>{content}</View>}
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.lg, gap: spacing.lg },
  title: { ...typography.title, color: colors.text },
});
