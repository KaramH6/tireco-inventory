import { Stack } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import { AuthProvider, useAuth } from '@/auth/AuthContext';

function RootStack() {
  const { user, loading } = useAuth();
  if (loading) return null; // session restore takes a few milliseconds
  // Protected groups redirect automatically: signed out -> /login, signed in -> the tabs.
  return (
    <Stack screenOptions={{ headerShown: false }}>
      <Stack.Protected guard={!!user}><Stack.Screen name="(app)" /></Stack.Protected>
      <Stack.Protected guard={!user}><Stack.Screen name="login" /></Stack.Protected>
    </Stack>
  );
}

export default function RootLayout() {
  return (
    <AuthProvider>
      <StatusBar style="dark" />
      <RootStack />
    </AuthProvider>
  );
}
