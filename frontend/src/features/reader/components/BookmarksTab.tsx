import { BookmarkX, Trash2 } from 'lucide-react'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { Badge } from '@/components/common/Badge'
import { Button } from '@/components/common/Button'
import { EmptyState } from '@/components/common/EmptyState'
import { Modal } from '@/components/common/Modal'
import { Pagination } from '@/components/common/Pagination'
import { Skeleton } from '@/components/common/Skeleton'
import { useToggleBookmark } from '@/features/articles/hooks/useBookmarks'
import { buildArticleDetailPath, ROUTES } from '@/routes/paths'
import { formatRelativeTime } from '@/utils/date'
import { useBookmarksPage, useClearAllBookmarks } from '../hooks/useUserDashboard'

const PAGE_SIZE = 9

export function BookmarksTab() {
  const navigate = useNavigate()
  const [pageNumber, setPageNumber] = useState(1)
  const [isClearModalOpen, setIsClearModalOpen] = useState(false)

  const { data: response, isLoading, isFetching, isError, refetch } = useBookmarksPage(
    pageNumber,
    PAGE_SIZE,
  )
  const toggleBookmarkMutation = useToggleBookmark()
  const clearAllMutation = useClearAllBookmarks()

  const items = response?.data ?? []
  const meta = response?.meta

  const handleRemoveBookmark = (articleId: string, articleTitle: string, articleSlug: string) => {
    toggleBookmarkMutation.mutate(
      {
        articleId,
        articleTitle,
        articleSlug,
        isCurrentlyBookmarked: true,
      },
      {
        onSuccess: () => {
          if (items.length === 1 && pageNumber > 1) {
            setPageNumber((prev) => Math.max(1, prev - 1))
          }
        },
      },
    )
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
    <section aria-label="Danh sách bài viết đã lưu" className="space-y-5">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <p className="text-sm text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
          {meta
            ? `Bạn đang lưu ${meta.totalCount} bài viết để đọc lại.`
            : 'Các bài viết bạn đã đánh dấu lưu trữ.'}
        </p>

        {meta && meta.totalCount > 0 && (
          <Button
            variant="outline"
            size="sm"
            onClick={() => setIsClearModalOpen(true)}
            className="text-accent-crimson hover:border-accent-crimson"
          >
            <Trash2 size={14} strokeWidth={1.75} aria-hidden="true" />
            <span>Xóa toàn bộ bài đã lưu</span>
          </Button>
        )}
      </div>

      {isLoading ? (
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-5">
          {Array.from({ length: 6 }).map((_, idx) => (
            <div
              key={idx}
              className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-4 space-y-3"
            >
              <Skeleton className="aspect-video w-full rounded-lg" />
              <Skeleton className="h-4 w-24 rounded-full" />
              <Skeleton className="h-5 w-full" />
              <Skeleton className="h-4 w-2/3" />
            </div>
          ))}
        </div>
      ) : isError ? (
        <EmptyState
          title="Không thể tải bài viết đã lưu"
          description="Đã xảy ra lỗi khi tải danh sách bookmark của bạn. Vui lòng thử lại."
          actionLabel="Thử lại"
          onAction={() => void refetch()}
        />
      ) : items.length === 0 ? (
        <EmptyState
          title="Chưa có bài viết nào được lưu"
          description="Nhấn nút Lưu bài viết khi đọc báo để cất giữ những bài phân tích quan trọng cho riêng bạn."
          actionLabel="Khám phá tin tức"
          onAction={() => navigate(ROUTES.HOME)}
        />
      ) : (
        <>
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-5">
            {items.map((item) => (
              <article
                key={item.articleId}
                className="flex flex-col rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface overflow-hidden hover:border-primary dark:hover:border-secondary transition-colors"
              >
                <Link
                  to={buildArticleDetailPath(item.slug)}
                  className="block aspect-video w-full overflow-hidden bg-neutral-bg dark:bg-dark-bg"
                >
                  {item.coverImageUrl ? (
                    <img
                      src={item.coverImageUrl}
                      alt={item.title}
                      loading="lazy"
                      className="h-full w-full object-cover"
                    />
                  ) : (
                    <div className="flex h-full w-full items-center justify-center text-xs font-medium text-neutral-text-muted dark:text-dark-text-muted">
                      NewsHub
                    </div>
                  )}
                </Link>

                <div className="flex flex-1 flex-col p-4">
                  <div className="flex items-center justify-between gap-2">
                    {item.categoryName ? (
                      <Badge variant="category">{item.categoryName}</Badge>
                    ) : (
                      <span />
                    )}
                    <span className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
                      Lưu {formatRelativeTime(item.savedAt)}
                    </span>
                  </div>

                  <Link
                    to={buildArticleDetailPath(item.slug)}
                    className="mt-2.5 text-base font-semibold leading-snug text-neutral-text-main dark:text-dark-text-main hover:text-primary dark:hover:text-secondary line-clamp-2 transition-colors"
                  >
                    {item.title}
                  </Link>

                  {item.authorName && (
                    <p className="mt-2 text-xs text-neutral-text-muted dark:text-dark-text-muted truncate">
                      Tác giả: {item.authorName}
                    </p>
                  )}

                  <div className="mt-auto pt-4 flex items-center justify-between gap-2 border-t border-neutral-border dark:border-dark-border">
                    <Link
                      to={buildArticleDetailPath(item.slug)}
                      className="text-xs font-semibold text-primary dark:text-secondary hover:underline"
                    >
                      Đọc bài viết
                    </Link>

                    <button
                      type="button"
                      disabled={toggleBookmarkMutation.isPending}
                      onClick={() => handleRemoveBookmark(item.articleId, item.title, item.slug)}
                      className="inline-flex items-center gap-1 rounded-lg border border-neutral-border dark:border-dark-border px-2.5 py-1 text-xs font-medium text-neutral-text-muted dark:text-dark-text-muted hover:border-accent-crimson hover:text-accent-crimson disabled:opacity-50 transition-colors cursor-pointer"
                    >
                      <BookmarkX size={13} strokeWidth={1.75} aria-hidden="true" />
                      <span>Bỏ lưu</span>
                    </button>
                  </div>
                </div>
              </article>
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
        title="Xóa toàn bộ bài viết đã lưu?"
        description="Hành động này không thể hoàn tác."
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
              Xác nhận xóa tất cả
            </Button>
          </div>
        }
      >
        <p>
          Toàn bộ{' '}
          <span className="font-semibold text-neutral-text-main dark:text-dark-text-main tabular-nums">
            {meta?.totalCount ?? 0}
          </span>{' '}
          bài viết trong danh sách yêu thích của tài khoản này sẽ bị gỡ bỏ khỏi cơ sở dữ liệu. Dữ
          liệu bài viết gốc trên NewsHub không bị ảnh hưởng.
        </p>
      </Modal>
    </section>
  )
}
