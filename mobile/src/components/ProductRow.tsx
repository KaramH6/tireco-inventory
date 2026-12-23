import { Pressable, StyleSheet, Text, View } from 'react-native';
import { StatusBadge } from '@/components/StatusBadge';
import { stockBadge } from '@/lib/format';
import { colors, spacing, typography } from '@/theme';
import type { ProductListItem } from '@/types/api';

type Props = { product: ProductListItem; onPress?: () => void; compact?: boolean };

// One product in a list. compact (Home alerts) shows "On hand / Min" text instead of the big quantity.
export function ProductRow({ product: p, onPress, compact }: Props) {
  const badge = p.isActive ? stockBadge[p.status] : { label: 'Inactive', tone: 'neutral' as const };
  return (
    <Pressable
      accessibilityRole="button" accessibilityLabel={`${p.name}, ${p.quantityOnHand} on hand, ${badge.label}`}
      onPress={onPress} style={styles.row}>
      <View style={styles.left}>
        <Text style={styles.code}>{p.code}</Text>
        <Text style={styles.name} numberOfLines={1}>{p.name}</Text>
        <Text style={styles.meta}>{compact ? `On hand ${p.quantityOnHand} / Min ${p.minimumStockLevel}` : `${p.categoryName} · ${p.unitAbbreviation}`}</Text>
      </View>
      <View style={styles.right}>
        {!compact && <Text style={styles.qty}>{p.quantityOnHand}</Text>}
        <StatusBadge label={badge.label} tone={badge.tone} />
      </View>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', gap: spacing.md, padding: spacing.md, borderBottomWidth: 1, borderBottomColor: colors.surfaceMuted },
  left: { flex: 1, gap: 2 },
  right: { alignItems: 'flex-end', gap: 2 },
  code: { ...typography.caption, color: colors.textMuted },
  name: { ...typography.heading, fontSize: 15, color: colors.text },
  meta: { ...typography.caption, color: colors.textMuted },
  qty: { ...typography.title, color: colors.primary },
});
