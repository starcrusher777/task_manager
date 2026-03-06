export interface User {
  id: string;
  email: string;
  displayName?: string;
}

export interface AuthResponse {
  token: string;
  userId: string;
  email: string;
  displayName?: string;
  expiresAt: string;
}
