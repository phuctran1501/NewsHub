import type { ApiResponse } from '@/types/api'
import type { DiscoverEntitiesDto } from '@/types/search'
import { apiClient, unwrapData } from './apiClient'

export const searchService = {
  async discover(
    q: string,
    limit = 5,
    signal?: AbortSignal,
  ): Promise<DiscoverEntitiesDto> {
    return unwrapData(
      apiClient.get<ApiResponse<DiscoverEntitiesDto>>('/api/v1/search/discover', {
        signal,
        params: {
          q: q.trim(),
          limit,
        },
      }),
    )
  },
}
