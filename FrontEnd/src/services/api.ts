/**
 * Central API Client for SORACH Knowledge Assistant
 * - Connects to ASP.NET Core Web API with configurable baseUrl
 * - Attaches JWT Bearer token from authStore on every authenticated request
 * - Robust error normalisation for all ASP.NET Core error shapes
 */

export const getBaseUrl = (): string => {
  const envUrl = import.meta.env.VITE_API_BASE_URL;

  // In development, routing via Vite's proxy avoids CORS.
  if (import.meta.env.DEV) {
    return '';
  }

  if (typeof envUrl === 'string' && envUrl.trim().length > 0) {
    return envUrl.trim().replace(/\/+$/, '');
  }
  return '';
};

export class ApiError extends Error {
  public statusCode: number;
  public details?: unknown;

  constructor(message: string, statusCode: number, details?: unknown) {
    super(message);
    this.name = 'ApiError';
    this.statusCode = statusCode;
    this.details = details;
  }
}

/**
 * Normalizes error responses from ASP.NET Core Web API
 */
async function parseErrorResponse(response: Response): Promise<string> {
  try {
    const data = await response.json();
    if (typeof data === 'string') return data;
    if (data.message && typeof data.message === 'string') return data.message;
    if (data.Error && typeof data.Error === 'string') return data.Error;
    if (data.error && typeof data.error === 'string') return data.error;
    if (data.title && typeof data.title === 'string') {
      if (data.errors && typeof data.errors === 'object') {
        const firstKey = Object.keys(data.errors)[0];
        const val = data.errors[firstKey];
        if (Array.isArray(val) && val.length > 0) {
          return `${data.title}: ${val[0]}`;
        }
      }
      return data.title;
    }
    return JSON.stringify(data);
  } catch {
    try {
      const text = await response.text();
      if (text.trim().length > 0) return text;
    } catch {
      // ignore
    }
    return `Server responded with status ${response.status} (${response.statusText})`;
  }
}

interface RequestOptions extends RequestInit {
  timeoutMs?: number;
  /** If true, does NOT attach the Authorization header (used for /api/auth/* endpoints). */
  skipAuth?: boolean;
}

/**
 * Lazily reads the JWT token from the Zustand auth store.
 * Using a dynamic import avoids a circular dependency while keeping the store
 * as the single source of truth for the token.
 */
export function getStoredToken(): string | null {
  try {
    const raw = localStorage.getItem('jarvis-auth');
    if (!raw) return null;
    const parsed = JSON.parse(raw) as { state?: { user?: { token?: string; expiresAt?: string } } };
    const user = parsed?.state?.user;
    if (!user?.token) return null;
    // Don't use expired tokens
    if (user.expiresAt && new Date(user.expiresAt) <= new Date()) return null;
    return user.token;
  } catch {
    return null;
  }
}

export async function request<T>(
  endpoint: string,
  options: RequestOptions = {}
): Promise<T> {
  const baseUrl = getBaseUrl();
  const normalizedEndpoint = endpoint.startsWith('/') ? endpoint : `/${endpoint}`;
  const url = `${baseUrl}${normalizedEndpoint}`;

  const { timeoutMs = 120000, skipAuth = false, ...fetchOptions } = options;

  const controller = new AbortController();
  const timeoutId = setTimeout(() => controller.abort(), timeoutMs);

  // If the caller provided a signal, link it
  if (fetchOptions.signal) {
    fetchOptions.signal.addEventListener('abort', () => controller.abort());
  }

  const headers = new Headers(fetchOptions.headers || {});

  // Attach JWT Bearer token unless explicitly skipped (auth endpoints)
  if (!skipAuth) {
    const token = getStoredToken();
    if (token) {
      headers.set('Authorization', `Bearer ${token}`);
    }
  }

  // Only set application/json if body is not FormData
  if (!(fetchOptions.body instanceof FormData) && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }

  try {
    const response = await fetch(url, {
      ...fetchOptions,
      headers,
      signal: controller.signal,
    });

    clearTimeout(timeoutId);

    if (!response.ok) {
      // If 401, the token is invalid/expired – trigger a logout event so the UI
      // can redirect to the login page without needing a direct store import.
      if (response.status === 401) {
        window.dispatchEvent(new CustomEvent('auth:unauthorized'));
      }
      const errorMessage = await parseErrorResponse(response);
      throw new ApiError(errorMessage, response.status);
    }

    // Handle 204 No Content
    if (response.status === 204) {
      return {} as T;
    }

    const contentType = response.headers.get('content-type');
    if (contentType && contentType.includes('application/json')) {
      return (await response.json()) as T;
    }

    const text = await response.text();
    return text as unknown as T;
  } catch (error: unknown) {
    clearTimeout(timeoutId);

    if (error instanceof ApiError) {
      throw error;
    }

    if (error instanceof DOMException && error.name === 'AbortError') {
      throw new ApiError('Request timed out or was cancelled.', 408);
    }

    if (error instanceof TypeError && error.message.includes('fetch')) {
      throw new ApiError(
        'Unable to connect to the backend server. Please verify the ASP.NET Core API is running.',
        0
      );
    }

    const err = error as Error;
    throw new ApiError(err?.message || 'An unexpected network error occurred.', 500);
  }
}

/**
 * Health check – uses a dedicated /api/health endpoint (no DB query, no auth needed).
 */
export async function checkBackendConnection(): Promise<{ isConnected: boolean; error?: string }> {
  try {
    await request<unknown>('/api/health', {
      method: 'GET',
      timeoutMs: 5000,
      skipAuth: true,
    });
    return { isConnected: true };
  } catch (error) {
    const msg = error instanceof Error ? error.message : 'Backend unreachable';
    return { isConnected: false, error: msg };
  }
}
