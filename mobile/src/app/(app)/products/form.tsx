import { useState } from 'react';
import { View } from 'react-native';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { api } from '@/api/client';
import { useLoad, useSubmit } from '@/api/hooks';
import { PrimaryButton } from '@/components/Buttons';
import { ErrorBanner } from '@/components/ErrorBanner';
import { FormField } from '@/components/FormField';
import { Screen } from '@/components/Screen';
import { Select } from '@/components/Select';
import { spacing } from '@/theme';
import type { CategoryDto, ProductDetail, UnitDto } from '@/types/api';

type Lists = { categories: CategoryDto[]; units: UnitDto[] };

// Add (no id) or edit (id) a product. The outer screen loads what the form needs; the form holds the state.
export default function ProductFormScreen() {
  const { id } = useLocalSearchParams<{ id?: string }>();
  const categories = useLoad<CategoryDto[]>('/api/categories');
  const units = useLoad<UnitDto[]>('/api/units');
  const product = useLoad<ProductDetail>(id ? `/api/products/${id}` : null);
  const ready = categories.data && units.data && (!id || product.data);
  return (
    <Screen title={id ? 'Edit Product' : 'Add Product'} back>
      {!!(categories.error || units.error || product.error) && <ErrorBanner message={(categories.error ?? units.error ?? product.error)!} />}
      {ready && <ProductForm id={id} product={product.data} lists={{ categories: categories.data!, units: units.data! }} />}
    </Screen>
  );
}

function ProductForm({ id, product: p, lists }: { id?: string; product?: ProductDetail; lists: Lists }) {
  const router = useRouter();
  const { busy, error, fields, run } = useSubmit();
  const [f, setF] = useState({
    code: p?.code ?? '', name: p?.name ?? '', unitPrice: p ? String(p.unitPrice) : '', openingQuantity: '0',
    minimumStockLevel: p ? String(p.minimumStockLevel) : '', description: p?.description ?? '',
  });
  const [categoryId, setCategoryId] = useState(p?.categoryId ?? lists.categories[0]?.categoryId);
  const [unitId, setUnitId] = useState(p?.unitId ?? lists.units[0]?.unitId);
  const text = (key: keyof typeof f, label: string, numeric = false) => (
    <FormField
      label={label} value={f[key]} error={fields[key]?.[0]} keyboardType={numeric ? 'decimal-pad' : 'default'}
      onChangeText={(v) => setF({ ...f, [key]: v })}
    />
  );

  const save = async () => {
    // Numbers go as typed: the API reads them and names the field when one is blank or not a number.
    const shared = {
      code: f.code, name: f.name, categoryId, unitId, unitPrice: f.unitPrice.trim(), description: f.description || null,
    };
    const minimum = f.minimumStockLevel.trim();
    const ok = await run(() => id
      ? api.put(`/api/products/${id}`, { ...shared, minimumStockLevel: minimum })
      : api.post('/api/products', { ...shared, openingQuantity: f.openingQuantity.trim() || 0, minimumStockLevel: minimum || null }));
    if (ok) router.back();
  };

  return (
    <View style={{ gap: spacing.md }}>
      {text('code', 'Product code')}
      {text('name', 'Name')}
      <Select label="Category" value={categoryId} onChange={setCategoryId} error={fields.categoryId?.[0]} options={lists.categories.map((c) => ({ label: c.name, value: c.categoryId }))} />
      <Select label="Unit" value={unitId} onChange={setUnitId} error={fields.unitId?.[0]} options={lists.units.map((u) => ({ label: u.name, value: u.unitId }))} />
      {text('unitPrice', 'Unit price', true)}
      {!id && text('openingQuantity', 'Opening quantity', true)}
      {text('minimumStockLevel', id ? 'Minimum stock level' : 'Minimum stock level (blank = default)', true)}
      {text('description', 'Description')}
      {!!error && <ErrorBanner message={error} />}
      <PrimaryButton label={id ? 'Save changes' : 'Add product'} disabled={busy} onPress={save} />
    </View>
  );
}
