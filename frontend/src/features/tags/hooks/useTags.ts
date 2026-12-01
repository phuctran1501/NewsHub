import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { queryKeys } from '@/lib/queryKeys'
import { toAppClientError } from '@/services/apiClient'
import { tagService } from '@/services/tagService'
import type { TagArticlesQueryParams } from '@/types/tag'

export function useTrendingTags(limit = 10, enabled = true) {
  return useQuery({
    queryKey: queryKeys.tags.trending(limit),
    queryFn: ({ signal }) => tagService.getTrendingTags(limit, signal),
    enabled,
    staleTime: 5 * 60 * 1000,
    retry: 1,
  })
}

export function useSearchTags(query: string, limit = 10, enabled = true) {
  const cleanQuery = query.trim()

  return useQuery({
    queryKey: queryKeys.tags.search(cleanQuery, limit),
    queryFn: ({ signal }) => tagService.searchTags(cleanQuery, limit, signal),
    enabled,
    staleTime: 2 * 60 * 1000,
    placeholderData: keepPreviousData,
    retry: 0,
  })
}

export function useTagBySlug(slug: string | undefined) {
  return useQuery({
    queryKey: queryKeys.tags.detail(slug ?? ''),
    queryFn: ({ signal }) => tagService.getTagBySlug(slug ?? '', signal),
    enabled: Boolean(slug),
    staleTime: 2 * 60 * 1000,
    retry: (failureCount, error) => {
      const info = toAppClientError(error)
      if (info.status === 404) return false
      return failureCount < 1
    },
  })
}

export function useArticlesByTag(
  slug: string | undefined,
  params: TagArticlesQueryParams = {},
  options?: { enabled?: boolean },
) {
  return useQuery({
    queryKey: queryKeys.tags.articles(slug ?? '', params),
    queryFn: ({ signal }) => tagService.getArticlesByTag(slug ?? '', params, signal),
    enabled: Boolean(slug) && (options?.enabled ?? true),
    staleTime: 60 * 1000,
    placeholderData: keepPreviousData,
    retry: (failureCount, error) => {
      const info = toAppClientError(error)
      if (info.status === 404) return false
      return failureCount < 1
    },
  })
}
