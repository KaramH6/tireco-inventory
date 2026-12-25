import { createContext, useCallback, useContext, useEffect, useRef, useState, type ReactNode } from 'react';
import { View } from 'react-native';
import { api, bindSession, refreshIfStale, type Session } from '@/api/client';
import type { AuthResponse, CurrentUser, Role } from '@/types/api';
import { tokenStorage } from './tokenStorage';

type AuthState = {
  user: CurrentUser | null;
  role: Role | null;
  loading: boolean;
  login: (username: string, password: string) => Promise<void>;
  logout: () => Promise<void>;
};

const AuthContext = createContext<AuthState | null>(null);

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(null);
  const [loading, setLoading] = useState(true);
  const idleTimer = useRef<ReturnType<typeof setTimeout>>(undefined);

  const update = useCallback((next: Session | null) => {
    bindSession(next, update);
    setSession(next);
    if (next) void tokenStorage.set(JSON.stringify(next));
    else void tokenStorage.clear();
  }, []);

  // Restore a still-valid session after an app restart.
  useEffect(() => {
    tokenStorage.get().then((raw) => {
      const saved: Session | null = raw ? JSON.parse(raw) : null;
      update(saved && new Date(saved.auth.expiresAt) > new Date() ? saved : null);
    }).catch(() => update(null)) // unreadable storage means signing in again, not a blank app
      .finally(() => setLoading(false));
  }, [update]);

  const login = useCallback(async (username: string, password: string) => {
    const auth = await api.post<AuthResponse>('/api/auth/login', { username, password });
    update({ auth, receivedAt: Date.now() });
  }, [update]);

  const logout = useCallback(async () => update(null), [update]);

  // Inactivity logout after SessionTimeoutMinutes (= the token lifetime the server issued).
  // Any touch or click restarts the timer and keeps the token as fresh as the timer.
  const restartIdleTimer = useCallback(() => {
    clearTimeout(idleTimer.current);
    if (!session) return;
    const timeout = new Date(session.auth.expiresAt).getTime() - session.receivedAt;
    idleTimer.current = setTimeout(() => update(null), timeout);
  }, [session, update]);
  useEffect(() => {
    restartIdleTimer();
    return () => clearTimeout(idleTimer.current);
  }, [restartIdleTimer]);

  const user = session?.auth.user ?? null;
  return (
    <AuthContext.Provider value={{ user, role: user?.role ?? null, loading, login, logout }}>
      <View style={{ flex: 1 }} onStartShouldSetResponderCapture={() => { restartIdleTimer(); void refreshIfStale(); return false; }}>
        {children}
      </View>
    </AuthContext.Provider>
  );
}
