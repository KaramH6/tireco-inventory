import { Platform } from 'react-native';
import * as SecureStore from 'expo-secure-store';

// Keychain/Keystore on the phone; sessionStorage (cleared with the tab) in the browser, where SecureStore does not exist.
const KEY = 'tireco.session';

export const tokenStorage = {
  get: async (): Promise<string | null> =>
    Platform.OS === 'web' ? sessionStorage.getItem(KEY) : SecureStore.getItemAsync(KEY),
  set: async (value: string): Promise<void> =>
    Platform.OS === 'web' ? sessionStorage.setItem(KEY, value) : SecureStore.setItemAsync(KEY, value),
  clear: async (): Promise<void> =>
    Platform.OS === 'web' ? sessionStorage.removeItem(KEY) : SecureStore.deleteItemAsync(KEY),
};
