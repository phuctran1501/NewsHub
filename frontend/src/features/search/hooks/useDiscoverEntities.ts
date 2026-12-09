import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { queryKeys } from '@/lib/queryKeys'
import { searchService } from '@/services/searchService'

export function useDiscoverEntities(query: string, limit = 5, enabled = true) {
  const trimmed = query.trim()

  return useQuery({
    queryKey: queryKeys.search.discover(trimmed, limit),
    queryFn: ({ signal }) => searchService.discover(trimmed, limit, signal),
    enabled: enabled && trimmed.length >= 2,
    placeholderData: keepPreviousData,
    staleTime: 60 * 1000,
  })
}
