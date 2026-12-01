import { CheckCircle2, ExternalLink, EyeOff, Flag, Trash2 } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Button } from '@/components/common/Button'
import { Pagination } from '@/components/common/Pagination'
import { UserAvatar } from '@/components/common/UserAvatar'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { buildArticleDetailPath } from '@/routes/paths'
import { getReportReasonLabel } from '@/types/admin'
import {
  COMMENT_MODERATION_ACTION_VALUES,
  COMMENT_STATUS_VALUES,
  type ModerationCommentDto,
} from '@/types/comment'
import { cn } from '@/utils/cn'
import { formatRelativeTime } from '@/utils/date'
import {
  useDeleteComment,
  useModerateComment,
  useModerationComments,
} from '../hooks/useComments'

interface CommentModerationTabProps {
  companyId?: string
}

type FilterOption = {
  key: string
  label: string
  statusValue?: number
}

const FILTER_OPTIONS: FilterOption[] = [
  { key: 'queue', label: 'Cần xử lý', statusValue: undefined },
  { key: 'pending', label: 'Chờ kiểm duyệt', statusValue: COMMENT_STATUS_VALUES.PendingModeration },
  { key: 'hidden', label: 'Đã ẩn', statusValue: COMMENT_STATUS_VALUES.Hidden },
  { key: 'visible', label: 'Đang hiển thị', statusValue: COMMENT_STATUS_VALUES.Visible },
]

function getStatusBadgeMeta(status: string): { label: string; className: string } {
  switch (status) {
    case 'Visible':
      return {
        label: 'Đang hiển thị',
        className:
          'border-emerald-200 dark:border-emerald-800/60 bg-emerald-50 dark:bg-emerald-950/50 text-emerald-700 dark:text-emerald-300',
      }
    case 'Hidden':
      return {
        label: 'Đã ẩn',
        className:
          'border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-border/60 text-neutral-text-muted dark:text-dark-text-muted',
      }
    default:
      return {
        label: 'Chờ kiểm duyệt',
        className:
          'border-amber-200 dark:border-amber-800/60 bg-amber-50 dark:bg-amber-950/40 text-amber-800 dark:text-amber-300',
      }
  }
}

