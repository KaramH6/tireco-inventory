import { useState } from 'react';
import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { api, ApiError } from '@/api/client';
import { useLoad, useSubmit } from '@/api/hooks';
import { useAuth } from '@/auth/AuthContext';
import { OutlineButton, PrimaryButton, TextButton } from '@/components/Buttons';
import { Card } from '@/components/Card';
import { Chips } from '@/components/Chips';
import { ErrorBanner } from '@/components/ErrorBanner';
import { FormField } from '@/components/FormField';
import { Screen } from '@/components/Screen';
import { Select } from '@/components/Select';
import { exportCsv } from '@/lib/exportCsv';
import { date, movementLabel, stockBadge } from '@/lib/format';
import { useMoney } from '@/settings/SettingsContext';
import { colors, spacing, typography } from '@/theme';
import type {
  CategoryDto, CurrentStockRow, LowStockRow, MovementHistoryRow, MovementType, PartsUsedRow, ReportFilter, ReportType,
} from '@/types/api';

type Row = CurrentStockRow & LowStockRow & MovementHistoryRow & PartsUsedRow;
type Money = (n: number) => string;
type Report = { label: string; path: string; filters: ('category' | 'dates' | 'plate' | 'movement')[]; columns: [string, (r: Row, money: Money) => string | number][] };

const reports: Record<ReportType, Report> = {
  CurrentStock: {
    label: 'Current Stock', path: 'current-stock', filters: ['category'],
    columns: [['Code', (r) => r.code], ['Name', (r) => r.name], ['Category', (r) => r.category], ['On hand', (r) => r.quantityOnHand],
      ['Status', (r) => stockBadge[r.status].label], ['Value', (r, money) => money(r.stockValue)]],
  },
  LowStock: {
    label: 'Low Stock', path: 'low-stock', filters: [],
    columns: [['Code', (r) => r.code], ['Name', (r) => r.name], ['On hand', (r) => r.quantityOnHand], ['Minimum', (r) => r.minimumStockLevel],
      ['Reorder', (r) => r.suggestedReorder]],
  },
  MovementHistory: {
    label: 'Movement History', path: 'movement-history', filters: ['movement', 'dates'],
    columns: [['Date', (r) => date(r.movementDate)], ['Product', (r) => r.productName], ['Type', (r) => movementLabel[r.movementType]], ['Qty', (r) => r.quantity],
      ['User', (r) => r.userName], ['Job', (r) => r.jobNumber ?? ''],
      ['Supplier', (r) => r.supplierName ?? ''], ['Delivery note', (r) => r.deliveryNoteNo ?? '']],
  },
  PartsUsed: {
    label: 'Parts Used per Job', path: 'parts-used', filters: ['plate', 'dates'],
    columns: [['Job no.', (r) => r.jobNumber], ['Plate', (r) => r.plateNumber], ['Parts', (r) => r.partCount], ['Total cost', (r, money) => money(r.totalCost)]],
  },
};

const PAGE_SIZE = 200; // drawing a whole year at once takes seconds; the export always has every row

const movementTypes: { label: string; value: MovementType | undefined }[] = [
  { label: 'All', value: undefined },
  ...(Object.keys(movementLabel) as MovementType[]).map((value) => ({ label: movementLabel[value], value })),
];

// "27/11/2026" -> "2026-11-27". The API would read a slashed date month first, so anything else is refused here.
function isoDate(field: string, text = '') {
  if (!text.trim()) return undefined;
  const match = /^(\d{1,2})\/(\d{1,2})\/(\d{4})$/.exec(text.trim());
  if (!match) throw new ApiError(400, '', { [field]: ['Use DD/MM/YYYY.'] });
  const [, day, month, year] = match;
  return `${year}-${month.padStart(2, '0')}-${day.padStart(2, '0')}`;
}

export default function Reports() {
  const [type, setType] = useState<ReportType>('CurrentStock');
  return (
    <Screen title="Reports">
      <Text style={styles.label}>Report type</Text>
      <Chips options={(Object.keys(reports) as ReportType[]).map((t) => ({ label: reports[t].label, value: t }))} value={type} onChange={setType} />
      {/* key: every type starts clean, so a slow answer or a filter of one report never reaches another. */}
      <ReportView key={type} type={type} />
    </Screen>
  );
}

function ReportView({ type }: { type: ReportType }) {
  const isManager = useAuth().role === 'Inventory Manager';
  const money = useMoney();
  const [filter, setFilter] = useState<ReportFilter>({});
  const [rows, setRows] = useState<Row[] | null>(null);
  const [shown, setShown] = useState(PAGE_SIZE);
  const { busy, error, fields, run } = useSubmit();
  const { data: categories } = useLoad<CategoryDto[]>('/api/categories');
  const report = reports[type];
  const has = (f: Report['filters'][number]) => report.filters.includes(f);

  // A changed filter clears the rows, so the preview and the export always belong to the filters on screen.
  const change = (patch: ReportFilter) => { setFilter({ ...filter, ...patch }); setRows(null); };
  const params = () => ({ ...filter, from: isoDate('from', filter.from), to: isoDate('to', filter.to) });
  const generate = () => run(async () => {
    setRows(await api.get<Row[]>(`/api/reports/${report.path}`, params()));
    setShown(PAGE_SIZE);
  });
  const download = () => run(async () => exportCsv(`${report.path}.csv`, await api.get<string>(`/api/reports/${type}/export`, params())));
  const text = (key: 'from' | 'to' | 'plate' | 'product' | 'user', label: string, placeholder?: string) => (
    <View style={{ flex: 1 }}>
      <FormField
        label={label} placeholder={placeholder} value={filter[key] ?? ''} error={fields[key]?.[0]} autoCapitalize="none" autoCorrect={false}
        onChangeText={(v) => change({ [key]: v })}
      />
    </View>
  );

  return (
    <View style={{ gap: spacing.lg }}>
      {has('category') && (
        <Select
          label="Category" value={filter.categoryId} onChange={(categoryId) => change({ categoryId })}
          options={[{ label: 'All', value: undefined }, ...(categories ?? []).map((c) => ({ label: c.name, value: c.categoryId }))]}
        />
      )}
      {has('movement') && (
        <>
          <Select label="Movement type" value={filter.type} onChange={(movementType) => change({ type: movementType })} options={movementTypes} />
          <View style={styles.row}>{text('product', 'Product', 'Name or code')}{text('user', 'User', 'Full name')}</View>
        </>
      )}
      {has('dates') && <View style={styles.row}>{text('from', 'From', 'DD/MM/YYYY')}{text('to', 'To', 'DD/MM/YYYY')}</View>}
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
                {rows.slice(0, shown).map((r, i) => (
                  <View key={i} style={styles.tr}>
                    {report.columns.map(([h, get]) => <Text key={h} style={styles.cell}>{get(r, money)}</Text>)}
                  </View>
                ))}
                {!rows.length && <Text style={[styles.cell, { width: 'auto' }]}>No rows for these filters.</Text>}
              </View>
            </ScrollView>
          </Card>
          {shown < rows.length && <TextButton label={`Show more (${shown} of ${rows.length})`} onPress={() => setShown(shown + PAGE_SIZE)} />}
          {isManager && (
            <OutlineButton label="Export CSV" disabled={busy} onPress={download} />
          )}
        </>
      )}
    </View>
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
