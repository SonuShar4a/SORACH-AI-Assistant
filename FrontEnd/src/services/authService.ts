import { request } from './api';
import type { AuthUser } from '../stores/authStore';

interface LoginPayload {
  username: string;
  password: string;
}

interface RegisterPayload {
  username: string;
  email: string;
  password: string;
  displayName?: string;
}

interface ResetPasswordPayload {
  email: string;
  token: string;
  newPassword: string;
}

interface MessageResponse {
  message: string;
}

interface AuthApiResponse {
  token: string;
  expiresAt: string;
  username: string;
  displayName?: string;
}

export const authService = {
  async login(payload: LoginPayload): Promise<AuthUser> {
    const res = await request<AuthApiResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify(payload),
      skipAuth: true,
    });
    return {
      token: res.token,
      expiresAt: res.expiresAt,
      username: res.username,
      displayName: res.displayName ?? null,
    };
  },

  async register(payload: RegisterPayload): Promise<AuthUser> {
    const res = await request<AuthApiResponse>('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify(payload),
      skipAuth: true,
    });
    return {
      token: res.token,
      expiresAt: res.expiresAt,
      username: res.username,
      displayName: res.displayName ?? null,
    };
  },

  async forgotPassword(email: string): Promise<MessageResponse> {
    return request<MessageResponse>('/api/auth/forgot-password', {
      method: 'POST',
      body: JSON.stringify({ email }),
      skipAuth: true,
    });
  },

  async resetPassword(payload: ResetPasswordPayload): Promise<MessageResponse> {
    return request<MessageResponse>('/api/auth/reset-password', {
      method: 'POST',
      body: JSON.stringify(payload),
      skipAuth: true,
    });
  },
};