export function CommentModerationTab({ companyId }: CommentModerationTabProps) {
  const [activeFilterKey, setActiveFilterKey] = useState<string>('queue')
  const [pageNumber, setPageNumber] = useState(1)
  const [approvingId, setApprovingId] = useState<string | null>(null)
  const [hidingComment, setHidingComment] = useState<ModerationCommentDto | null>(null)
  const [hideReason, setHideReason] = useState('')
  const [deletingComment, setDeletingComment] = useState<ModerationCommentDto | null>(null)

  const activeFilter = FILTER_OPTIONS.find((f) => f.key === activeFilterKey) ?? FILTER_OPTIONS[0]

  const moderationQuery = useModerationComments({
    pageNumber,
    pageSize: 12,
    status: activeFilter.statusValue,
    companyId,
  })

  const moderateMutation = useModerateComment()
  const deleteMutation = useDeleteComment()

  const items = moderationQuery.data?.data ?? []
  const meta = moderationQuery.data?.meta

  function decrementPageIfLastItem() {
    if (items.length <= 1 && pageNumber > 1) {
      setPageNumber((p) => Math.max(1, p - 1))
    }
  }

  async function handleApprove(commentId: string) {
    setApprovingId(commentId)
    try {
      await moderateMutation.mutateAsync({
        commentId,
        payload: { action: COMMENT_MODERATION_ACTION_VALUES.Approve },
      })
      decrementPageIfLastItem()
    } finally {
      setApprovingId(null)
    }
  }

  return (
    <div className="space-y-4">
      {/* Filter Bar */}
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="inline-flex flex-wrap items-center gap-1 rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-1">
          {FILTER_OPTIONS.map((option) => {
            const isActive = activeFilterKey === option.key
            return (
              <button
                key={option.key}
                type="button"
                onClick={() => {
                  setActiveFilterKey(option.key)
                  setPageNumber(1)
                }}
                className={cn(
                  'rounded-lg px-3 py-1.5 text-xs font-semibold transition-colors cursor-pointer',
                  isActive
                    ? 'bg-primary text-white dark:bg-secondary dark:text-primary'
                    : 'text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main',
                )}
              >
                {option.label}
              </button>
            )
          })}
        </div>

        {meta && (
          <span className="text-xs font-semibold tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
            {meta.totalCount} bình luận
          </span>
        )}
      </div>

      {/* Table / List Container */}
      <div className="overflow-hidden rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface">
        {moderationQuery.isLoading ? (
          <div className="p-6 space-y-3">
            {[1, 2, 3].map((row) => (
              <div
                key={row}
                className="h-20 rounded-xl bg-neutral-bg dark:bg-dark-border/50 animate-pulse"
              />
            ))}
          </div>
        ) : moderationQuery.isError ? (
          <div className="p-8 text-center space-y-3">
            <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              Không thể tải danh sách bình luận cần kiểm duyệt.
            </p>
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() => void moderationQuery.refetch()}
            >
              Thử lại
            </Button>
          </div>
        ) : items.length === 0 ? (
          <div className="p-10 text-center space-y-1.5">
            <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              Không có bình luận nào trong danh mục này
            </p>
            <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
              Hàng đợi kiểm duyệt bình luận hiện đang sạch sẽ.
            </p>
          </div>
        ) : (
          <div className="divide-y divide-neutral-border dark:divide-dark-border">
            {items.map((item) => {
              const badge = getStatusBadgeMeta(item.status)
              const isActionPending =
                moderateMutation.isPending || deleteMutation.isPending

              return (
                <div key={item.id} className="p-4 sm:p-5 space-y-3">
                  {/* Top Row: Author + Status + Reports */}
                  <div className="flex flex-wrap items-start justify-between gap-3">
                    <div className="flex items-center gap-2.5 min-w-0">
                      <UserAvatar
                        fullName={item.author.fullName}
                        avatarUrl={item.author.avatarUrl}
                        size="sm"
                        className="h-8 w-8 shrink-0 text-xs"
                      />
                      <div className="min-w-0">
                        <div className="flex flex-wrap items-center gap-2">
                          <span className="text-sm font-bold text-neutral-text-main dark:text-dark-text-main">
                            {item.author.fullName}
                          </span>
                          <span className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
                            {formatRelativeTime(item.createdAt)}
                          </span>
                        </div>
                        {item.articleSlug && (
                          <Link
                            to={buildArticleDetailPath(item.articleSlug)}
                            target="_blank"
                            rel="noopener noreferrer"
                            className="inline-flex items-center gap-1 text-xs font-medium text-primary dark:text-secondary hover:underline max-w-full"
                          >
                            <span className="truncate max-w-md">{item.articleTitle}</span>
                            <ExternalLink className="h-3 w-3 shrink-0" aria-hidden="true" />
                          </Link>
                        )}
                      </div>
                    </div>

                    <div className="flex flex-wrap items-center gap-2">
                      {item.reportCount > 0 && (
                        <span className="inline-flex items-center gap-1 rounded-full border border-accent-crimson/30 bg-accent-crimson/10 px-2.5 py-0.5 text-[11px] font-semibold tabular-nums text-accent-crimson">
                          <Flag className="h-3 w-3" aria-hidden="true" />
                          {item.reportCount} báo cáo
                        </span>
                      )}
                      <span
                        className={cn(
                          'inline-flex items-center rounded-full border px-2.5 py-0.5 text-[11px] font-semibold',
                          badge.className,
                        )}
                      >
                        {badge.label}
                      </span>
                    </div>
                  </div>

                  {/* Comment Content */}
                  <div className="rounded-lg border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-3.5 py-2.5">
                    <p className="text-sm leading-relaxed text-neutral-text-main dark:text-dark-text-main whitespace-pre-wrap wrap-break-word">
                      {item.content}
                    </p>
                  </div>

                  {/* Moderation & Report Reasons */}
                  {(item.moderationReason || item.reportReasons.length > 0) && (
                    <div className="flex flex-wrap items-center gap-2 text-xs text-neutral-text-muted dark:text-dark-text-muted">
                      {item.moderationReason && (
                        <span className="text-primary dark:text-secondary font-medium">
                          Ghi chú: {item.moderationReason}
                        </span>
                      )}
                      {item.reportReasons.length > 0 && (
                        <span className="inline-flex flex-wrap items-center gap-1.5">
                          <span>Lý do báo cáo:</span>
                          {item.reportReasons.map((reason) => (
                            <span
                              key={reason}
                              className="rounded-md border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-2 py-0.5 text-[11px] font-medium"
                            >
                              {getReportReasonLabel(reason)}
                            </span>
                          ))}
                        </span>
                      )}
                    </div>
                  )}

                  {/* Quick Moderation Actions */}
                  <div className="flex flex-wrap items-center justify-end gap-2 pt-1">
                    {item.status !== 'Visible' && (
                      <Button
                        type="button"
                        variant="primary"
                        size="sm"
                        isLoading={approvingId === item.id}
                        disabled={isActionPending}
                        onClick={() => void handleApprove(item.id)}
                      >
                        <CheckCircle2 className="h-3.5 w-3.5" aria-hidden="true" />
                        <span>Duyệt hiển thị</span>
                      </Button>
                    )}

                    {item.status !== 'Hidden' && (
                      <Button
                        type="button"
                        variant="secondary"
                        size="sm"
                        disabled={isActionPending}
                        onClick={() => {
                          setHidingComment(item)
                          setHideReason('')
                        }}
                      >
                        <EyeOff className="h-3.5 w-3.5" aria-hidden="true" />
                        <span>Ẩn bình luận</span>
                      </Button>
                    )}

                    <Button
                      type="button"
                      variant="danger"
                      size="sm"
                      disabled={isActionPending}
                      onClick={() => setDeletingComment(item)}
                    >
                      <Trash2 className="h-3.5 w-3.5" aria-hidden="true" />
                      <span>Xóa vĩnh viễn</span>
                    </Button>
                  </div>
                </div>
              )
            })}
          </div>
        )}
      </div>

      {meta && meta.totalPages > 1 && (
        <Pagination
          pageNumber={meta.pageNumber}
          pageSize={meta.pageSize}
          totalCount={meta.totalCount}
          totalPages={meta.totalPages}
          hasPreviousPage={meta.hasPreviousPage}
          hasNextPage={meta.hasNextPage}
          onPageChange={(nextPage) => setPageNumber(nextPage)}
        />
      )}

      {/* Hide Reason Dialog */}
      <Dialog
        open={Boolean(hidingComment)}
        onOpenChange={(open) => {
          if (!open) setHidingComment(null)
        }}
      >
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Ẩn bình luận vi phạm</DialogTitle>
            <DialogDescription>
              Bình luận sẽ bị ẩn khỏi trang bài viết công khai và các báo cáo liên quan sẽ được đánh
              dấu đã xử lý.
            </DialogDescription>
          </DialogHeader>
          <div className="space-y-1.5">
            <label
              htmlFor="hide-comment-reason"
              className="text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
            >
              Lý do ẩn bình luận (tùy chọn)
            </label>
            <textarea
              id="hide-comment-reason"
              rows={3}
              maxLength={300}
              value={hideReason}
              onChange={(event) => setHideReason(event.target.value)}
              placeholder="Ví dụ: Vi phạm nội quy thảo luận văn minh / ngôn từ công kích cá nhân..."
              className="w-full rounded-lg border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-3 py-2 text-xs text-neutral-text-main dark:text-dark-text-main focus:border-primary dark:focus:border-secondary focus:outline-none resize-none"
            />
          </div>
          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() => setHidingComment(null)}
              disabled={moderateMutation.isPending}
            >
              Hủy bỏ
            </Button>
            <Button
              type="button"
              variant="primary"
              size="sm"
              isLoading={moderateMutation.isPending}
              onClick={async () => {
                if (!hidingComment) return
                await moderateMutation.mutateAsync({
                  commentId: hidingComment.id,
                  payload: {
                    action: COMMENT_MODERATION_ACTION_VALUES.Hide,
                    reason: hideReason.trim() || undefined,
                  },
                })
                decrementPageIfLastItem()
                setHidingComment(null)
                setHideReason('')
              }}
            >
              Xác nhận ẩn
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      {/* Permanent Delete Dialog */}
      <Dialog
        open={Boolean(deletingComment)}
        onOpenChange={(open) => {
          if (!open) setDeletingComment(null)
        }}
      >
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Xóa vĩnh viễn bình luận</DialogTitle>
            <DialogDescription>
              Bạn chắc chắn muốn xóa vĩnh viễn bình luận này khỏi hệ thống? Toàn bộ các câu trả lời
              con (nếu có) cũng sẽ bị xóa.
            </DialogDescription>
          </DialogHeader>
          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() => setDeletingComment(null)}
              disabled={deleteMutation.isPending}
            >
              Hủy bỏ
            </Button>
            <Button
              type="button"
              variant="danger"
              size="sm"
              isLoading={deleteMutation.isPending}
              onClick={async () => {
                if (!deletingComment) return
                await deleteMutation.mutateAsync(deletingComment.id)
                decrementPageIfLastItem()
                setDeletingComment(null)
              }}
            >
              Xóa vĩnh viễn
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  )
}
