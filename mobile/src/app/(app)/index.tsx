import { Pressable, StyleSheet, Text, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { useRouter, type Href } from 'expo-router';
import { useLoad } from '@/api/hooks';
import { useAuth } from '@/auth/AuthContext';
import { TextButton } from '@/components/Buttons';
import { Card } from '@/components/Card';
import { ErrorBanner } from '@/components/ErrorBanner';
import { ProductRow } from '@/components/ProductRow';
import { Screen } from '@/components/Screen';
import { StatusBadge } from '@/components/StatusBadge';
import { initials } from '@/lib/format';
import { colors, radius, spacing, typography } from '@/theme';
import type { DashboardDto, Role } from '@/types/api';

type Action = { label: string; icon: keyof typeof Ionicons.glyphMap; href: Href };
const actions: Action[] = [
  { label: 'Stock In', icon: 'arrow-up-outline', href: { pathname: '/stock', params: { tab: 'StockIn' } } },
  { label: 'Stock Out', icon: 'arrow-down-outline', href: { pathname: '/stock', params: { tab: 'StockOut' } } },
  { label: 'Open Job', icon: 'car-outline', href: '/jobs/new' },
  { label: 'Reports', icon: 'bar-chart-outline', href: '/reports' },
];
// Quick actions per role. Administrator sees counts only.
const roleActions: Partial<Record<Role, string[]>> = {
  'Inventory Manager': ['Stock In', 'Stock Out', 'Open Job', 'Reports'],
  Storekeeper: ['Stock In', 'Stock Out', 'Open Job'],
};

const greeting = () => {
  const hour = new Date().getHours();
  return hour < 12 ? 'Good morning' : hour < 18 ? 'Good afternoon' : 'Good evening';
};

export default function Home() {
  const { user, role } = useAuth();
  const router = useRouter();
  const { data, error } = useLoad<DashboardDto>('/api/dashboard');
  const allowed = role && roleActions[role];
  const stats = data && ([
    [data.totalProducts, 'Total Products'], [data.lowStockCount, 'Low Stock'],
    [data.outOfStockCount, 'Out of Stock'], [data.openJobs, 'Open Jobs'],
  ] as const);

  return (
    <Screen>
      <View style={styles.top}>
        <Text accessibilityRole="header" style={styles.greeting}>{greeting()}, {user?.fullName.split(' ')[0]}</Text>
        {/* Only the Manager has no Account tab, so only their avatar is a button. */}
        <Pressable
          disabled={role !== 'Inventory Manager'} accessibilityRole="button" accessibilityLabel="Account"
          onPress={() => router.push('/account')} style={styles.avatar}>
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

      {allowed && data && (
        <>
          <View style={styles.sectionHead}>
            <Text accessibilityRole="header" style={styles.section}>Low-Stock Alerts</Text>
            <TextButton label="View all" onPress={() => router.push('/products/low-stock')} />
          </View>
          <Card style={{ padding: 0 }}>
            {data.lowStockItems.slice(0, 3).map((p) => (
              <ProductRow key={p.productId} product={p} compact onPress={() => router.push(`/products/${p.productId}`)} />
            ))}
            {!data.lowStockItems.length && <Text style={styles.empty}>Nothing is running low.</Text>}
          </Card>

          <Text accessibilityRole="header" style={styles.section}>Quick Actions</Text>
          <View style={styles.actions}>
            {actions.filter((a) => allowed.includes(a.label)).map((a) => (
              <Pressable key={a.label} accessibilityRole="button" accessibilityLabel={a.label} onPress={() => router.push(a.href)} style={styles.action}>
                <View style={styles.actionIcon}><Ionicons name={a.icon} size={18} color={colors.primary} /></View>
                <Text style={styles.actionLabel}>{a.label}</Text>
              </Pressable>
            ))}
          </View>
        </>
      )}
    </Screen>
  );
}

const styles = StyleSheet.create({
  top: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: spacing.md },
  greeting: { ...typography.title, color: colors.charcoal, flex: 1 },
  avatar: { width: 40, height: 40, borderRadius: radius.pill, backgroundColor: colors.charcoal, alignItems: 'center', justifyContent: 'center' },
  avatarText: { ...typography.label, color: colors.primaryText },
  grid: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.md },
  stat: { width: '47%', flexGrow: 1, gap: 2 },
  statNumber: { ...typography.title, color: colors.primary },
  statLabel: { ...typography.body, color: colors.textMuted },
  sectionHead: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' },
  section: { ...typography.heading, color: colors.charcoal },
  empty: { ...typography.body, color: colors.textMuted, padding: spacing.md },
  actions: { flexDirection: 'row', gap: spacing.sm },
  action: { flex: 1, alignItems: 'center', gap: spacing.xs, padding: spacing.md, backgroundColor: colors.surface, borderColor: colors.border, borderWidth: 1, borderRadius: radius.md },
  actionIcon: { width: 32, height: 32, borderRadius: radius.sm, backgroundColor: colors.selection, alignItems: 'center', justifyContent: 'center' },
  actionLabel: { ...typography.caption, color: colors.text },
});
