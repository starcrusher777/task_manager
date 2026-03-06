const TOKEN_KEY = 'taskmanager_token';
const USER_KEY = 'taskmanager_user';
const EXPIRES_KEY = 'taskmanager_expires';

export const tokenService = {
  getToken(): string | null {
    if (typeof window === 'undefined') return null;
    return localStorage.getItem(TOKEN_KEY);
  },

  setToken(token: string, expiresAt: string): void {
    if (typeof window === 'undefined') return;
    localStorage.setItem(TOKEN_KEY, token);
    localStorage.setItem(EXPIRES_KEY, expiresAt);
  },

  getUser(): { userId: string; email: string; displayName?: string } | null {
    if (typeof window === 'undefined') return null;
    const raw = localStorage.getItem(USER_KEY);
    if (!raw) return null;
    try {
      return JSON.parse(raw);
    } catch {
      return null;
    }
  },

  setUser(user: { userId: string; email: string; displayName?: string }): void {
    if (typeof window === 'undefined') return;
    localStorage.setItem(USER_KEY, JSON.stringify(user));
  },

  clear(): void {
    if (typeof window === 'undefined') return;
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    localStorage.removeItem(EXPIRES_KEY);
  },

  isExpired(): boolean {
    const expires = typeof window !== 'undefined' ? localStorage.getItem(EXPIRES_KEY) : null;
    if (!expires) return true;
    return new Date(expires) <= new Date();
  },
};
