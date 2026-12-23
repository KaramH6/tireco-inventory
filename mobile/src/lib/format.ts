import type { MovementType, StockStatus } from '@/types/api';
import type { Tone } from '@/components/StatusBadge';

export const date = (iso: string) => new Date(iso).toLocaleDateString('en-GB');
export const initials = (name: string) => name.split(' ').map((w) => w[0]).join('').slice(0, 2).toUpperCase();

export const stockBadge: Record<StockStatus, { label: string; tone: Tone }> = {
  InStock: { label: 'In Stock', tone: 'success' },
  LowStock: { label: 'Low Stock', tone: 'warning' },
  OutOfStock: { label: 'Out of Stock', tone: 'danger' },
};

export const movementLabel: Record<MovementType, string> = { StockIn: 'Stock In', StockOut: 'Stock Out', Adjustment: 'Adjustment' };
