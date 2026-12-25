import { createContext, useContext, type ReactNode } from 'react';
import { useLoad } from '@/api/hooks';
import type { SettingsDto } from '@/types/api';

type SettingsState = { settings?: SettingsDto; reload: () => void };

const SettingsContext = createContext<SettingsState>({ reload: () => {} });
export const useSettings = () => useContext(SettingsContext);

// Loaded once for the signed-in screens; the Settings screen calls reload after a save so every screen follows.
export function SettingsProvider({ children }: { children: ReactNode }) {
  const { data, reload } = useLoad<SettingsDto>('/api/settings');
  return <SettingsContext.Provider value={{ settings: data, reload }}>{children}</SettingsContext.Provider>;
}

// Formats an amount in the garage's own currency (FR-A-05).
export function useMoney() {
  const currency = useSettings().settings?.currency ?? '';
  return (n: number) => `${currency} ${n.toFixed(2)}`.trim();
}
