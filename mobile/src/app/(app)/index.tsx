import { Pressable, StyleSheet, Text, View } from 'react-native';
import { useRouter } from 'expo-router';
import { useLoad } from '@/api/hooks';
import { useAuth } from '@/auth/AuthContext';
import { TextButton } from '@/components/Buttons';
import { Card } from '@/components/Card';
import { ErrorBanner } from '@/components/ErrorBanner';
import { ProductRow } from '@/components/ProductRow';
import { Screen } from '@/components/Screen';
import { StatusBadge } from '@/components/StatusBadge';
import { initials } from '@/lib/format';
import { useMoney, useSettings } from '@/settings/SettingsContext';
import { colors, radius, spacing, typography } from '@/theme';
import type { DashboardDto, JobListItem } from '@/types/api';

const greeting = () => {
  const hour = new Date().getHours();
  return hour < 12 ? 'Good morning' : hour < 18 ? 'Good afternoon' : 'Good evening';
};

export default function Home() {
  const { user, role } = useAuth();
  const router = useRouter();
  const { settings } = useSettings();
  const money = useMoney();
  const { data, error } = useLoad<DashboardDto>('/api/dashboard');
  // The Administrator has no products or jobs, only the counts.
  const showsWork = role === 'Inventory Manager' || role === 'Storekeeper';
  const { data: jobs } = useLoad<JobListItem[]>(showsWork ? '/api/jobs' : null, { status: 'Open' });
  const stats = data && ([
    [data.totalProducts, 'Total Products'], [data.lowStockCount, 'Low Stock'],
    [data.outOfStockCount, 'Out of Stock'], [data.openJobs, 'Open Jobs'],
  ] as const);

  return (
    <Screen>
      <View style={styles.top}>
        <View style={{ flex: 1 }}>
          <Text style={styles.garage}>{settings?.garageName}</Text>
          <Text accessibilityRole="header" style={styles.greeting}>{greeting()}, {user?.fullName.split(' ')[0]}</Text>
        </View>
        {/* Only the Manager has no Account tab, so only their avatar is a button. */}
        <Pressable
          disabled={role !== 'Inventory Manager'} accessibilityRole="button" accessibilityLabel="Account"
          onPress={() => router.navigate('/account')} style={styles.avatar}>
          <Text style={styles.avatarText}>{initials(user?.fullName ?? '')}</Text>
        </Pressable>
      </View>
      {role && <StatusBadge label={role} tone="accent" />}
      {!!error && <ErrorBanner message={error} />}
      <View style={styles.grid}>
        {stats?.map(([n, label]) => (
          <Card key={label} style={styles.stat}>
            <Text style={styles.statNumber}>{n}</Text>
            <Text style={styles.statLabel}>{label}</Text>
          </Card>
        ))}
      </View>

      {showsWork && data && (
        <>
          <View style={styles.sectionHead}>
            <Text accessibilityRole="header" style={styles.section}>Low-Stock Alerts</Text>
            <TextButton label="View all" onPress={() => router.navigate('/products/low-stock', { withAnchor: true })} />
          </View>
          <Card style={{ padding: 0 }}>
            {data.lowStockItems.slice(0, 3).map((p) => (
              <ProductRow key={p.productId} product={p} compact onPress={() => router.navigate(`/products/${p.productId}`, { withAnchor: true })} />
            ))}
            {!data.lowStockItems.length && <Text style={styles.empty}>Nothing is running low.</Text>}
          </Card>

          <View style={styles.sectionHead}>
            <Text accessibilityRole="header" style={styles.section}>Open Jobs</Text>
            <TextButton label="View all" onPress={() => router.navigate('/jobs')} />
          </View>
          <Card style={{ padding: 0 }}>
            {jobs?.slice(0, 3).map((j) => (
              <Pressable
                key={j.jobId} accessibilityRole="button" accessibilityLabel={`${j.jobNumber}, ${j.plateNumber}, parts ${money(j.totalPartsCost)}`}
                onPress={() => router.navigate(`/jobs/${j.jobId}`, { withAnchor: true })} style={styles.job}>
                <Text style={styles.plate}>{j.plateNumber} · {j.make} {j.model}</Text>
                <Text style={styles.cost}>{money(j.totalPartsCost)}</Text>
              </Pressable>
            ))}
            {jobs && !jobs.length && <Text style={styles.empty}>No open jobs.</Text>}
          </Card>
        </>
      )}
    </Screen>
  );
}

const styles = StyleSheet.create({
  top: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: spacing.md },
  garage: { ...typography.label, color: colors.primary },
  greeting: { ...typography.title, color: colors.charcoal },
  avatar: { width: 40, height: 40, borderRadius: radius.pill, backgroundColor: colors.charcoal, alignItems: 'center', justifyContent: 'center' },
  avatarText: { ...typography.label, color: colors.primaryText },
  grid: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.md },
  stat: { width: '47%', flexGrow: 1, gap: 2 },
  statNumber: { ...typography.title, color: colors.primary },
  statLabel: { ...typography.body, color: colors.textMuted },
  sectionHead: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' },
  section: { ...typography.heading, color: colors.charcoal },
  empty: { ...typography.body, color: colors.textMuted, padding: spacing.md },
  job: { flexDirection: 'row', justifyContent: 'space-between', gap: spacing.md, padding: spacing.md, borderBottomWidth: 1, borderBottomColor: colors.surfaceMuted },
  plate: { ...typography.body, color: colors.text, flex: 1 },
  cost: { ...typography.heading, color: colors.primary },
});
