import { useState } from 'react';
import { View } from 'react-native';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { api } from '@/api/client';
import { useLoad, useSubmit } from '@/api/hooks';
import { OutlineButton, PrimaryButton } from '@/components/Buttons';
import { confirmDialog } from '@/components/ConfirmDialog';
import { ErrorBanner } from '@/components/ErrorBanner';
import { FormField } from '@/components/FormField';
import { Screen } from '@/components/Screen';
import { Select } from '@/components/Select';
import { spacing } from '@/theme';
import type { RoleDto, UserDto } from '@/types/api';

// Add (no id) or edit (id) a user. Username is fixed after creation; the first password is set on create.
export default function UserFormScreen() {
  const { id } = useLocalSearchParams<{ id?: string }>();
  const roles = useLoad<RoleDto[]>('/api/roles');
  const user = useLoad<UserDto>(id ? `/api/users/${id}` : null);
  return (
    <Screen title={id ? 'Edit User' : 'Add User'} back>
      {!!(roles.error || user.error) && <ErrorBanner message={(roles.error ?? user.error)!} />}
      {roles.data && (!id || user.data) && <UserForm roles={roles.data} user={user.data} />}
    </Screen>
  );
}

function UserForm({ roles, user }: { roles: RoleDto[]; user?: UserDto }) {
  const router = useRouter();
  const { busy, error, fields, run } = useSubmit();
  const [fullName, setFullName] = useState(user?.fullName ?? '');
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [roleId, setRoleId] = useState(user?.roleId ?? roles[0]?.roleId);

  const save = async () => {
    const ok = await run(() => user
      ? api.put(`/api/users/${user.userId}`, { fullName, roleId })
      : api.post('/api/users', { fullName, username, roleId, password }));
    if (ok) router.back();
  };
  const toggleActive = async () => {
    if (!user) return;
    const verb = user.isActive ? 'deactivate' : 'activate';
    if (!(await confirmDialog(`${verb === 'deactivate' ? 'Deactivate' : 'Activate'} ${user.fullName}?`, 'The user can be changed back later.', 'Confirm'))) return;
    if (await run(() => api.post(`/api/users/${user.userId}/${verb}`))) router.back();
  };
  const resetPassword = async () => {
    if (user && await run(() => api.post(`/api/users/${user.userId}/reset-password`, { newPassword: password }))) {
      setPassword('');
      router.back();
    }
  };

  return (
    <View style={{ gap: spacing.md }}>
      {!!error && <ErrorBanner message={error} />}
      <FormField label="Full name" value={fullName} onChangeText={setFullName} error={fields.fullName?.[0]} />
      {!user && <FormField label="Username" value={username} onChangeText={setUsername} autoCapitalize="none" error={fields.username?.[0]} />}
      <Select label="Role" value={roleId} onChange={setRoleId} error={fields.roleId?.[0]} options={roles.map((r) => ({ label: r.roleName, value: r.roleId }))} />
      <FormField
        label={user ? 'New password (to reset)' : 'First password'} secureTextEntry value={password} onChangeText={setPassword}
        error={fields.password?.[0] ?? fields.newPassword?.[0]}
      />
      <PrimaryButton label={user ? 'Save changes' : 'Add user'} disabled={busy} onPress={save} />
      {user && (
        <>
          <OutlineButton label="Reset password" disabled={busy || !password} onPress={resetPassword} />
          <OutlineButton label={user.isActive ? 'Deactivate user' : 'Activate user'} disabled={busy} onPress={toggleActive} />
        </>
      )}
    </View>
  );
}
