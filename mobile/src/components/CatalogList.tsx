import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { api } from '@/api/client';
import { useSubmit } from '@/api/hooks';
import { Card } from '@/components/Card';
import { confirmDialog } from '@/components/ConfirmDialog';
import { DarkButton, PrimaryButton, TextButton } from '@/components/Buttons';
import { ErrorBanner } from '@/components/ErrorBanner';
import { FormField } from '@/components/FormField';
import { colors, spacing, typography } from '@/theme';

type Field = { key: string; label: string };
type Props = { title: string; path: string; idKey: string; fields: Field[]; items: Record<string, string | number>[]; onChanged: () => void };

// Add / rename / delete list shared by Categories and Units of measure.
export function CatalogList({ title, path, idKey, fields, items, onChanged }: Props) {
  const empty = Object.fromEntries(fields.map((f) => [f.key, '']));
  const [form, setForm] = useState<Record<string, string>>(empty);
  const [editing, setEditing] = useState<string | number | null>(null);
  const { busy, error, fields: fieldErrors, run } = useSubmit();

  const stopEditing = () => { setEditing(null); setForm(empty); };
  const save = async () => {
    const ok = await run(() => (editing === null ? api.post(path, form) : api.put(`${path}/${editing}`, form)));
    if (ok) { stopEditing(); onChanged(); }
  };
  const remove = async (id: string | number, name: string) => {
    if (!(await run(() => api.delete(`${path}/${id}`), () => confirmDialog(`Delete ${name}?`, 'This cannot be undone.', 'Delete')))) return;
    if (editing === id) stopEditing();
    onChanged();
  };
  const edit = (item: Record<string, string | number>) => {
    setEditing(item[idKey]);
    setForm(Object.fromEntries(fields.map((f) => [f.key, String(item[f.key])])));
  };

  return (
    <View style={{ gap: spacing.md }}>
      <Text accessibilityRole="header" style={styles.heading}>{title}</Text>
      <Card style={{ padding: 0 }}>
        {items.map((item) => (
          <View key={item[idKey]} style={styles.row}>
            <Text style={styles.name}>{fields.map((f) => item[f.key]).join(' · ')}</Text>
            <TextButton label="Edit" accessibilityLabel={`Edit ${item[fields[0].key]}`} onPress={() => edit(item)} />
            <TextButton label="Delete" accessibilityLabel={`Delete ${item[fields[0].key]}`} onPress={() => remove(item[idKey], String(item[fields[0].key]))} />
          </View>
        ))}
      </Card>
      {!!error && <ErrorBanner message={error} />}
      {fields.map((f) => (
        <FormField key={f.key} label={f.label} value={form[f.key]} error={fieldErrors[f.key]?.[0]} onChangeText={(v) => setForm({ ...form, [f.key]: v })} />
      ))}
      <PrimaryButton label={editing === null ? 'Add' : 'Save changes'} disabled={busy} onPress={save} />
      {editing !== null && <DarkButton label="Cancel" onPress={stopEditing} />}
    </View>
  );
}

const styles = StyleSheet.create({
  heading: { ...typography.heading, color: colors.charcoal },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.md, padding: spacing.md, borderBottomWidth: 1, borderBottomColor: colors.surfaceMuted },
  name: { flex: 1, ...typography.body, color: colors.text },
});
