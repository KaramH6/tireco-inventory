import { Stack } from 'expo-router';

// Sub-screens (details, forms) stack inside their tab.
export default function Layout() {
  return <Stack screenOptions={{ headerShown: false }} />;
}
