import { useCallback, useEffect, useRef, useState } from 'react';
import { useFocusEffect } from 'expo-router';
import { api, ApiError } from './client';

const message = (e: unknown) => (e instanceof ApiError ? e.message : 'Something went wrong. Please try again.');

// GET on focus (so lists refresh after returning from a form). Pass path = null to skip.
export function useLoad<T>(path: string | null, params?: object) {
  const [state, setState] = useState<{ data?: T; error?: string; loading: boolean }>({ loading: !!path });
  const latest = useRef(0);
  const key = `${path}${JSON.stringify(params ?? {})}`;
  const load = useCallback(() => {
    if (!path) return;
    const id = ++latest.current;
    api.get<T>(path, params)
      .then((data) => id === latest.current && setState({ data, loading: false }))
      .catch((e) => id === latest.current && setState((s) => ({ ...s, error: message(e), loading: false })));
    // eslint-disable-next-line react-hooks/exhaustive-deps -- key stands for path and params
  }, [key]);
  useFocusEffect(load);
  // Right after login the focus event can be missed, which left Home blank until a tab switch.
  useEffect(() => { if (!latest.current) load(); }, [load]);
  return { ...state, reload: load, setData: (data: T) => setState({ data, loading: false }) };
}

// Runs a write. ApiError field errors land under the fields; the banner always says that something failed,
// so an error on a field that is scrolled out of sight is never silent.
export function useSubmit() {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [fields, setFields] = useState<Record<string, string[]>>({});
  const running = useRef(false); // state alone lets a fast double tap start two saves
  // confirm runs inside the guard, so a double tap cannot open two dialogs; false from it cancels quietly.
  const run = useCallback(async (action: () => Promise<unknown>, confirm?: () => Promise<boolean>) => {
    if (running.current) return false;
    running.current = true;
    setBusy(true); setError(''); setFields({});
    try {
      if (confirm && !(await confirm())) return false;
      await action();
      return true;
    } catch (e) {
      const apiError = e instanceof ApiError ? e.fieldErrors : {};
      setFields(apiError);
      setError(Object.keys(apiError).length ? 'Check the fields marked in red.' : message(e));
      return false;
    } finally {
      running.current = false;
      setBusy(false);
    }
  }, []);
  const clear = useCallback(() => { setError(''); setFields({}); }, []);
  return { busy, error, fields, run, clear };
}

export function useDebounced<T>(value: T, ms = 300) {
  const [debounced, setDebounced] = useState(value);
  useEffect(() => {
    const t = setTimeout(() => setDebounced(value), ms);
    return () => clearTimeout(t);
  }, [value, ms]);
  return debounced;
}
