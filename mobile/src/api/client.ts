import type { AuthResponse } from '@/types/api';

const baseUrl = process.env.EXPO_PUBLIC_API_URL ?? 'http://localhost:5080';

// receivedAt lets us tell how old the token is.
export type Session = { auth: AuthResponse; receivedAt: number };

export class ApiError extends Error {
  constructor(public status: number, message: string, public fieldErrors: Record<string, string[]> = {}) {
    super(message);
  }
}

let session: Session | null = null;
let onSessionChange: (s: Session | null) => void = () => {};
let refreshing: Promise<void> | null = null;

// AuthContext owns the session; the client only reads it and asks to refresh or clear it.
export function bindSession(current: Session | null, onChange: (s: Session | null) => void) {
  session = current;
  onSessionChange = onChange;
}

function setSession(next: Session | null) {
  session = next;
  onSessionChange(next);
}

// Renews the token once it is older than 1/20 of its life (a minute of the default 20), so the session
// ends after the full idle time and not earlier. Called before every request and on every touch.
export async function refreshIfStale() {
  if (!session) return;
  const { auth, receivedAt } = session;
  const lifetime = new Date(auth.expiresAt).getTime() - receivedAt;
  if (Date.now() - receivedAt < lifetime / 20) return;
  refreshing ??= request<AuthResponse>('POST', '/api/auth/refresh', undefined, false)
    .then((fresh) => { if (session) setSession({ auth: fresh, receivedAt: Date.now() }); }) // not after a log out
    .catch(() => {}) // a real failure (expired, locked) surfaces as 401/403 on the next call
    .finally(() => { refreshing = null; });
  await refreshing;
}

// ASP.NET sends field names as PascalCase property names; the app uses camelCase.
const camel = (s: string) => s.charAt(0).toLowerCase() + s.slice(1);

async function toApiError(res: Response): Promise<ApiError> {
  const problem = await res.json().catch(() => null);
  const errors: Record<string, string[]> = {};
  for (const [field, messages] of Object.entries<string[]>(problem?.errors ?? {})) {
    if (field === 'request') continue; // added by ASP.NET next to the real field when a value cannot be read
    // "$.unitPrice" is a value that is not a number; ASP.NET's own text for it is technical.
    if (field.startsWith('$.')) errors[camel(field.slice(2))] = ['Enter a valid number.'];
    else errors[camel(field)] = messages;
  }
  return new ApiError(res.status, problem?.detail ?? problem?.title ?? `Request failed (${res.status})`, errors);
}

async function request<T>(method: string, path: string, body?: unknown, refresh = true): Promise<T> {
  if (refresh) await refreshIfStale();
  let res: Response;
  try {
    res = await fetch(`${baseUrl}${path}`, {
      method,
      headers: {
        ...(body === undefined ? {} : { 'Content-Type': 'application/json' }),
        ...(session ? { Authorization: `Bearer ${session.auth.token}` } : {}),
      },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    throw new ApiError(0, 'Cannot reach the server. Check your connection.');
  }
  if (!res.ok) {
    // An expired or revoked token signs the user out; wrong credentials on login do not.
    if (res.status === 401 && session) setSession(null);
    throw await toApiError(res);
  }
  if (res.status === 204) return undefined as T;
  return (res.headers.get('content-type')?.includes('text/csv') ? res.text() : res.json()) as Promise<T>;
}

const query = (params?: object) => {
  const entries = Object.entries(params ?? {}).filter(([, v]) => v !== undefined && v !== '');
  return entries.length ? `?${new URLSearchParams(entries.map(([k, v]) => [k, String(v)]))}` : '';
};

export const api = {
  get: <T>(path: string, params?: object) => request<T>('GET', path + query(params)),
  post: <T>(path: string, body?: unknown) => request<T>('POST', path, body),
  put: <T>(path: string, body?: unknown) => request<T>('PUT', path, body),
  delete: <T>(path: string) => request<T>('DELETE', path),
};
