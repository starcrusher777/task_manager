'use client';

import { useRouter } from 'next/navigation';
import { useCallback, useEffect, useState } from 'react';
import { apiClient } from '@/services/api/client';
import { tokenService } from '@/services/auth/tokenService';
import type { AuthResponse } from '@/types/user';

export function useAuth() {
  const router = useRouter();
  const [user, setUser] = useState<{ userId: string; email: string; displayName?: string } | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const u = tokenService.getUser();
    const token = tokenService.getToken();
    if (u && token && !tokenService.isExpired()) {
      setUser(u);
    } else {
      tokenService.clear();
      setUser(null);
    }
    setLoading(false);
  }, []);

  const login = useCallback(
    async (email: string, password: string) => {
      const { data } = await apiClient.post<AuthResponse>('/auth/login', { email, password });
      tokenService.setToken(data.token, data.expiresAt);
      tokenService.setUser({
        userId: data.userId,
        email: data.email,
        displayName: data.displayName,
      });
      setUser({ userId: data.userId, email: data.email, displayName: data.displayName });
      router.push('/boards');
    },
    [router]
  );

  const register = useCallback(
    async (email: string, password: string, displayName?: string) => {
      const { data } = await apiClient.post<AuthResponse>('/auth/register', {
        email,
        password,
        confirmPassword: password,
        displayName,
      });
      tokenService.setToken(data.token, data.expiresAt);
      tokenService.setUser({
        userId: data.userId,
        email: data.email,
        displayName: data.displayName,
      });
      setUser({ userId: data.userId, email: data.email, displayName: data.displayName });
      router.push('/boards');
    },
    [router]
  );

  const logout = useCallback(() => {
    tokenService.clear();
    setUser(null);
    router.push('/login');
  }, [router]);

  return { user, loading, login, register, logout, isAuthenticated: !!user };
}
