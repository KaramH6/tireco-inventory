import { useCallback, useRef, useState } from 'react';
import { FlatList, StyleSheet, Text, View } from 'react-native';
import { useFocusEffect, useRouter } from 'expo-router';
import { api } from '@/api/client';
import { useDebounced, useLoad } from '@/api/hooks';
import { useAuth } from '@/auth/AuthContext';
import { DarkButton, TextButton } from '@/components/Buttons';
import { Card } from '@/components/Card';
import { Chips } from '@/components/Chips';
import { ErrorBanner } from '@/components/ErrorBanner';
import { ProductRow } from '@/components/ProductRow';
import { Screen } from '@/components/Screen';
import { SearchBar } from '@/components/SearchBar';
import { Select } from '@/components/Select';
import { colors, spacing, typography } from '@/theme';
import type { CategoryDto, PagedResult, ProductListItem, StockStatus } from '@/types/api';

const PAGE_SIZE = 20;
const statuses: { label: string; value: StockStatus | undefined }[] = [
  { label: 'All', value: undefined }, { label: 'In Stock', value: 'InStock' },
  { label: 'Low Stock', value: 'LowStock' }, { label: 'Out of Stock', value: 'OutOfStock' },
];

export default function Products() {
  const router = useRouter();
  const { role } = useAuth();
  const isManager = role === 'Inventory Manager';
  const [search, setSearch] = useState('');
  const term = useDebounced(search);
  const [status, setStatus] = useState<StockStatus | undefined>();
  const [categoryId, setCategoryId] = useState<number | undefined>();
  const [items, setItems] = useState<ProductListItem[]>([]);
  const [total, setTotal] = useState(0);
  const [error, setError] = useState('');
  const latest = useRef(0);
  const { data: categories } = useLoad<CategoryDto[]>('/api/categories');

  // Page 1 replaces the list (filters changed or screen focused); later pages append while scrolling.
  const fetchPage = useCallback(async (page: number) => {
    const id = ++latest.current;
    try {
      const res = await api.get<PagedResult<ProductListItem>>('/api/products', { search: term, status, categoryId, page, pageSize: PAGE_SIZE });
      if (id !== latest.current) return;
      setItems((prev) => (page === 1 ? res.items : [...prev, ...res.items]));
      setTotal(res.totalCount);
      setError('');
    } catch (e) {
      if (id === latest.current) setError(e instanceof Error ? e.message : 'Could not load products.');
    }
  }, [term, status, categoryId]);
  useFocusEffect(useCallback(() => { void fetchPage(1); }, [fetchPage]));

  return (
    <Screen
      title="Products" scroll={false}
      action={isManager ? <DarkButton label="+ Add Product" onPress={() => router.push('/products/form')} /> : undefined}>
      <SearchBar value={search} onChangeText={setSearch} placeholder="Search by code or name" />
      <Chips options={statuses} value={status} onChange={setStatus} />
      <Select
        label="Category" value={categoryId} onChange={setCategoryId}
        options={[{ label: 'All', value: undefined }, ...(categories ?? []).map((c) => ({ label: c.name, value: c.categoryId }))]}
      />
      {isManager && <TextButton label="Manage categories" onPress={() => router.push('/products/categories')} />}
      {!!error && <ErrorBanner message={error} />}
      <Card style={styles.list}>
        <FlatList keyboardShouldPersistTaps="handled" keyboardDismissMode="interactive"
          data={items} keyExtractor={(p) => String(p.productId)}
          renderItem={({ item }) => <ProductRow product={item} onPress={() => router.push(`/products/${item.productId}`)} />}
          onEndReachedThreshold={0.4} onEndReached={() => items.length < total && void fetchPage(Math.floor(items.length / PAGE_SIZE) + 1)}
          ListEmptyComponent={<Text style={styles.empty}>No products match.</Text>}
        />
      </Card>
    </Screen>
  );
}

const styles = StyleSheet.create({
  list: { flex: 1, padding: 0 },
  empty: { ...typography.body, color: colors.textMuted, padding: spacing.md },
});
