import { Ionicons } from '@expo/vector-icons';
import { Tabs } from 'expo-router';
import { useAuth } from '@/auth/AuthContext';
import { SettingsProvider } from '@/settings/SettingsContext';
import { colors } from '@/theme';
import type { Role } from '@/types/api';

type Tab = { name: string; title: string; icon: keyof typeof Ionicons.glyphMap };

const tabs: Tab[] = [
  { name: 'index', title: 'Home', icon: 'home-outline' },
  { name: 'products', title: 'Products', icon: 'cube-outline' },
  { name: 'stock/index', title: 'Stock', icon: 'swap-vertical-outline' },
  { name: 'jobs', title: 'Jobs', icon: 'car-outline' },
  { name: 'reports/index', title: 'Reports', icon: 'bar-chart-outline' },
  { name: 'users', title: 'Users', icon: 'people-outline' },
  { name: 'settings/index', title: 'Settings', icon: 'settings-outline' },
  { name: 'account/index', title: 'Account', icon: 'person-circle-outline' },
];

// Which tabs each role sees. The server enforces the same rules; this only hides what a role cannot use.
// The Manager has no Account tab: they reach it from the avatar on Home (Wave 1).
const visible: Record<Role, string[]> = {
  'Inventory Manager': ['index', 'products', 'stock/index', 'jobs', 'reports/index'],
  Administrator: ['index', 'reports/index', 'users', 'settings/index', 'account/index'],
  Storekeeper: ['index', 'products', 'stock/index', 'jobs', 'account/index'],
};

export default function AppLayout() {
  const { role } = useAuth();
  return (
    <SettingsProvider>
      <Tabs screenOptions={{ headerShown: false, tabBarHideOnKeyboard: true, tabBarActiveTintColor: colors.primary, tabBarInactiveTintColor: colors.textMuted }}>
        {tabs.map(({ name, title, icon }) => (
          <Tabs.Screen
            key={name} name={name}
            options={{
              title, tabBarAccessibilityLabel: `${title} tab`,
              href: role && visible[role].includes(name) ? undefined : null,
              tabBarIcon: ({ color, size }) => <Ionicons name={icon} size={size} color={color as string} />,
            }}
          />
        ))}
      </Tabs>
    </SettingsProvider>
  );
}
