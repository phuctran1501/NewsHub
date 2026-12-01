import type { ApiResponse, PagedApiResponse } from '@/types/api'
import type { ReadingHistoryItemDto } from '@/types/readingHistory'
import { apiClient, unwrapData, unwrapPaged } from './apiClient'

export const readingHistoryService = {
  async getMyReadingHistory(
    pageNumber = 1,
    pageSize = 10,
    signal?: AbortSignal,
  ): Promise<PagedApiResponse<ReadingHistoryItemDto>> {
    return unwrapPaged(
      apiClient.get<PagedApiResponse<ReadingHistoryItemDto>>('/api/v1/me/reading-history', {
        signal,
        params: { pageNumber, pageSize },
      }),
    )
  },

  async deleteReadingHistoryItem(historyId: string): Promise<{ message: string }> {
    return unwrapData(
      apiClient.delete<ApiResponse<{ message: string }>>(
        `/api/v1/me/reading-history/${encodeURIComponent(historyId)}`,
      ),
    )
  },

  async clearAllReadingHistory(): Promise<{ message: string; deletedCount: number }> {
    return unwrapData(
      apiClient.delete<ApiResponse<{ message: string; deletedCount: number }>>(
        '/api/v1/me/reading-history',
      ),
    )
  },
}
