import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { useLoad, useDebounced } from '@/api/hooks';
import { Card } from '@/components/Card';
import { ErrorBanner } from '@/components/ErrorBanner';
import { SearchBar } from '@/components/SearchBar';
import { colors, spacing, typography } from '@/theme';
import type { PagedResult, ProductListItem } from '@/types/api';

type Props = { selected: ProductListItem | null; onSelect: (p: ProductListItem | null) => void };

// Search-and-pick a product; once chosen it shows the product with a "Change" action.
export function ProductPicker({ selected, onSelect }: Props) {
  const [search, setSearch] = useState('');
  const term = useDebounced(search);
  const { data, error } = useLoad<PagedResult<ProductListItem>>(selected ? null : '/api/products', { search: term, isActive: true, pageSize: 8 });

  if (selected) {
    return (
      <Card style={{ gap: 2 }}>
        <Text style={styles.code}>{selected.code}</Text>
        <Text style={styles.name}>{selected.name}</Text>
        <Text style={styles.meta}>Current on hand: {selected.quantityOnHand}</Text>
        <Pressable accessibilityRole="button" accessibilityLabel="Change product" onPress={() => onSelect(null)}>
          <Text style={styles.link}>Change</Text>
        </Pressable>
      </Card>
    );
  }
  return (
    <View style={{ gap: spacing.sm }}>
      <SearchBar value={search} onChangeText={setSearch} placeholder="Search product by code or name" />
      {!!error && <ErrorBanner message={error} />}
      <Card style={{ padding: 0 }}>
        {data?.items.map((p) => (
          <Pressable key={p.productId} accessibilityRole="button" accessibilityLabel={`Select ${p.name}`} onPress={() => onSelect(p)} style={styles.option}>
            <View style={{ flex: 1 }}>
              <Text style={styles.code}>{p.code}</Text>
              <Text style={styles.name}>{p.name}</Text>
            </View>
            <Text accessibilityLabel={`${p.quantityOnHand} on hand`} style={styles.qty}>{p.quantityOnHand}</Text>
          </Pressable>
        ))}
        {data && !data.items.length && <Text style={[styles.meta, { padding: spacing.md }]}>No products found.</Text>}
      </Card>
    </View>
  );
}

const styles = StyleSheet.create({
  option: { flexDirection: 'row', alignItems: 'center', gap: spacing.md, padding: spacing.md, borderBottomWidth: 1, borderBottomColor: colors.surfaceMuted },
  qty: { ...typography.heading, color: colors.primary },
  code: { ...typography.caption, color: colors.primary, fontWeight: '600' },
  name: { ...typography.heading, fontSize: 15, color: colors.text },
  meta: { ...typography.caption, color: colors.textMuted },
  link: { ...typography.label, color: colors.primary, marginTop: spacing.xs },
});
