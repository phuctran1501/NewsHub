import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { toast } from '@/components/ui/toastManager'
import { useAuth } from '@/hooks/useAuth'
import { queryKeys } from '@/lib/queryKeys'
import { toAppClientError } from '@/services/apiClient'
import { bookmarkService } from '@/services/bookmarkService'
import { companyService } from '@/services/companyService'
import { readingHistoryService } from '@/services/readingHistoryService'

export function useBookmarksPage(pageNumber = 1, pageSize = 10) {
  const { isAuthenticated } = useAuth()

  return useQuery({
    queryKey: queryKeys.bookmarks.list(pageNumber, pageSize),
    queryFn: ({ signal }) => bookmarkService.getMyBookmarks(pageNumber, pageSize, signal),
    enabled: isAuthenticated,
    placeholderData: keepPreviousData,
    staleTime: 60_000,
  })
}

export function useClearAllBookmarks() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: () => bookmarkService.clearAllBookmarks(),
    onSuccess: (res) => {
      toast.success(
        'Đã xóa toàn bộ bài viết đã lưu',
        res.deletedCount > 0
          ? `Đã gỡ ${res.deletedCount} bài viết khỏi danh sách yêu thích.`
          : 'Danh sách bài viết đã lưu hiện đã trống.',
      )
      void queryClient.invalidateQueries({ queryKey: queryKeys.bookmarks.all() })
    },
    onError: (err) => {
      const clientErr = toAppClientError(err)
      toast.error('Không thể xóa toàn bộ bài đã lưu', clientErr.message)
    },
  })
}

export function useReadingHistoryPage(pageNumber = 1, pageSize = 10) {
  const { isAuthenticated } = useAuth()

  return useQuery({
    queryKey: queryKeys.readingHistory.list(pageNumber, pageSize),
    queryFn: ({ signal }) => readingHistoryService.getMyReadingHistory(pageNumber, pageSize, signal),
    enabled: isAuthenticated,
    placeholderData: keepPreviousData,
    staleTime: 60_000,
  })
}

export function useDeleteReadingHistoryItem() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (historyId: string) => readingHistoryService.deleteReadingHistoryItem(historyId),
    onSuccess: () => {
      toast.info('Đã xóa khỏi lịch sử đọc', 'Mục lịch sử đọc đã được gỡ bỏ.')
      void queryClient.invalidateQueries({ queryKey: queryKeys.readingHistory.all() })
    },
    onError: (err) => {
      const clientErr = toAppClientError(err)
      toast.error('Không thể xóa mục lịch sử đọc', clientErr.message)
    },
  })
}

export function useClearAllReadingHistory() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: () => readingHistoryService.clearAllReadingHistory(),
    onSuccess: (res) => {
      toast.success(
        'Đã xóa toàn bộ lịch sử đọc',
        res.deletedCount > 0
          ? `Đã dọn sạch ${res.deletedCount} bài viết khỏi lịch sử đọc của bạn.`
          : 'Lịch sử đọc tin hiện đã trống.',
      )
      void queryClient.invalidateQueries({ queryKey: queryKeys.readingHistory.all() })
    },
    onError: (err) => {
      const clientErr = toAppClientError(err)
      toast.error('Không thể xóa toàn bộ lịch sử đọc', clientErr.message)
    },
  })
}

export function useFollowedCompaniesPage(pageNumber = 1, pageSize = 10) {
  const { isAuthenticated } = useAuth()

  return useQuery({
    queryKey: queryKeys.companies.following(pageNumber, pageSize),
    queryFn: ({ signal }) => companyService.getFollowedCompanies({ pageNumber, pageSize }, signal),
    enabled: isAuthenticated,
    placeholderData: keepPreviousData,
    staleTime: 60_000,
  })
}
