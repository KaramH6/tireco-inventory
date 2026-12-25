import { StyleSheet, Text, View } from 'react-native';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { api } from '@/api/client';
import { useLoad, useSubmit } from '@/api/hooks';
import { useAuth } from '@/auth/AuthContext';
import { OutlineButton, PrimaryButton } from '@/components/Buttons';
import { Card } from '@/components/Card';
import { confirmDialog } from '@/components/ConfirmDialog';
import { ErrorBanner } from '@/components/ErrorBanner';
import { Screen } from '@/components/Screen';
import { StatusBadge } from '@/components/StatusBadge';
import { date, movementLabel, stockBadge } from '@/lib/format';
import { useMoney } from '@/settings/SettingsContext';
import { colors, spacing, typography } from '@/theme';
import type { ProductDetail } from '@/types/api';

const Fact = ({ label, value }: { label: string; value: string }) => (
  <View style={styles.fact}><Text style={styles.meta}>{label}</Text><Text style={styles.value}>{value}</Text></View>
);

export default function ProductDetails() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const router = useRouter();
  const isManager = useAuth().role === 'Inventory Manager';
  const { data: p, error: loadError, setData } = useLoad<ProductDetail>(`/api/products/${id}`);
  const { busy, error, run } = useSubmit();
  const money = useMoney();

  const toggleActive = async () => {
    if (!p) return;
    const verb = p.isActive ? 'deactivate' : 'activate';
    const label = p.isActive ? 'Deactivate' : 'Activate';
    await run(async () => setData(await api.post<ProductDetail>(`/api/products/${id}/${verb}`)),
      () => confirmDialog(`${label} ${p.name}?`, 'You can change this later.', label));
  };
  const remove = async () => {
    if (!p) return;
    const ask = () => confirmDialog(`Delete ${p.name}?`, 'Products with stock movements cannot be deleted, only deactivated.', 'Delete');
    if (await run(() => api.delete(`/api/products/${id}`), ask)) router.back();
  };

  const badge = p && stockBadge[p.status];
  return (
    <Screen title={p?.name ?? 'Product'} back>
      {!!(loadError || error) && <ErrorBanner message={loadError ?? error} />}
      {p && badge && (
        <>
          <Card style={{ gap: spacing.sm }}>
            <Text style={styles.meta}>{p.code}</Text>
            <View style={styles.badges}>
              <StatusBadge label={badge.label} tone={badge.tone} />
              {!p.isActive && <StatusBadge label="Inactive" tone="neutral" />}
            </View>
            <View style={styles.facts}>
              <Fact label="On hand" value={`${p.quantityOnHand} ${p.unitAbbreviation}`} />
              <Fact label="Minimum" value={String(p.minimumStockLevel)} />
              <Fact label="Category" value={p.categoryName} />
              <Fact label="Unit price" value={money(p.unitPrice)} />
            </View>
            {!!p.description && <Text style={styles.value}>{p.description}</Text>}
          </Card>

          {isManager && (
            <View style={{ gap: spacing.sm }}>
              <PrimaryButton label="Edit product" onPress={() => router.navigate({ pathname: '/products/form', params: { id } })} />
              <OutlineButton label={p.isActive ? 'Deactivate' : 'Activate'} disabled={busy} onPress={toggleActive} />
              <OutlineButton label="Delete" disabled={busy} onPress={remove} />
            </View>
          )}

          <Text accessibilityRole="header" style={styles.heading}>Recent movements</Text>
          <Card style={{ padding: 0 }}>
            {p.recentMovements.map((m) => (
              <View key={m.movementId} style={styles.movement}>
                <View style={{ flex: 1 }}>
                  <Text style={styles.value}>{movementLabel[m.movementType]}{m.reason ? ` · ${m.reason}` : ''}</Text>
                  <Text style={styles.meta}>{date(m.movementDate)} · {m.userName}</Text>
                  {!!(m.supplierName || m.deliveryNoteNo) && (
                    <Text style={styles.meta}>{[m.supplierName, m.deliveryNoteNo && `Delivery note ${m.deliveryNoteNo}`].filter(Boolean).join(' · ')}</Text>
                  )}
                </View>
                <Text style={[styles.qty, { color: m.quantity < 0 ? colors.danger : colors.success }]}>{m.quantity > 0 ? `+${m.quantity}` : m.quantity}</Text>
              </View>
            ))}
            {!p.recentMovements.length && <Text style={[styles.meta, { padding: spacing.md }]}>No movements yet.</Text>}
          </Card>
        </>
      )}
    </Screen>
  );
}

const styles = StyleSheet.create({
  badges: { flexDirection: 'row', gap: spacing.sm },
  facts: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.md },
  fact: { width: '45%', flexGrow: 1 },
  meta: { ...typography.caption, color: colors.textMuted },
  value: { ...typography.body, color: colors.text, fontWeight: '600' },
  heading: { ...typography.heading, color: colors.charcoal },
  movement: { flexDirection: 'row', alignItems: 'center', gap: spacing.md, padding: spacing.md, borderBottomWidth: 1, borderBottomColor: colors.surfaceMuted },
  qty: { ...typography.heading },
});
