import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { useRouter } from 'expo-router';
import { api } from '@/api/client';
import { useDebounced, useLoad, useSubmit } from '@/api/hooks';
import { DarkButton, TextButton } from '@/components/Buttons';
import { Card } from '@/components/Card';
import { ErrorBanner } from '@/components/ErrorBanner';
import { Screen } from '@/components/Screen';
import { SearchBar } from '@/components/SearchBar';
import { StatusBadge } from '@/components/StatusBadge';
import { initials } from '@/lib/format';
import { colors, radius, spacing, typography } from '@/theme';
import type { UserDto } from '@/types/api';

export const userStatus = (u: UserDto) =>
  u.isLocked ? { label: 'Locked', tone: 'danger' as const }
    : u.isActive ? { label: 'Active', tone: 'success' as const } : { label: 'Inactive', tone: 'neutral' as const };

export default function Users() {
  const router = useRouter();
  const [search, setSearch] = useState('');
  const { data, error: loadError, reload } = useLoad<UserDto[]>('/api/users', { search: useDebounced(search) });
  const { error, run } = useSubmit();
  const unlock = async (id: number) => { if (await run(() => api.post(`/api/users/${id}/unlock`))) reload(); };

  return (
    <Screen title="Users" action={<DarkButton label="+ Add User" onPress={() => router.navigate('/users/form')} />}>
      <SearchBar value={search} onChangeText={setSearch} placeholder="Search users" />
      {!!(loadError || error) && <ErrorBanner message={(loadError ?? error)!} />}
      <Card style={{ padding: 0 }}>
        {data?.map((u) => {
          const status = userStatus(u);
          return (
            <View key={u.userId} style={styles.row}>
              <Pressable
                accessibilityRole="button" accessibilityLabel={`Edit ${u.fullName}`}
                onPress={() => router.navigate({ pathname: '/users/form', params: { id: u.userId } })} style={styles.main}>
                <View style={styles.avatar}><Text style={styles.avatarText}>{initials(u.fullName)}</Text></View>
                <View style={{ flex: 1, gap: 2 }}>
                  <Text style={styles.name}>{u.fullName}</Text>
                  <Text style={styles.meta}>@{u.username}</Text>
                  <StatusBadge label={u.roleName} tone="accent" />
                </View>
              </Pressable>
              <View style={{ alignItems: 'flex-end', gap: spacing.sm }}>
                <StatusBadge label={status.label} tone={status.tone} />
                {u.isLocked && <TextButton label="Unlock" accessibilityLabel={`Unlock ${u.fullName}`} onPress={() => unlock(u.userId)} />}
              </View>
            </View>
          );
        })}
      </Card>
    </Screen>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', gap: spacing.md, padding: spacing.md, borderBottomWidth: 1, borderBottomColor: colors.surfaceMuted },
  main: { flex: 1, flexDirection: 'row', gap: spacing.md },
  avatar: { width: 36, height: 36, borderRadius: radius.pill, backgroundColor: colors.charcoal, alignItems: 'center', justifyContent: 'center' },
  avatarText: { ...typography.label, color: colors.primaryText },
  name: { ...typography.heading, fontSize: 15, color: colors.text },
  meta: { ...typography.caption, color: colors.textMuted },
});
