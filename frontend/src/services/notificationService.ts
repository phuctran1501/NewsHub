import type { ApiResponse, PagedApiResponse } from '@/types/api'
import type {
  NotificationItemDto,
  NotificationsQueryParams,
  UnreadNotificationCountDto,
} from '@/types/notification'
import { apiClient, unwrapData, unwrapPaged } from './apiClient'

export const notificationService = {
  async getMyNotifications(
    params?: NotificationsQueryParams,
    signal?: AbortSignal,
  ): Promise<PagedApiResponse<NotificationItemDto>> {
    const queryParams: Record<string, number | boolean> = {
      pageNumber: params?.pageNumber ?? 1,
      pageSize: params?.pageSize ?? 15,
    }
    if (typeof params?.isRead === 'boolean') {
      queryParams.isRead = params.isRead
    }

    return unwrapPaged(
      apiClient.get<PagedApiResponse<NotificationItemDto>>('/api/v1/notifications', {
        signal,
        params: queryParams,
      }),
    )
  },

  async getUnreadCount(signal?: AbortSignal): Promise<UnreadNotificationCountDto> {
    return unwrapData(
      apiClient.get<ApiResponse<UnreadNotificationCountDto>>(
        '/api/v1/notifications/unread-count',
        { signal },
      ),
    )
  },

  async markAsRead(id: string): Promise<{ message: string }> {
    return unwrapData(
      apiClient.patch<ApiResponse<{ message: string }>>(
        `/api/v1/notifications/${encodeURIComponent(id)}/read`,
      ),
    )
  },

  async markAllAsRead(): Promise<{ message: string; updatedCount: number }> {
    return unwrapData(
      apiClient.patch<ApiResponse<{ message: string; updatedCount: number }>>(
        '/api/v1/notifications/read-all',
      ),
    )
  },

  async deleteNotification(id: string): Promise<{ message: string }> {
    return unwrapData(
      apiClient.delete<ApiResponse<{ message: string }>>(
        `/api/v1/notifications/${encodeURIComponent(id)}`,
      ),
    )
  },
}
