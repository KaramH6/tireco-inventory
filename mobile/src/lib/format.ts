import type { StockStatus } from '@/types/api';
import type { Tone } from '@/components/StatusBadge';

// shortcut: currency fixed to JOD, read SettingsDto.currency if the garage ever changes it.
export const money = (n: number) => `JOD ${n.toFixed(2)}`;
export const date = (iso: string) => new Date(iso).toLocaleDateString('en-GB');
export const initials = (name: string) => name.split(' ').map((w) => w[0]).join('').slice(0, 2).toUpperCase();
export const num = (s: string) => (s.trim() === '' ? NaN : Number(s));

export const stockBadge: Record<StockStatus, { label: string; tone: Tone }> = {
  InStock: { label: 'In Stock', tone: 'success' },
  LowStock: { label: 'Low Stock', tone: 'warning' },
  OutOfStock: { label: 'Out of Stock', tone: 'danger' },
};
