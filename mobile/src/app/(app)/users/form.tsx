import { useState } from 'react';
import { View } from 'react-native';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { api, ApiError } from '@/api/client';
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
    const ok = await run(async () => {
      if (!user) return api.post('/api/users', { fullName, username, roleId, password });
      // Never drop a typed password quietly, and never send one the admin did not ask to reset.
      if (password) throw new ApiError(400, '', { password: ['Press Reset password to use it, or clear this box.'] });
      return api.put(`/api/users/${user.userId}`, { fullName, roleId });
    });
    if (ok) router.back();
  };
  const toggleActive = async () => {
    if (!user) return;
    const verb = user.isActive ? 'deactivate' : 'activate';
    const ask = () => confirmDialog(`${verb === 'deactivate' ? 'Deactivate' : 'Activate'} ${user.fullName}?`, 'The user can be changed back later.', 'Confirm');
    if (await run(() => api.post(`/api/users/${user.userId}/${verb}`), ask)) router.back();
  };
  const resetPassword = async () => {
    if (user && await run(() => api.post(`/api/users/${user.userId}/reset-password`, { newPassword: password }))) {
      setPassword('');
      router.back();
    }
  };

  return (
    <View style={{ gap: spacing.md }}>
      <FormField label="Full name" value={fullName} onChangeText={setFullName} error={fields.fullName?.[0]} />
      {!user && <FormField label="Username" value={username} onChangeText={setUsername} autoCapitalize="none" autoCorrect={false} error={fields.username?.[0]} />}
      <Select label="Role" value={roleId} onChange={setRoleId} error={fields.roleId?.[0]} options={roles.map((r) => ({ label: r.roleName, value: r.roleId }))} />
      <FormField
        label={user ? 'New password (to reset)' : 'First password'} secureTextEntry autoComplete="new-password" value={password} onChangeText={setPassword}
        error={fields.password?.[0] ?? fields.newPassword?.[0]}
      />
      {!!error && <ErrorBanner message={error} />}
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
