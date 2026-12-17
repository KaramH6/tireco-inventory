import { useState } from 'react';
import { StyleSheet, Text } from 'react-native';
import { api } from '@/api/client';
import { useSubmit } from '@/api/hooks';
import { useAuth } from '@/auth/AuthContext';
import { PrimaryButton } from '@/components/Buttons';
import { Chips } from '@/components/Chips';
import { confirmDialog } from '@/components/ConfirmDialog';
import { ErrorBanner } from '@/components/ErrorBanner';
import { FormField } from '@/components/FormField';
import { ProductPicker } from '@/components/ProductPicker';
import { Screen } from '@/components/Screen';
import { Stepper } from '@/components/Stepper';
import { colors, radius, spacing, typography } from '@/theme';
import type { MovementResult, MovementType, ProductListItem } from '@/types/api';

const tabs: { label: string; value: MovementType }[] = [
  { label: 'Stock In', value: 'StockIn' }, { label: 'Stock Out', value: 'StockOut' }, { label: 'Adjustment', value: 'Adjustment' },
];
const endpoints: Record<MovementType, string> = {
  StockIn: '/api/stock-movements/stock-in', StockOut: '/api/stock-movements/stock-out', Adjustment: '/api/stock-movements/adjustment',
};

export default function Stock() {
  const { role } = useAuth();
  const [tab, setTab] = useState<MovementType>('StockIn');
  const [product, setProduct] = useState<ProductListItem | null>(null);
  const [quantity, setQuantity] = useState(1);
  const [supplier, setSupplier] = useState('');
  const [note, setNote] = useState('');
  const [reason, setReason] = useState('');
  const [saved, setSaved] = useState('');
  const { busy, error, fields, run } = useSubmit();

  // Preview of the quantity after saving; the server stays the authority.
  const onHand = product?.quantityOnHand ?? 0;
  const after = tab === 'StockIn' ? onHand + quantity : tab === 'StockOut' ? onHand - quantity : quantity;

  const save = async () => {
    if (!product) return;
    const body = {
      StockIn: { productId: product.productId, quantity, movementDate: null, supplierName: supplier || null, deliveryNoteNo: note || null },
      StockOut: { productId: product.productId, quantity, reason },
      Adjustment: { productId: product.productId, countedQuantity: quantity, reason },
    }[tab];
    let result: MovementResult | undefined;
    const confirm = tab === 'StockOut' ? () => confirmDialog('Confirm Stock Out', `Remove ${quantity} of ${product.name} from stock?`, 'Stock Out') : undefined;
    if (await run(async () => { result = await api.post<MovementResult>(endpoints[tab], body); }, confirm) && result) {
      setProduct({ ...product, quantityOnHand: result.newQuantityOnHand });
      setSaved(`Saved. New quantity on hand: ${result.newQuantityOnHand}`);
      setQuantity(1); setReason(''); setSupplier(''); setNote('');
    }
  };

  return (
    <Screen title="Record Stock Movement">
      <Chips options={role === 'Inventory Manager' ? tabs : tabs.slice(0, 2)} value={tab} onChange={(t) => { setTab(t); setSaved(''); }} />
      {!!error && <ErrorBanner message={error} />}
      {!!saved && <Text accessibilityLiveRegion="polite" style={styles.saved}>{saved}</Text>}
      <Text style={styles.label}>Product</Text>
      <ProductPicker selected={product} onSelect={setProduct} />
      {!!fields.productId && <Text style={styles.error}>{fields.productId[0]}</Text>}

      <Text style={styles.label}>{tab === 'Adjustment' ? 'Counted quantity' : 'Quantity'}</Text>
      <Stepper label="Quantity" value={quantity} onChange={setQuantity} min={tab === 'Adjustment' ? 0 : 1} />
      {(fields.quantity ?? fields.countedQuantity) && <Text style={styles.error}>{(fields.quantity ?? fields.countedQuantity)[0]}</Text>}

      {tab === 'StockIn' ? (
        <>
          <FormField label="Supplier name" value={supplier} onChangeText={setSupplier} error={fields.supplierName?.[0]} />
          <FormField label="Delivery note no." value={note} onChangeText={setNote} error={fields.deliveryNoteNo?.[0]} />
        </>
      ) : (
        <FormField label="Reason" value={reason} onChangeText={setReason} error={fields.reason?.[0]} />
      )}
      {product && <Text style={styles.banner}>New quantity on hand after saving: <Text style={{ fontWeight: '700' }}>{Number.isFinite(after) ? after : '-'}</Text></Text>}
      <PrimaryButton label="Save Movement" disabled={busy || !product} onPress={save} />
    </Screen>
  );
}

const styles = StyleSheet.create({
  label: { ...typography.label, color: colors.text },
  banner: { ...typography.body, color: colors.charcoal, backgroundColor: colors.selection, padding: spacing.md, borderRadius: radius.sm, overflow: 'hidden' },
  saved: { ...typography.body, color: colors.success, backgroundColor: colors.successBg, padding: spacing.md, borderRadius: radius.sm, overflow: 'hidden' },
  error: { ...typography.label, color: colors.danger },
});
