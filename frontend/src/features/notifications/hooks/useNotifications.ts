import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { toast } from '@/components/ui/toastManager'
import { useAuth } from '@/hooks/useAuth'
import { queryKeys } from '@/lib/queryKeys'
import { toAppClientError } from '@/services/apiClient'
import { notificationService } from '@/services/notificationService'
import type {
  NotificationsQueryParams,
  UnreadNotificationCountDto,
} from '@/types/notification'

export function useNotifications(params: NotificationsQueryParams = {}, enabled = true) {
  const { isAuthenticated } = useAuth()
  const normalized: NotificationsQueryParams = {
    pageNumber: params.pageNumber ?? 1,
    pageSize: params.pageSize ?? 15,
    isRead: params.isRead ?? null,
  }

  return useQuery({
    queryKey: queryKeys.notifications.list(normalized),
    queryFn: ({ signal }) => notificationService.getMyNotifications(normalized, signal),
    enabled: isAuthenticated && enabled,
    placeholderData: keepPreviousData,
    staleTime: 30_000,
  })
}

export function useUnreadNotificationCount() {
  const { isAuthenticated } = useAuth()

  return useQuery({
    queryKey: queryKeys.notifications.unreadCount(),
    queryFn: ({ signal }) => notificationService.getUnreadCount(signal),
    enabled: isAuthenticated,
    staleTime: 30_000,
    refetchInterval: 60_000,
  })
}

export function useMarkNotificationAsRead() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (id: string) => notificationService.markAsRead(id),
    onMutate: async () => {
      await queryClient.cancelQueries({ queryKey: queryKeys.notifications.unreadCount() })
      const previousCount = queryClient.getQueryData<UnreadNotificationCountDto>(
        queryKeys.notifications.unreadCount(),
      )
      if (previousCount && previousCount.unreadCount > 0) {
        queryClient.setQueryData<UnreadNotificationCountDto>(
          queryKeys.notifications.unreadCount(),
          { unreadCount: previousCount.unreadCount - 1 },
        )
      }
      return { previousCount }
    },
    onError: (err, _id, context) => {
      if (context?.previousCount) {
        queryClient.setQueryData(queryKeys.notifications.unreadCount(), context.previousCount)
      }
      const clientErr = toAppClientError(err)
      toast.error('Không thể đánh dấu đã đọc', clientErr.message)
    },
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.notifications.all() })
    },
  })
}

export function useMarkAllNotificationsAsRead() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: () => notificationService.markAllAsRead(),
    onMutate: async () => {
      await queryClient.cancelQueries({ queryKey: queryKeys.notifications.unreadCount() })
      const previousCount = queryClient.getQueryData<UnreadNotificationCountDto>(
        queryKeys.notifications.unreadCount(),
      )
      queryClient.setQueryData<UnreadNotificationCountDto>(
        queryKeys.notifications.unreadCount(),
        { unreadCount: 0 },
      )
      return { previousCount }
    },
    onSuccess: (res) => {
      if (res.updatedCount > 0) {
        toast.success('Đã đọc toàn bộ thông báo', `Đã đánh dấu ${res.updatedCount} thông báo là đã đọc.`)
      } else {
        toast.info('Không có thông báo chưa đọc', 'Tất cả thông báo của bạn đều đã được đọc.')
      }
    },
    onError: (err, _vars, context) => {
      if (context?.previousCount) {
        queryClient.setQueryData(queryKeys.notifications.unreadCount(), context.previousCount)
      }
      const clientErr = toAppClientError(err)
      toast.error('Không thể đánh dấu tất cả đã đọc', clientErr.message)
    },
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.notifications.all() })
    },
  })
}

export function useDeleteNotification() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (id: string) => notificationService.deleteNotification(id),
    onSuccess: () => {
      toast.info('Đã xóa thông báo', 'Thông báo đã được gỡ khỏi danh sách của bạn.')
    },
    onError: (err) => {
      const clientErr = toAppClientError(err)
      toast.error('Không thể xóa thông báo', clientErr.message)
    },
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.notifications.all() })
    },
  })
}
