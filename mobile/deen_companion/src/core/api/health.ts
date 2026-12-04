import { apiClient } from './client';

/** Mirrors DeenCompanion.API.Health.HealthResponse. */
export interface HealthResponse {
  status: 'Healthy' | 'Degraded' | 'Unhealthy';
  service: string;
  version: string;
  timestampUtc: string;
  checks: { name: string; status: string; description?: string | null }[];
}

export async function getApiHealth(signal?: AbortSignal): Promise<HealthResponse> {
  const response = await apiClient.get<HealthResponse>('/health', { signal });
  return response.data;
}
