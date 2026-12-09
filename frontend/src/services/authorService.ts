import type { ApiResponse, PagedApiResponse } from '@/types/api'
import type { PublicAuthorDto, PublicAuthorProfileDto } from '@/types/author'
import { apiClient, unwrapData, unwrapPaged } from './apiClient'

export const authorService = {
  async getPublicAuthors(
    params?: {
      searchTerm?: string
      pageNumber?: number
      pageSize?: number
    },
    signal?: AbortSignal,
  ): Promise<PagedApiResponse<PublicAuthorDto>> {
    return unwrapPaged(
      apiClient.get<PagedApiResponse<PublicAuthorDto>>('/api/v1/authors', {
        signal,
        params: {
          searchTerm: params?.searchTerm?.trim() || undefined,
          pageNumber: params?.pageNumber ?? 1,
          pageSize: params?.pageSize ?? 12,
        },
      }),
    )
  },

  async getPublicAuthorProfile(
    id: string,
    signal?: AbortSignal,
  ): Promise<PublicAuthorProfileDto> {
    return unwrapData(
      apiClient.get<ApiResponse<PublicAuthorProfileDto>>(
        `/api/v1/authors/${encodeURIComponent(id)}`,
        { signal },
      ),
    )
  },
}
