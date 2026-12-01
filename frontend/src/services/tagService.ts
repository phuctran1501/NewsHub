import type { ApiResponse, PagedApiResponse } from '@/types/api'
import type { ArticleSummaryDto } from '@/types/article'
import type {
  TagArticlesQueryParams,
  TagDetailDto,
  TagSummaryDto,
  TrendingTagDto,
} from '@/types/tag'
import { apiClient } from './apiClient'

export const tagService = {
  async getTrendingTags(limit = 10, signal?: AbortSignal): Promise<TrendingTagDto[]> {
    const response = await apiClient.get<ApiResponse<TrendingTagDto[]>>('/api/v1/tags/trending', {
      params: { limit },
      signal,
    })
    return response.data.data ?? []
  },

  async searchTags(query?: string, limit = 10, signal?: AbortSignal): Promise<TagSummaryDto[]> {
    const cleanQuery = query?.trim()
    const response = await apiClient.get<ApiResponse<TagSummaryDto[]>>('/api/v1/tags', {
      params: {
        q: cleanQuery && cleanQuery.length > 0 ? cleanQuery : undefined,
        limit,
      },
      signal,
    })
    return response.data.data ?? []
  },

  async getTagBySlug(slug: string, signal?: AbortSignal): Promise<TagDetailDto> {
    const response = await apiClient.get<ApiResponse<TagDetailDto>>(
      `/api/v1/tags/${encodeURIComponent(slug)}`,
      { signal },
    )
    return response.data.data
  },

  async getArticlesByTag(
    slug: string,
    params: TagArticlesQueryParams = {},
    signal?: AbortSignal,
  ): Promise<PagedApiResponse<ArticleSummaryDto>> {
    const response = await apiClient.get<PagedApiResponse<ArticleSummaryDto>>(
      `/api/v1/articles/tags/${encodeURIComponent(slug)}`,
      {
        params: {
          pageNumber: params.pageNumber ?? 1,
          pageSize: params.pageSize ?? 10,
          sortBy: params.sortBy ?? 'latest',
        },
        signal,
      },
    )
    return response.data
  },
}
