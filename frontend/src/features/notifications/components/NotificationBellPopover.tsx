import { ArrowRight, Bell, CheckCheck } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Skeleton } from '@/components/common/Skeleton'
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip'
import { ROUTES } from '@/routes/paths'
import { isSafeInternalUrl, type NotificationItemDto } from '@/types/notification'
import {
  useDeleteNotification,
  useMarkAllNotificationsAsRead,
  useMarkNotificationAsRead,
  useNotifications,
  useUnreadNotificationCount,
} from '../hooks/useNotifications'
import { NotificationListItem } from './NotificationListItem'

export function NotificationBellPopover() {
  const navigate = useNavigate()
  const [isOpen, setIsOpen] = useState(false)
  const containerRef = useRef<HTMLDivElement>(null)

  const { data: unreadData } = useUnreadNotificationCount()
  const unreadCount = unreadData?.unreadCount ?? 0

  const {
    data: notificationsResponse,
    isLoading,
    isError,
    refetch,
  } = useNotifications({ pageNumber: 1, pageSize: 8 }, isOpen)

  const markReadMutation = useMarkNotificationAsRead()
  const markAllReadMutation = useMarkAllNotificationsAsRead()
  const deleteMutation = useDeleteNotification()

  useEffect(() => {
    if (!isOpen) return

    const handleClickOutside = (event: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(event.target as Node)) {
        setIsOpen(false)
      }
    }

    const handleEscape = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setIsOpen(false)
      }
    }

    document.addEventListener('mousedown', handleClickOutside)
    document.addEventListener('keydown', handleEscape)
    return () => {
      document.removeEventListener('mousedown', handleClickOutside)
      document.removeEventListener('keydown', handleEscape)
    }
  }, [isOpen])

  const items = notificationsResponse?.data ?? []
  const badgeText = unreadCount > 99 ? '99+' : String(unreadCount)

  const handleOpenNotification = (item: NotificationItemDto) => {
    if (!item.isRead) {
      markReadMutation.mutate(item.id)
    }
    setIsOpen(false)
    if (isSafeInternalUrl(item.targetUrl)) {
      navigate(item.targetUrl)
    } else {
      navigate(ROUTES.NOTIFICATIONS)
    }
  }

  return (
    <div ref={containerRef} className="relative">
      <Tooltip>
        <TooltipTrigger asChild>
          <button
            type="button"
            onClick={() => setIsOpen((prev) => !prev)}
            aria-label={
              unreadCount > 0 ? `Thông báo (${unreadCount} chưa đọc)` : 'Thông báo của bạn'
            }
            aria-expanded={isOpen}
            aria-haspopup="dialog"
            className="relative inline-flex items-center justify-center w-9 h-9 rounded-[10px] border border-neutral-border dark:border-dark-border text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main hover:border-primary dark:hover:border-secondary transition-colors cursor-pointer"
          >
            <Bell size={16} strokeWidth={1.75} />
            {unreadCount > 0 && (
              <span
                aria-hidden="true"
                className="absolute -top-1.5 -right-1.5 min-w-[18px] h-[18px] px-1 rounded-full bg-accent-crimson text-[10px] font-bold leading-[18px] text-center text-white tabular-nums"
              >
                {badgeText}
              </span>
            )}
          </button>
        </TooltipTrigger>
        <TooltipContent>Thông báo</TooltipContent>
      </Tooltip>

      {isOpen && (
        <div
          role="dialog"
          aria-label="Danh sách thông báo nhanh"
          className="fixed inset-x-3 top-16 sm:absolute sm:inset-x-auto sm:top-auto sm:right-0 sm:mt-2 sm:w-[390px] rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface shadow-[0_8px_24px_rgba(15,23,42,0.08)] z-50 overflow-hidden"
        >
          <div className="flex items-center justify-between gap-2 border-b border-neutral-border dark:border-dark-border px-4 py-3">
            <div className="flex items-center gap-2 min-w-0">
              <h2 className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
                Thông báo
              </h2>
              {unreadCount > 0 && (
                <span className="rounded-full bg-secondary-light dark:bg-secondary/15 px-2 py-0.5 text-[11px] font-semibold text-primary dark:text-secondary tabular-nums">
                  {unreadCount} chưa đọc
                </span>
              )}
            </div>

            {unreadCount > 0 && (
              <button
                type="button"
                disabled={markAllReadMutation.isPending}
                onClick={() => markAllReadMutation.mutate()}
                className="inline-flex items-center gap-1 text-xs font-medium text-primary dark:text-secondary hover:underline disabled:opacity-50 cursor-pointer shrink-0"
              >
                <CheckCheck size={13} strokeWidth={1.75} aria-hidden="true" />
                <span>Đọc tất cả</span>
              </button>
            )}
          </div>

          <div className="max-h-[400px] overflow-y-auto divide-y divide-neutral-border dark:divide-dark-border">
            {isLoading ? (
              <div className="space-y-3 p-4">
                <Skeleton className="h-14 w-full rounded-lg" />
                <Skeleton className="h-14 w-full rounded-lg" />
                <Skeleton className="h-14 w-full rounded-lg" />
              </div>
            ) : isError ? (
              <div className="p-6 text-center space-y-2">
                <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
                  Không thể tải danh sách thông báo lúc này.
                </p>
                <button
                  type="button"
                  onClick={() => void refetch()}
                  className="text-xs font-semibold text-primary dark:text-secondary hover:underline cursor-pointer"
                >
                  Thử lại
                </button>
              </div>
            ) : items.length === 0 ? (
              <div className="px-6 py-10 text-center">
                <p className="text-sm font-medium text-neutral-text-main dark:text-dark-text-main">
                  Chưa có thông báo nào
                </p>
                <p className="mt-1 text-xs text-neutral-text-muted dark:text-dark-text-muted">
                  Các cập nhật mới về bài viết, AI và tòa soạn sẽ xuất hiện ngay tại đây.
                </p>
              </div>
            ) : (
              items.map((item) => (
                <NotificationListItem
                  key={item.id}
                  item={item}
                  compact
                  isMarkingRead={markReadMutation.isPending}
                  isDeleting={deleteMutation.isPending}
                  onOpen={handleOpenNotification}
                  onMarkRead={(id) => markReadMutation.mutate(id)}
                  onDelete={(id) => deleteMutation.mutate(id)}
                />
              ))
            )}
          </div>

          <div className="border-t border-neutral-border dark:border-dark-border bg-neutral-bg/60 dark:bg-dark-bg/60 px-4 py-2.5">
            <button
              type="button"
              onClick={() => {
                setIsOpen(false)
                navigate(ROUTES.NOTIFICATIONS)
              }}
              className="flex w-full items-center justify-center gap-1.5 text-xs font-semibold text-primary dark:text-secondary hover:underline cursor-pointer"
            >
              <span>Xem tất cả thông báo</span>
              <ArrowRight size={13} strokeWidth={1.75} aria-hidden="true" />
            </button>
          </div>
        </div>
      )}
    </div>
  )
}
