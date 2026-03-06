import axios, { type AxiosInstance } from 'axios';
import { config } from '@/config';
import { tokenService } from '@/services/auth/tokenService';

function createClient(): AxiosInstance {
  const client = axios.create({
    baseURL: `${config.apiUrl}/api`,
    headers: { 'Content-Type': 'application/json' },
  });

  client.interceptors.request.use((req) => {
    const token = tokenService.getToken();
    if (token && !tokenService.isExpired()) {
      req.headers.Authorization = `Bearer ${token}`;
    }
    if (req.data instanceof FormData) {
      delete req.headers['Content-Type'];
    }
    return req;
  });

  client.interceptors.response.use(
    (res) => res,
    (err) => {
      if (err.response?.status === 401) {
        tokenService.clear();
        if (typeof window !== 'undefined') {
          window.location.href = '/login';
        }
      }
      return Promise.reject(err);
    }
  );

  return client;
}

export const apiClient = createClient();
