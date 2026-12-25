import { useState } from 'react';
import { StyleSheet, Text } from 'react-native';
import { api } from '@/api/client';
import { useSubmit } from '@/api/hooks';
import { useAuth } from '@/auth/AuthContext';
import { OutlineButton, PrimaryButton } from '@/components/Buttons';
import { Card } from '@/components/Card';
import { ErrorBanner } from '@/components/ErrorBanner';
import { FormField } from '@/components/FormField';
import { Screen } from '@/components/Screen';
import { StatusBadge } from '@/components/StatusBadge';
import { colors, spacing, typography } from '@/theme';

export default function Account() {
  const { user, role, logout } = useAuth();
  const [form, setForm] = useState({ currentPassword: '', newPassword: '' });
  const [changed, setChanged] = useState(false);
  const { busy, error, fields, run } = useSubmit();

  const change = async () => {
    setChanged(false);
    const ok = await run(() => api.post('/api/auth/change-password', form));
    setChanged(ok);
    if (ok) setForm({ currentPassword: '', newPassword: '' });
  };

  return (
    <Screen title="Account">
      <Card style={{ gap: spacing.sm }}>
        <Text style={styles.name}>{user?.fullName}</Text>
        <Text style={styles.meta}>@{user?.username}</Text>
        {role && <StatusBadge label={role} tone="accent" />}
      </Card>
      <Text accessibilityRole="header" style={styles.heading}>Change password</Text>
      <FormField label="Current password" secureTextEntry value={form.currentPassword} error={fields.currentPassword?.[0]} onChangeText={(v) => setForm({ ...form, currentPassword: v })} />
      <FormField label="New password" secureTextEntry value={form.newPassword} error={fields.newPassword?.[0]} onChangeText={(v) => setForm({ ...form, newPassword: v })} />
      {!!error && <ErrorBanner message={error} />}
      <PrimaryButton label="Change password" disabled={busy} onPress={change} />
      {changed && <Text accessibilityLiveRegion="polite" style={styles.saved}>Password changed.</Text>}
      <OutlineButton label="Log out" onPress={logout} />
    </Screen>
  );
}

const styles = StyleSheet.create({
  name: { ...typography.heading, color: colors.charcoal },
  meta: { ...typography.body, color: colors.textMuted },
  heading: { ...typography.heading, color: colors.charcoal },
  saved: { ...typography.body, color: colors.success },
});
