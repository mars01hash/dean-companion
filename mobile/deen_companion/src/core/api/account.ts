import { apiClient } from './client';
import type {
  AuthResponse,
  CompleteOnboardingRequest,
  LoginRequest,
  MeResponse,
  RegisterRequest,
  UpdatePreferencesRequest,
  UpdateProfileRequest,
} from './types';

/** Auth and current-user endpoints. */
export const accountApi = {
  register: async (body: RegisterRequest) => (await apiClient.post<AuthResponse>('/auth/register', body)).data,
  login: async (body: LoginRequest) => (await apiClient.post<AuthResponse>('/auth/login', body)).data,
  refresh: async (refreshToken: string) =>
    (await apiClient.post<AuthResponse>('/auth/refresh', { refreshToken })).data,
  /** Needs the access token explicitly because auth endpoints skip the interceptor. */
  logout: async (accessToken: string) => {
    await apiClient.post('/auth/logout', undefined, { headers: { Authorization: `Bearer ${accessToken}` } });
  },
  getMe: async () => (await apiClient.get<MeResponse>('/users/me')).data,
  updateProfile: async (body: UpdateProfileRequest) => (await apiClient.put<MeResponse>('/users/me/profile', body)).data,
  updatePreferences: async (body: UpdatePreferencesRequest) =>
    (await apiClient.put<MeResponse>('/users/me/preferences', body)).data,
  completeOnboarding: async (body: CompleteOnboardingRequest) =>
    (await apiClient.put<MeResponse>('/users/me/onboarding', body)).data,
};
