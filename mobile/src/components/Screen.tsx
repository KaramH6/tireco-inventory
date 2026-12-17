import type { ReactNode } from 'react';
import { KeyboardAvoidingView, Platform, Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { useRouter } from 'expo-router';
import { SafeAreaView } from 'react-native-safe-area-context';
import { colors, radius, spacing, typography } from '@/theme';

type Props = { title?: string; scroll?: boolean; back?: boolean; action?: ReactNode; children?: ReactNode };

// Common page frame: safe area, background, optional header (back button, title, action) and a
// single column that stays phone-width in a desktop browser. scroll={false} is for screens that own a FlatList.
// On iOS the KeyboardAvoidingView shrinks the scroll area to what the keyboard leaves free, so the form stays scrollable
// with the keyboard open (the tab bar hides meanwhile); Android resizes the window itself.
export function Screen({ title, scroll = true, back, action, children }: Props) {
  const router = useRouter();
  const content = (
    <>
      {title && (
        <View style={styles.header}>
          {back && (
            <Pressable accessibilityRole="button" accessibilityLabel="Go back" onPress={() => router.back()} style={styles.back}>
              <Ionicons name="chevron-back" size={18} color={colors.charcoal} />
            </Pressable>
          )}
          <Text accessibilityRole="header" style={styles.title} numberOfLines={1}>{title}</Text>
          {action}
        </View>
      )}
      {children}
    </>
  );
  return (
    <SafeAreaView style={styles.safe} edges={['top', 'left', 'right']}>
      <View style={styles.page}>
        {scroll ? (
          <KeyboardAvoidingView style={{ flex: 1 }} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
            <ScrollView contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled" keyboardDismissMode="interactive">
              {content}
            </ScrollView>
          </KeyboardAvoidingView>)
          : <View style={[styles.content, { flex: 1 }]}>{content}</View>}
      </View>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: colors.background },
  page: { flex: 1, width: '100%', maxWidth: 520, alignSelf: 'center' },
  content: { padding: spacing.lg, paddingBottom: spacing.xl, gap: spacing.lg },
  header: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  title: { ...typography.title, color: colors.charcoal, flex: 1 },
  back: { width: 44, height: 44, alignItems: 'center', justifyContent: 'center', borderRadius: radius.sm, borderWidth: 1, borderColor: colors.border, backgroundColor: colors.surface },
});
