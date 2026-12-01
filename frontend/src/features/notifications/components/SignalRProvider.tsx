import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useState, type ReactNode } from 'react'
import { toast } from '@/components/ui/toastManager'
import { useAuth } from '@/hooks/useAuth'
import { useSignalR } from '@/hooks/useSignalR'
import { queryKeys } from '@/lib/queryKeys'
import type {
  RealtimeNotificationPayload,
  SystemBroadcastPayload,
  UnreadNotificationCountDto,
} from '@/types/notification'
import { SystemBroadcastAlertModal } from './SystemBroadcastAlertModal'

const SENTIMENT_LABELS: Record<string, string> = {
  Positive: 'Tích cực',
  Negative: 'Tiêu cực',
  Neutral: 'Trung lập',
  Mixed: 'Đa chiều',
}

const ARTICLE_STATUS_LABELS: Record<string, string> = {
  Draft: 'Bản nháp',
  PendingReview: 'Chờ duyệt',
  NeedsRevision: 'Cần chỉnh sửa',
  Published: 'Đã xuất bản',
  Rejected: 'Bị từ chối',
  Archived: 'Đã lưu trữ',
}

interface SignalRProviderProps {
  children: ReactNode
}

export function SignalRProvider({ children }: SignalRProviderProps) {
  const queryClient = useQueryClient()
  const { isAuthenticated, isInitializing } = useAuth()
  const { connection } = useSignalR({
    enabled: !isInitializing,
    hubPath: '/hubs/notifications',
  })
  const [broadcastQueue, setBroadcastQueue] = useState<SystemBroadcastPayload[]>([])

  const dismissCurrentBroadcast = useCallback(() => {
    setBroadcastQueue((prev) => prev.slice(1))
  }, [])

  useEffect(() => {
    if (!connection) {
      return
    }

    const handleReceiveNotification = (payload: RealtimeNotificationPayload) => {
      if (isAuthenticated) {
        queryClient.setQueryData<UnreadNotificationCountDto>(
          queryKeys.notifications.unreadCount(),
          (prev) => ({ unreadCount: (prev?.unreadCount ?? 0) + 1 }),
        )

        void queryClient.invalidateQueries({ queryKey: queryKeys.notifications.all() })
      }

      toast.info(payload.title || 'Thông báo mới', payload.message, {
        dedupeKey: payload.id ? `notif-${payload.id}` : undefined,
        timeout: 6000,
      })
    }

    const handleAiSummaryCompleted = (
      articleId: string,
      sentiment: string,
      bulletPoints: string[],
    ) => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.articles.aiSummary(articleId) })

      const sentimentVi = SENTIMENT_LABELS[sentiment] ?? sentiment
      const summaryHint =
        bulletPoints?.length > 0
          ? `Đã tạo ${bulletPoints.length} ý chính · Cảm xúc: ${sentimentVi}.`
          : `Cảm xúc bài viết: ${sentimentVi}.`

      toast.success('AI đã hoàn tất tóm tắt bài viết', summaryHint, {
        dedupeKey: `ai-summary-${articleId}`,
        timeout: 6000,
      })
    }

    const handleArticleStatusChanged = (articleId: string, newStatus: string) => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.articles.all() })
      void queryClient.invalidateQueries({ queryKey: queryKeys.companies.all() })

      const statusLabel = ARTICLE_STATUS_LABELS[newStatus] ?? newStatus
      const isPositive = newStatus === 'Published'
      const isWarning = newStatus === 'NeedsRevision' || newStatus === 'Rejected' || newStatus === 'Archived'

      const title = 'Trạng thái bài viết đã thay đổi'
      const description = `Bài viết của bạn hiện ở trạng thái: ${statusLabel}.`
      const extra = { dedupeKey: `article-status-${articleId}-${newStatus}`, timeout: 6000 }

      if (isPositive) {
        toast.success(title, description, extra)
      } else if (isWarning) {
        toast.warning(title, description, extra)
      } else {
        toast.info(title, description, extra)
      }
    }

    const handleSystemBroadcast = (title: string, message: string) => {
      if (isAuthenticated) {
        queryClient.setQueryData<UnreadNotificationCountDto>(
          queryKeys.notifications.unreadCount(),
          (prev) => ({ unreadCount: (prev?.unreadCount ?? 0) + 1 }),
        )
        void queryClient.invalidateQueries({ queryKey: queryKeys.notifications.all() })
      }

      setBroadcastQueue((prev) => [
        ...prev,
        {
          title: title || 'Thông báo khẩn cấp từ hệ thống',
          message,
          receivedAt: new Date().toISOString(),
        },
      ])
    }

    connection.on('ReceiveNotification', handleReceiveNotification)
    connection.on('AiSummaryCompleted', handleAiSummaryCompleted)
    connection.on('ArticleStatusChanged', handleArticleStatusChanged)
    connection.on('SystemBroadcast', handleSystemBroadcast)

    return () => {
      connection.off('ReceiveNotification', handleReceiveNotification)
      connection.off('AiSummaryCompleted', handleAiSummaryCompleted)
      connection.off('ArticleStatusChanged', handleArticleStatusChanged)
      connection.off('SystemBroadcast', handleSystemBroadcast)
    }
  }, [connection, isAuthenticated, queryClient])

  const activeBroadcast = broadcastQueue[0] ?? null

  return (
    <>
      {children}
      <SystemBroadcastAlertModal
        broadcast={activeBroadcast}
        remainingCount={Math.max(0, broadcastQueue.length - 1)}
        onDismiss={dismissCurrentBroadcast}
      />
    </>
  )
}
