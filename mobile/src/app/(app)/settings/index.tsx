import { useState } from 'react';
import { View } from 'react-native';
import { api } from '@/api/client';
import { useLoad, useSubmit } from '@/api/hooks';
import { CatalogList } from '@/components/CatalogList';
import { PrimaryButton } from '@/components/Buttons';
import { ErrorBanner } from '@/components/ErrorBanner';
import { FormField } from '@/components/FormField';
import { Screen } from '@/components/Screen';
import { num } from '@/lib/format';
import { spacing } from '@/theme';
import type { SettingsDto, UnitDto } from '@/types/api';

const settingFields: { key: keyof SettingsDto; label: string; numeric: boolean }[] = [
  { key: 'garageName', label: 'Garage name', numeric: false },
  { key: 'currency', label: 'Currency', numeric: false },
  { key: 'defaultMinimumStockLevel', label: 'Default minimum stock level', numeric: true },
  { key: 'passwordMinLength', label: 'Minimum password length', numeric: true },
  { key: 'lockoutLimit', label: 'Failed logins before lockout', numeric: true },
  { key: 'sessionTimeoutMinutes', label: 'Session timeout (minutes)', numeric: true },
];

export default function Settings() {
  const settings = useLoad<SettingsDto>('/api/settings');
  const units = useLoad<UnitDto[]>('/api/units');
  return (
    <Screen title="Settings">
      {!!(settings.error || units.error) && <ErrorBanner message={(settings.error ?? units.error)!} />}
      {settings.data && <SettingsForm initial={settings.data} />}
      <CatalogList
        title="Units of measure" path="/api/units" idKey="unitId"
        fields={[{ key: 'name', label: 'Name' }, { key: 'abbreviation', label: 'Abbreviation' }]}
        items={units.data ?? []} onChanged={units.reload}
      />
    </Screen>
  );
}

function SettingsForm({ initial }: { initial: SettingsDto }) {
  const [form, setForm] = useState<Record<string, string>>(Object.fromEntries(Object.entries(initial).map(([k, v]) => [k, String(v)])));
  const [saved, setSaved] = useState(false);
  const { busy, error, fields, run } = useSubmit();
  const save = async () => {
    const body = Object.fromEntries(settingFields.map((f) => [f.key, f.numeric ? num(form[f.key]) : form[f.key]]));
    setSaved(await run(() => api.put('/api/settings', body)));
  };
  return (
    <View style={{ gap: spacing.md }}>
      {!!error && <ErrorBanner message={error} />}
      {settingFields.map((f) => (
        <FormField
          key={f.key} label={f.label} value={form[f.key]} error={fields[f.key]?.[0]} keyboardType={f.numeric ? 'number-pad' : 'default'}
          onChangeText={(v) => { setSaved(false); setForm({ ...form, [f.key]: v }); }}
        />
      ))}
      <PrimaryButton label={saved ? 'Saved' : 'Save settings'} disabled={busy} onPress={save} />
    </View>
  );
}
