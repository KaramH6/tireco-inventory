import { useState } from 'react';
import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { api } from '@/api/client';
import { useLoad, useSubmit } from '@/api/hooks';
import { useAuth } from '@/auth/AuthContext';
import { OutlineButton, PrimaryButton } from '@/components/Buttons';
import { Card } from '@/components/Card';
import { Chips } from '@/components/Chips';
import { ErrorBanner } from '@/components/ErrorBanner';
import { FormField } from '@/components/FormField';
import { Screen } from '@/components/Screen';
import { Select } from '@/components/Select';
import { exportCsv } from '@/lib/exportCsv';
import { date, money, stockBadge } from '@/lib/format';
import { colors, spacing, typography } from '@/theme';
import type {
  CategoryDto, CurrentStockRow, LowStockRow, MovementHistoryRow, PartsUsedRow, ReportFilter, ReportType,
} from '@/types/api';

type Row = CurrentStockRow & LowStockRow & MovementHistoryRow & PartsUsedRow;
type Report = { label: string; path: string; filters: ('category' | 'dates' | 'plate')[]; columns: [string, (r: Row) => string | number][] };

const reports: Record<ReportType, Report> = {
  CurrentStock: {
    label: 'Current Stock', path: 'current-stock', filters: ['category'],
    columns: [['Code', (r) => r.code], ['Name', (r) => r.name], ['Category', (r) => r.category], ['On hand', (r) => r.quantityOnHand],
      ['Status', (r) => stockBadge[r.status].label], ['Value', (r) => money(r.stockValue)]],
  },
  LowStock: {
    label: 'Low Stock', path: 'low-stock', filters: [],
    columns: [['Code', (r) => r.code], ['Name', (r) => r.name], ['On hand', (r) => r.quantityOnHand], ['Minimum', (r) => r.minimumStockLevel],
      ['Reorder', (r) => r.suggestedReorder]],
  },
  MovementHistory: {
    label: 'Movement History', path: 'movement-history', filters: ['dates'],
    columns: [['Date', (r) => date(r.movementDate)], ['Product', (r) => r.productName], ['Type', (r) => r.movementType], ['Qty', (r) => r.quantity],
      ['User', (r) => r.userName], ['Job', (r) => r.jobNumber ?? '']],
  },
  PartsUsed: {
    label: 'Parts Used per Job', path: 'parts-used', filters: ['plate', 'dates'],
    columns: [['Job no.', (r) => r.jobNumber], ['Plate', (r) => r.plateNumber], ['Parts', (r) => r.partCount], ['Total cost', (r) => money(r.totalCost)]],
  },
};

export default function Reports() {
  const isManager = useAuth().role === 'Inventory Manager';
  const [type, setType] = useState<ReportType>('CurrentStock');
  const [filter, setFilter] = useState<ReportFilter>({});
  const [rows, setRows] = useState<Row[] | null>(null);
  const { busy, error, run } = useSubmit();
  const { data: categories } = useLoad<CategoryDto[]>('/api/categories');
  const report = reports[type];
  const has = (f: Report['filters'][number]) => report.filters.includes(f);

  const generate = () => run(async () => setRows(await api.get<Row[]>(`/api/reports/${report.path}`, filter)));
  const download = () => run(async () => exportCsv(`${report.path}.csv`, await api.get<string>(`/api/reports/${type}/export`, filter)));
  const pick = (t: ReportType) => { setType(t); setRows(null); };
  const text = (key: 'from' | 'to' | 'plate', label: string, placeholder?: string) => (
    <View style={{ flex: 1 }}>
      <FormField label={label} placeholder={placeholder} value={filter[key] ?? ''} autoCapitalize="none" onChangeText={(v) => setFilter({ ...filter, [key]: v })} />
    </View>
  );

  return (
    <Screen title="Reports">
      <Text style={styles.label}>Report type</Text>
      <Chips options={(Object.keys(reports) as ReportType[]).map((t) => ({ label: reports[t].label, value: t }))} value={type} onChange={pick} />
      {has('category') && (
        <Select
          label="Category" value={filter.categoryId} onChange={(categoryId) => setFilter({ ...filter, categoryId })}
          options={[{ label: 'All', value: undefined }, ...(categories ?? []).map((c) => ({ label: c.name, value: c.categoryId }))]}
        />
      )}
      {/* shortcut: dates are typed as YYYY-MM-DD; add a native date picker if the demo needs it. */}
      {has('dates') && <View style={styles.row}>{text('from', 'From', 'YYYY-MM-DD')}{text('to', 'To', 'YYYY-MM-DD')}</View>}
      {has('plate') && <View style={styles.row}>{text('plate', 'Plate number')}</View>}
      <PrimaryButton label="Generate Report" disabled={busy} onPress={generate} />
      {!!error && <ErrorBanner message={error} />}

      {rows && (
        <>
          <Text accessibilityRole="header" style={styles.heading}>Results Preview · {rows.length} rows</Text>
          <Card style={{ padding: 0 }}>
            <ScrollView horizontal>
              <View>
                <View style={[styles.tr, { backgroundColor: colors.surfaceMuted }]}>
                  {report.columns.map(([h]) => <Text key={h} style={[styles.cell, styles.th]}>{h}</Text>)}
                </View>
                {rows.map((r, i) => (
                  <View key={i} style={styles.tr}>
                    {report.columns.map(([h, get]) => <Text key={h} style={styles.cell}>{get(r)}</Text>)}
                  </View>
                ))}
                {!rows.length && <Text style={[styles.cell, { width: 'auto' }]}>No rows for these filters.</Text>}
              </View>
            </ScrollView>
          </Card>
          {isManager && (
            <OutlineButton label="Export CSV" disabled={busy} onPress={download} />
          )}
        </>
      )}
    </Screen>
  );
}

const styles = StyleSheet.create({
  label: { ...typography.label, color: colors.text },
  heading: { ...typography.heading, color: colors.charcoal },
  row: { flexDirection: 'row', gap: spacing.md },
  tr: { flexDirection: 'row', borderBottomWidth: 1, borderBottomColor: colors.surfaceMuted },
  cell: { ...typography.caption, color: colors.text, width: 110, padding: spacing.sm },
  th: { fontWeight: '700', color: colors.charcoal },
});
