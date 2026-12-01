import { Clock, Trash2, X } from 'lucide-react'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { Button } from '@/components/common/Button'
import { EmptyState } from '@/components/common/EmptyState'
import { Modal } from '@/components/common/Modal'
import { Pagination } from '@/components/common/Pagination'
import { Skeleton } from '@/components/common/Skeleton'
import { buildArticleDetailPath, ROUTES } from '@/routes/paths'
import { formatPublishedDate, formatRelativeTime } from '@/utils/date'
import {
  useClearAllReadingHistory,
  useDeleteReadingHistoryItem,
  useReadingHistoryPage,
} from '../hooks/useUserDashboard'

const PAGE_SIZE = 10

export function ReadingHistoryTab() {
  const navigate = useNavigate()
  const [pageNumber, setPageNumber] = useState(1)
  const [isClearModalOpen, setIsClearModalOpen] = useState(false)

  const { data: response, isLoading, isFetching, isError, refetch } = useReadingHistoryPage(
    pageNumber,
    PAGE_SIZE,
  )
  const deleteItemMutation = useDeleteReadingHistoryItem()
  const clearAllMutation = useClearAllReadingHistory()

  const items = response?.data ?? []
  const meta = response?.meta

  const handleDeleteHistoryItem = (historyId: string) => {
    deleteItemMutation.mutate(historyId, {
      onSuccess: () => {
        if (items.length === 1 && pageNumber > 1) {
          setPageNumber((prev) => Math.max(1, prev - 1))
        }
      },
    })
  }

  const handleConfirmClearAll = () => {
    clearAllMutation.mutate(undefined, {
      onSuccess: () => {
        setIsClearModalOpen(false)
        setPageNumber(1)
      },
    })
  }

  return (
    <section aria-label="Lịch sử đọc tin" className="space-y-5">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <p className="text-sm text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
          {meta
            ? `Ghi nhận ${meta.totalCount} bài viết bạn đã đọc gần đây.`
            : 'Danh sách các bài báo bạn đã xem gần đây.'}
        </p>

        {meta && meta.totalCount > 0 && (
          <Button
            variant="outline"
            size="sm"
            onClick={() => setIsClearModalOpen(true)}
            className="text-accent-crimson hover:border-accent-crimson"
          >
            <Trash2 size={14} strokeWidth={1.75} aria-hidden="true" />
            <span>Xóa toàn bộ lịch sử đọc</span>
          </Button>
        )}
      </div>

      {isLoading ? (
        <div className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface divide-y divide-neutral-border dark:divide-dark-border">
          {Array.from({ length: 5 }).map((_, idx) => (
            <div key={idx} className="flex items-center gap-4 p-4">
              <Skeleton className="h-16 w-24 shrink-0 rounded-lg" />
              <div className="flex-1 space-y-2">
                <Skeleton className="h-5 w-3/4" />
                <Skeleton className="h-4 w-36" />
              </div>
            </div>
          ))}
        </div>
      ) : isError ? (
        <EmptyState
          title="Không thể tải lịch sử đọc"
          description="Đã xảy ra lỗi khi tải lịch sử đọc của bạn. Vui lòng thử lại."
          actionLabel="Thử lại"
          onAction={() => void refetch()}
        />
      ) : items.length === 0 ? (
        <EmptyState
          title="Lịch sử đọc tin đang trống"
          description="Các bài báo bạn mở xem khi đang đăng nhập sẽ được tự động ghi nhận tại đây."
          actionLabel="Đọc tin mới nhất"
          onAction={() => navigate(ROUTES.HOME)}
        />
      ) : (
        <>
          <div className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface divide-y divide-neutral-border dark:divide-dark-border overflow-hidden">
            {items.map((item) => (
              <div
                key={item.historyId}
                className="flex items-center gap-4 p-4 hover:bg-neutral-bg/70 dark:hover:bg-dark-border/30 transition-colors"
              >
                <Link
                  to={buildArticleDetailPath(item.slug)}
                  className="h-16 w-24 sm:w-28 shrink-0 overflow-hidden rounded-lg border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg"
                >
                  {item.coverImageUrl ? (
                    <img
                      src={item.coverImageUrl}
                      alt={item.title}
                      loading="lazy"
                      className="h-full w-full object-cover"
                    />
                  ) : (
                    <div className="flex h-full w-full items-center justify-center text-[11px] font-medium text-neutral-text-muted dark:text-dark-text-muted">
                      NewsHub
                    </div>
                  )}
                </Link>

                <div className="min-w-0 flex-1">
                  <Link
                    to={buildArticleDetailPath(item.slug)}
                    className="block text-sm sm:text-base font-semibold leading-snug text-neutral-text-main dark:text-dark-text-main hover:text-primary dark:hover:text-secondary line-clamp-2 transition-colors"
                  >
                    {item.title}
                  </Link>
                  <div className="mt-1.5 flex flex-wrap items-center gap-2 text-xs text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
                    <span className="inline-flex items-center gap-1">
                      <Clock size={12} strokeWidth={1.75} aria-hidden="true" />
                      <span>Đọc {formatRelativeTime(item.readAt)}</span>
                    </span>
                    <span aria-hidden="true">·</span>
                    <span>{formatPublishedDate(item.readAt)}</span>
                  </div>
                </div>

                <div className="flex items-center gap-2 shrink-0">
                  <Link
                    to={buildArticleDetailPath(item.slug)}
                    className="hidden sm:inline-flex items-center rounded-lg border border-neutral-border dark:border-dark-border px-3 py-1.5 text-xs font-semibold text-neutral-text-main dark:text-dark-text-main hover:border-primary hover:text-primary dark:hover:border-secondary dark:hover:text-secondary transition-colors"
                  >
                    Đọc lại
                  </Link>

                  <button
                    type="button"
                    disabled={deleteItemMutation.isPending}
                    onClick={() => handleDeleteHistoryItem(item.historyId)}
                    aria-label={`Xóa "${item.title}" khỏi lịch sử đọc`}
                    title="Xóa khỏi lịch sử"
                    className="inline-flex h-8 w-8 items-center justify-center rounded-lg border border-neutral-border dark:border-dark-border text-neutral-text-muted dark:text-dark-text-muted hover:border-accent-crimson hover:text-accent-crimson disabled:opacity-50 transition-colors cursor-pointer"
                  >
                    <X size={14} strokeWidth={1.75} />
                  </button>
                </div>
              </div>
            ))}
          </div>

          {meta && meta.totalPages > 1 && (
            <Pagination
              pageNumber={meta.pageNumber}
              pageSize={meta.pageSize}
              totalCount={meta.totalCount}
              totalPages={meta.totalPages}
              hasPreviousPage={meta.hasPreviousPage}
              hasNextPage={meta.hasNextPage}
              isFetching={isFetching}
              onPageChange={setPageNumber}
            />
          )}
        </>
      )}

      <Modal
        isOpen={isClearModalOpen}
        onClose={() => !clearAllMutation.isPending && setIsClearModalOpen(false)}
        title="Xóa toàn bộ lịch sử đọc tin?"
        description="Hành động này sẽ dọn sạch lịch sử đọc của riêng tài khoản bạn."
        footer={
          <div className="flex items-center justify-end gap-2.5">
            <Button
              variant="outline"
              size="sm"
              disabled={clearAllMutation.isPending}
              onClick={() => setIsClearModalOpen(false)}
            >
              Hủy
            </Button>
            <Button
              variant="primary"
              size="sm"
              isLoading={clearAllMutation.isPending}
              onClick={handleConfirmClearAll}
              className="bg-accent-crimson hover:bg-accent-crimson-hover"
            >
              Xác nhận xóa sạch
            </Button>
          </div>
        }
      >
        <p>
          Toàn bộ{' '}
          <span className="font-semibold text-neutral-text-main dark:text-dark-text-main tabular-nums">
            {meta?.totalCount ?? 0}
          </span>{' '}
          mục lịch sử đọc tin của bạn sẽ bị xóa vĩnh viễn khỏi cơ sở dữ liệu và không thể khôi phục.
        </p>
      </Modal>
    </section>
  )
}
