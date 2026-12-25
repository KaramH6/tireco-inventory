import { Text } from 'react-native';
import { useRouter } from 'expo-router';
import { useLoad } from '@/api/hooks';
import { Card } from '@/components/Card';
import { ErrorBanner } from '@/components/ErrorBanner';
import { ProductRow } from '@/components/ProductRow';
import { Screen } from '@/components/Screen';
import { colors, spacing, typography } from '@/theme';
import type { ProductListItem } from '@/types/api';

export default function LowStock() {
  const router = useRouter();
  const { data, error } = useLoad<ProductListItem[]>('/api/products/low-stock');
  return (
    <Screen title="Low Stock" back>
      {!!error && <ErrorBanner message={error} />}
      <Card style={{ padding: 0 }}>
        {data?.map((p) => <ProductRow key={p.productId} product={p} onPress={() => router.navigate(`/products/${p.productId}`)} />)}
        {data && !data.length && <Text style={{ ...typography.body, color: colors.textMuted, padding: spacing.md }}>Nothing is running low.</Text>}
      </Card>
    </Screen>
  );
}
