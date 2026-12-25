import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { useRouter } from 'expo-router';
import { useDebounced, useLoad } from '@/api/hooks';
import { DarkButton } from '@/components/Buttons';
import { Card } from '@/components/Card';
import { Chips } from '@/components/Chips';
import { ErrorBanner } from '@/components/ErrorBanner';
import { Screen } from '@/components/Screen';
import { SearchBar } from '@/components/SearchBar';
import { StatusBadge } from '@/components/StatusBadge';
import { date } from '@/lib/format';
import { useMoney } from '@/settings/SettingsContext';
import { colors, spacing, typography } from '@/theme';
import type { JobListItem, JobStatus } from '@/types/api';

const filters: { label: string; value: JobStatus | undefined }[] = [
  { label: 'Open', value: 'Open' }, { label: 'Closed', value: 'Closed' }, { label: 'All', value: undefined },
];

export default function Jobs() {
  const router = useRouter();
  const money = useMoney();
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState<JobStatus | undefined>('Open');
  const { data, error } = useLoad<JobListItem[]>('/api/jobs', { status, search: useDebounced(search) });
  return (
    <Screen title="Jobs" action={<DarkButton label="+ Open Job" onPress={() => router.navigate('/jobs/new')} />}>
      <SearchBar value={search} onChangeText={setSearch} placeholder="Search by plate or job number" />
      <Chips options={filters} value={status} onChange={setStatus} />
      {!!error && <ErrorBanner message={error} />}
      <Card style={{ padding: 0 }}>
        {data?.map((j) => (
          <Pressable
            key={j.jobId} accessibilityRole="button" accessibilityLabel={`${j.jobNumber}, ${j.plateNumber}, ${j.status}`}
            onPress={() => router.navigate(`/jobs/${j.jobId}`)} style={styles.row}>
            <View style={{ flex: 1, gap: 2 }}>
              <Text style={styles.number}>{j.jobNumber}</Text>
              <Text style={styles.value}>{j.plateNumber} · {j.make} {j.model}</Text>
              <Text style={styles.meta}>Opened {date(j.dateOpened)}</Text>
            </View>
            <View style={{ alignItems: 'flex-end', gap: 4 }}>
              <StatusBadge label={j.status} tone={j.status === 'Open' ? 'success' : 'neutral'} />
              <Text style={styles.cost}>{money(j.totalPartsCost)}</Text>
            </View>
          </Pressable>
        ))}
        {data && !data.length && <Text style={[styles.meta, { padding: spacing.md }]}>No jobs found.</Text>}
      </Card>
    </Screen>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', gap: spacing.md, padding: spacing.md, borderBottomWidth: 1, borderBottomColor: colors.surfaceMuted },
  number: { ...typography.heading, color: colors.charcoal },
  value: { ...typography.body, color: colors.text },
  meta: { ...typography.caption, color: colors.textMuted },
  cost: { ...typography.heading, color: colors.primary },
});
