import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { queryKeys } from '@/lib/queryKeys'
import { authorService } from '@/services/authorService'

export function usePublicAuthors(
  params?: {
    pageNumber?: number
    pageSize?: number
    searchTerm?: string
  },
  enabled = true,
) {
  const normalized = {
    pageNumber: params?.pageNumber ?? 1,
    pageSize: params?.pageSize ?? 12,
    searchTerm: params?.searchTerm?.trim() || undefined,
  }

  return useQuery({
    queryKey: queryKeys.authors.list(normalized),
    queryFn: ({ signal }) => authorService.getPublicAuthors(normalized, signal),
    enabled,
    placeholderData: keepPreviousData,
    staleTime: 2 * 60 * 1000,
  })
}

export function usePublicAuthorProfile(authorId: string | undefined) {
  return useQuery({
    queryKey: queryKeys.authors.profile(authorId ?? ''),
    queryFn: ({ signal }) => authorService.getPublicAuthorProfile(authorId ?? '', signal),
    enabled: Boolean(authorId),
    staleTime: 5 * 60 * 1000,
  })
}
