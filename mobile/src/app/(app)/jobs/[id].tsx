import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { useLocalSearchParams } from 'expo-router';
import { api } from '@/api/client';
import { useLoad, useSubmit } from '@/api/hooks';
import { OutlineButton, PrimaryButton } from '@/components/Buttons';
import { Card } from '@/components/Card';
import { confirmDialog } from '@/components/ConfirmDialog';
import { ErrorBanner } from '@/components/ErrorBanner';
import { ProductPicker } from '@/components/ProductPicker';
import { Screen } from '@/components/Screen';
import { Stepper } from '@/components/Stepper';
import { StatusBadge } from '@/components/StatusBadge';
import { date } from '@/lib/format';
import { useMoney } from '@/settings/SettingsContext';
import { colors, spacing, typography } from '@/theme';
import type { JobDetail, ProductListItem } from '@/types/api';

const Fact = ({ label, value }: { label: string; value: string }) => (
  <View style={styles.fact}><Text style={styles.meta}>{label}</Text><Text style={styles.value}>{value}</Text></View>
);

export default function JobDetails() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const { data: job, error: loadError, setData } = useLoad<JobDetail>(`/api/jobs/${id}`);
  const { busy, error, fields, run, clear } = useSubmit();
  const money = useMoney();
  const [issuing, setIssuing] = useState(false);
  const [product, setProduct] = useState<ProductListItem | null>(null);
  const [quantity, setQuantity] = useState(1);

  const stopIssuing = () => { setIssuing(false); setProduct(null); setQuantity(1); clear(); };
  const issue = async () => {
    if (!product) return;
    const ask = () => confirmDialog('Issue part', `Issue ${quantity} × ${product.name} to this job? Stock is reduced immediately.`, 'Issue');
    if (await run(async () => setData(await api.post<JobDetail>(`/api/jobs/${id}/parts`, { productId: product.productId, quantity })), ask)) {
      stopIssuing();
    }
  };
  const close = async () => {
    await run(async () => setData(await api.post<JobDetail>(`/api/jobs/${id}/close`)),
      () => confirmDialog('Close job', 'No more parts can be issued once the job is closed.', 'Close job'));
  };

  return (
    <Screen title={job?.jobNumber ?? 'Job'} back action={job && <StatusBadge label={job.status} tone={job.status === 'Open' ? 'success' : 'neutral'} />}>
      {!!loadError && <ErrorBanner message={loadError} />}
      {job && (
        <>
          <Card style={{ gap: spacing.md }}>
            <View style={styles.plateRow}><Text style={styles.meta}>Plate</Text><Text style={styles.plate}>{job.plateNumber}</Text></View>
            <View style={styles.facts}>
              <Fact label="Make" value={job.make} /><Fact label="Model" value={job.model} />
              <Fact label="Opened" value={date(job.dateOpened)} /><Fact label="Opened by" value={job.openedByName} />
            </View>
          </Card>

          <Text accessibilityRole="header" style={styles.heading}>Parts Issued</Text>
          <Card style={{ padding: 0 }}>
            {job.parts.map((p) => (
              <View key={p.movementId} style={styles.part}>
                <View style={{ flex: 1 }}>
                  <Text style={styles.value}>{p.productName}</Text>
                  <Text style={styles.meta}>{p.quantity} × {money(p.unitPrice)}</Text>
                </View>
                <Text style={styles.price}>{money(p.lineTotal)}</Text>
              </View>
            ))}
            {!job.parts.length && <Text style={[styles.meta, { padding: spacing.md }]}>No parts issued yet.</Text>}
            <View style={[styles.part, { backgroundColor: colors.surfaceMuted }]}>
              <Text style={[styles.value, { flex: 1 }]}>Total parts cost</Text>
              <Text style={styles.price}>{money(job.totalPartsCost)}</Text>
            </View>
          </Card>

          {!!error && <ErrorBanner message={error} />}
          {job.status === 'Open' && (
            issuing ? (
              <Card style={{ gap: spacing.md }}>
                <ProductPicker selected={product} onSelect={setProduct} />
                <Stepper label="Quantity" value={quantity} onChange={setQuantity} />
                {!!(fields.productId ?? fields.quantity) && <Text style={styles.error}>{(fields.productId ?? fields.quantity)[0]}</Text>}
                <PrimaryButton label="Issue part" disabled={busy || !product || !Number.isFinite(quantity)} onPress={issue} />
                <OutlineButton label="Cancel" onPress={stopIssuing} />
              </Card>
            ) : (
              <View style={{ gap: spacing.sm }}>
                <PrimaryButton label="+ Issue Part" onPress={() => setIssuing(true)} />
                <OutlineButton label="Close Job" disabled={busy} onPress={close} />
              </View>
            )
          )}
        </>
      )}
    </Screen>
  );
}

const styles = StyleSheet.create({
  plateRow: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  plate: { ...typography.title, color: colors.primary },
  facts: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.md },
  fact: { width: '45%', flexGrow: 1 },
  meta: { ...typography.caption, color: colors.textMuted },
  value: { ...typography.body, color: colors.text, fontWeight: '600' },
  heading: { ...typography.heading, color: colors.charcoal },
  part: { flexDirection: 'row', alignItems: 'center', gap: spacing.md, padding: spacing.md, borderBottomWidth: 1, borderBottomColor: colors.surfaceMuted },
  price: { ...typography.heading, color: colors.primary },
  error: { ...typography.label, color: colors.danger },
});
