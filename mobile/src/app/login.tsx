import { useState } from 'react';
import { KeyboardAvoidingView, Platform, ScrollView, StyleSheet, Text, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { SafeAreaView } from 'react-native-safe-area-context';
import { ApiError } from '@/api/client';
import { useAuth } from '@/auth/AuthContext';
import { PrimaryButton } from '@/components/Buttons';
import { ErrorBanner } from '@/components/ErrorBanner';
import { FormField } from '@/components/FormField';
import { colors, spacing, typography } from '@/theme';

export default function Login() {
  const { login } = useAuth();
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);

  async function submit() {
    setBusy(true);
    setError(null);
    try {
      await login(username.trim(), password);
    } catch (e) {
      setError(e instanceof ApiError ? e : new ApiError(0, 'Something went wrong. Try again.'));
    } finally {
      setBusy(false);
    }
  }

  return (
    <SafeAreaView style={styles.safe}>
      <KeyboardAvoidingView style={{ flex: 1 }} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
        <ScrollView contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
          <View style={styles.brand}>
            {/* Stand-in until the logo file is supplied (Figma shows a "Logo" placeholder). */}
            <Ionicons name="disc-outline" size={72} color={colors.primary} accessibilityLabel="TireCo logo" />
            <Text style={styles.name}>TireCo</Text>
            <Text style={styles.tagline}>Inventory and Stock Management</Text>
          </View>
          <View style={styles.form}>
            <FormField
              label="Username" placeholder="Enter your username" value={username} onChangeText={setUsername}
              autoCapitalize="none" autoCorrect={false} textContentType="username" error={error?.fieldErrors.username?.[0]}
            />
            <FormField
              label="Password" placeholder="••••••••" value={password} onChangeText={setPassword} secureTextEntry
              textContentType="password" onSubmitEditing={submit} error={error?.fieldErrors.password?.[0]}
            />
            <PrimaryButton label={busy ? 'Logging in…' : 'Log In'} accessibilityLabel="Log In" onPress={submit} disabled={busy || !username || !password} />
            {/* 403 = account locked or inactive: the server's message is shown as is. */}
            {error && !Object.keys(error.fieldErrors).length && <ErrorBanner message={error.message} />}
          </View>
          <Text style={styles.footer}>TireCo Garage, internal use only</Text>
        </ScrollView>
      </KeyboardAvoidingView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: colors.background },
  content: { flexGrow: 1, paddingHorizontal: spacing.xl, paddingTop: 76, paddingBottom: 28, gap: 48, maxWidth: 480, width: '100%', alignSelf: 'center' },
  brand: { alignItems: 'center', gap: spacing.xs },
  name: { ...typography.title, color: colors.text, marginTop: spacing.xs },
  tagline: { ...typography.body, color: colors.textMuted },
  form: { gap: spacing.lg },
  footer: { ...typography.caption, color: colors.textMuted, textAlign: 'center', marginTop: 'auto' },
});
