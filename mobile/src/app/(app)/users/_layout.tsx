import { Stack } from 'expo-router';

// The list always lies under a details page, so Back and the tab button lead to it even when Home opened the page.
export const unstable_settings = { anchor: 'index' };

// Sub-screens (details, forms) stack inside their tab.
export default function Layout() {
  return <Stack screenOptions={{ headerShown: false }} />;
}
