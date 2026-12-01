import { CheckCheck } from 'lucide-react'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Button } from '@/components/common/Button'
import { EmptyState } from '@/components/common/EmptyState'
import { Pagination } from '@/components/common/Pagination'
import { Skeleton } from '@/components/common/Skeleton'
import { ROUTES } from '@/routes/paths'
import { isSafeInternalUrl, type NotificationItemDto } from '@/types/notification'
import { cn } from '@/utils/cn'
import {
  useDeleteNotification,
  useMarkAllNotificationsAsRead,
  useMarkNotificationAsRead,
  useNotifications,
  useUnreadNotificationCount,
} from '../hooks/useNotifications'
import { NotificationListItem } from '../components/NotificationListItem'

type NotificationFilter = 'all' | 'unread' | 'read'

const FILTER_OPTIONS: ReadonlyArray<{ key: NotificationFilter; label: string }> = [
  { key: 'all', label: 'Tất cả' },
  { key: 'unread', label: 'Chưa đọc' },
  { key: 'read', label: 'Đã đọc' },
]

const PAGE_SIZE = 15

export function NotificationsPage() {
  const navigate = useNavigate()
  const [filter, setFilter] = useState<NotificationFilter>('all')
  const [pageNumber, setPageNumber] = useState(1)

  const isReadParam = filter === 'all' ? null : filter === 'read'

  const { data: unreadData } = useUnreadNotificationCount()
  const unreadCount = unreadData?.unreadCount ?? 0

  const {
    data: response,
    isLoading,
    isFetching,
    isError,
    refetch,
  } = useNotifications({ pageNumber, pageSize: PAGE_SIZE, isRead: isReadParam })

  const markReadMutation = useMarkNotificationAsRead()
  const markAllReadMutation = useMarkAllNotificationsAsRead()
  const deleteMutation = useDeleteNotification()

  const items = response?.data ?? []
  const meta = response?.meta

  const handleFilterChange = (nextFilter: NotificationFilter) => {
    setFilter(nextFilter)
    setPageNumber(1)
  }

  const handleDeleteNotification = (id: string) => {
    deleteMutation.mutate(id, {
      onSuccess: () => {
        if (items.length === 1 && pageNumber > 1) {
          setPageNumber((prev) => Math.max(1, prev - 1))
        }
      },
    })
  }

  const handleOpenNotification = (item: NotificationItemDto) => {
    if (!item.isRead) {
      markReadMutation.mutate(item.id)
    }
    if (isSafeInternalUrl(item.targetUrl)) {
      navigate(item.targetUrl)
    }
  }

  return (
    <div className="mx-auto w-full max-w-4xl px-4 sm:px-6 lg:px-8 py-8 pb-24 md:pb-12">
      <div className="flex flex-col sm:flex-row sm:items-end justify-between gap-4 pb-6 border-b border-neutral-border dark:border-dark-border">
        <div>
          <h1 className="text-2xl sm:text-3xl font-bold tracking-tight text-neutral-text-main dark:text-dark-text-main">
            Trung tâm thông báo
          </h1>
          <p className="mt-1.5 text-sm text-neutral-text-muted dark:text-dark-text-muted">
            Theo dõi cập nhật bài viết, kết quả tóm tắt AI, hoạt động tòa soạn và thông báo hệ thống.
          </p>
        </div>

        <Button
          variant="outline"
          size="sm"
          disabled={unreadCount === 0 || markAllReadMutation.isPending}
          isLoading={markAllReadMutation.isPending}
          onClick={() => markAllReadMutation.mutate()}
        >
          <CheckCheck size={15} strokeWidth={1.75} aria-hidden="true" />
          <span>Đánh dấu tất cả đã đọc</span>
        </Button>
      </div>

      <div className="mt-5 flex flex-wrap items-center justify-between gap-3">
        <div
          role="tablist"
          aria-label="Lọc trạng thái thông báo"
          className="inline-flex items-center rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-1"
        >
          {FILTER_OPTIONS.map((option) => {
            const isActive = filter === option.key
            return (
              <button
                key={option.key}
                type="button"
                role="tab"
                aria-selected={isActive}
                onClick={() => handleFilterChange(option.key)}
                className={cn(
                  'inline-flex items-center gap-1.5 rounded-lg px-3.5 py-1.5 text-xs font-semibold transition-colors cursor-pointer',
                  isActive
                    ? 'bg-primary text-white dark:bg-secondary dark:text-dark-bg'
                    : 'text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main',
                )}
              >
                <span>{option.label}</span>
                {option.key === 'unread' && unreadCount > 0 && (
                  <span
                    className={cn(
                      'rounded-full px-1.5 py-0.25 text-[10px] tabular-nums',
                      isActive
                        ? 'bg-white/20 text-white dark:bg-dark-bg/20 dark:text-dark-bg'
                        : 'bg-secondary-light text-primary dark:bg-secondary/15 dark:text-secondary',
                    )}
                  >
                    {unreadCount}
                  </span>
                )}
              </button>
            )
          })}
        </div>

        {meta && (
          <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
            Tổng cộng{' '}
            <span className="font-semibold text-neutral-text-main dark:text-dark-text-main">
              {meta.totalCount}
            </span>{' '}
            thông báo
          </p>
        )}
      </div>

      <div className="mt-5 rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface overflow-hidden">
        {isLoading ? (
          <div className="divide-y divide-neutral-border dark:divide-dark-border">
            {Array.from({ length: 5 }).map((_, idx) => (
              <div key={idx} className="p-5 space-y-2.5">
                <div className="flex items-center justify-between">
                  <Skeleton className="h-5 w-28 rounded-full" />
                  <Skeleton className="h-4 w-20" />
                </div>
                <Skeleton className="h-5 w-3/4" />
                <Skeleton className="h-4 w-full" />
              </div>
            ))}
          </div>
        ) : isError ? (
          <div className="p-8">
            <EmptyState
              title="Không thể tải thông báo"
              description="Đã xảy ra lỗi khi kết nối máy chủ. Vui lòng thử tải lại."
              actionLabel="Thử lại"
              onAction={() => void refetch()}
            />
          </div>
        ) : items.length === 0 ? (
          <div className="p-8">
            <EmptyState
              title={
                filter === 'unread'
                  ? 'Bạn đã đọc hết thông báo'
                  : filter === 'read'
                    ? 'Chưa có thông báo đã đọc'
                    : 'Chưa có thông báo nào'
              }
              description={
                filter === 'unread'
                  ? 'Mọi cập nhật mới nhất từ NewsHub sẽ tự động hiển thị tại đây ngay khi phát sinh.'
                  : 'Khi có bài viết mới từ tòa soạn bạn theo dõi hoặc phản hồi từ hệ thống, chúng sẽ xuất hiện tại đây.'
              }
              actionLabel="Về trang chủ đọc báo"
              onAction={() => navigate(ROUTES.HOME)}
            />
          </div>
        ) : (
          <div className="divide-y divide-neutral-border dark:divide-dark-border">
            {items.map((item) => (
              <NotificationListItem
                key={item.id}
                item={item}
                isMarkingRead={markReadMutation.isPending}
                isDeleting={deleteMutation.isPending}
                onOpen={handleOpenNotification}
                onMarkRead={(id) => markReadMutation.mutate(id)}
                onDelete={handleDeleteNotification}
              />
            ))}
          </div>
        )}
      </div>

      {meta && meta.totalPages > 1 && (
        <Pagination
          className="mt-6"
          pageNumber={meta.pageNumber}
          pageSize={meta.pageSize}
          totalCount={meta.totalCount}
          totalPages={meta.totalPages}
          hasPreviousPage={meta.hasPreviousPage}
          hasNextPage={meta.hasNextPage}
          isFetching={isFetching}
          itemLabel="thông báo"
          onPageChange={setPageNumber}
        />
      )}
    </div>
  )
}
