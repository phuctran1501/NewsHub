import { Clock, Flag, Reply, Send, Trash2 } from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { Button } from '@/components/common/Button'
import { UserAvatar } from '@/components/common/UserAvatar'
import type { CommentDto } from '@/types/comment'
import { cn } from '@/utils/cn'
import { formatRelativeTime } from '@/utils/date'

const MAX_COMMENT_LENGTH = 2000

interface CommentItemProps {
  comment: CommentDto
  isReply?: boolean
  isAuthenticated: boolean
  currentUserId?: string
  canModerateArticle: boolean
  isSubmittingReply: boolean
  onReplySubmit: (parentCommentId: string, content: string) => Promise<void>
  onRequestReport: (comment: CommentDto) => void
  onRequestDelete: (comment: CommentDto) => void
}

export function CommentItem({
  comment,
  isReply = false,
  isAuthenticated,
  currentUserId,
  canModerateArticle,
  isSubmittingReply,
  onReplySubmit,
  onRequestReport,
  onRequestDelete,
}: CommentItemProps) {
  const [isReplying, setIsReplying] = useState(false)
  const [replyContent, setReplyContent] = useState('')

  const isOwnComment = Boolean(currentUserId && comment.author.id === currentUserId)
  const isPendingModeration = comment.status === 'PendingModeration'
  const isOptimistic = comment.id.startsWith('temp-')
  const canReply = !isReply && isAuthenticated && comment.status === 'Visible' && !isOptimistic
  const canReport = isAuthenticated && !isOwnComment && comment.status === 'Visible' && !isOptimistic
  const canDelete = isAuthenticated && (isOwnComment || canModerateArticle) && !isOptimistic

  async function handleSubmitReply(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const trimmed = replyContent.trim()
    if (trimmed.length < 2 || trimmed.length > MAX_COMMENT_LENGTH) return

    try {
      await onReplySubmit(comment.id, trimmed)
      setReplyContent('')
      setIsReplying(false)
    } catch {
      // Lỗi đã được xử lý ở hook
    }
  }

  return (
    <div className={cn('space-y-3', isOptimistic && 'opacity-80')}>
      <div className="flex items-start gap-3">
        <UserAvatar
          fullName={comment.author.fullName}
          avatarUrl={comment.author.avatarUrl}
          size="sm"
          className={cn('shrink-0 mt-0.5', isReply ? 'h-7 w-7 text-[11px]' : 'h-8 w-8 text-xs')}
        />

        <div className="min-w-0 flex-1 space-y-1.5">
          {/* Author & Timestamp */}
          <div className="flex flex-wrap items-center gap-x-2 gap-y-1">
            <span className="text-xs sm:text-sm font-bold text-neutral-text-main dark:text-dark-text-main">
              {comment.author.fullName}
            </span>
            <span className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
              {isOptimistic ? 'Đang gửi...' : formatRelativeTime(comment.createdAt)}
            </span>

            {isPendingModeration && (
              <span className="inline-flex items-center gap-1 rounded-full border border-amber-300 dark:border-amber-800/60 bg-amber-50 dark:bg-amber-950/40 px-2 py-0.5 text-[10px] font-semibold text-amber-800 dark:text-amber-300">
                <Clock className="h-3 w-3" aria-hidden="true" />
                Bình luận đang chờ kiểm duyệt
              </span>
            )}
          </div>

          {/* Comment Body (plain-text an toàn chống XSS) */}
          <p className="text-sm leading-relaxed text-neutral-text-main dark:text-dark-text-main whitespace-pre-wrap break-words">
            {comment.content}
          </p>

          {isPendingModeration && comment.moderationReason && (
            <p className="text-[11px] text-amber-800 dark:text-amber-300">
              {comment.moderationReason}
            </p>
          )}

          {/* Action Row */}
          <div className="flex flex-wrap items-center gap-4 pt-0.5 text-xs text-neutral-text-muted dark:text-dark-text-muted">
            {canReply && (
              <button
                type="button"
                onClick={() => setIsReplying((prev) => !prev)}
                className="inline-flex items-center gap-1 font-medium hover:text-primary dark:hover:text-secondary transition-colors cursor-pointer"
              >
                <Reply className="h-3.5 w-3.5" aria-hidden="true" />
                <span>{isReplying ? 'Đóng trả lời' : 'Trả lời'}</span>
              </button>
            )}

            {canReport && (
              <button
                type="button"
                onClick={() => onRequestReport(comment)}
                className="inline-flex items-center gap-1 font-medium hover:text-amber-700 dark:hover:text-amber-300 transition-colors cursor-pointer"
              >
                <Flag className="h-3.5 w-3.5" aria-hidden="true" />
                <span>Báo cáo</span>
              </button>
            )}

            {canDelete && (
              <button
                type="button"
                onClick={() => onRequestDelete(comment)}
                className="inline-flex items-center gap-1 font-medium hover:text-accent-crimson transition-colors cursor-pointer"
              >
                <Trash2 className="h-3.5 w-3.5" aria-hidden="true" />
                <span>Xóa</span>
              </button>
            )}
          </div>

          {/* Inline Reply Form */}
          {isReplying && (
            <form onSubmit={handleSubmitReply} className="mt-2.5 space-y-2">
              <textarea
                rows={2}
                maxLength={MAX_COMMENT_LENGTH}
                value={replyContent}
                onChange={(event) => setReplyContent(event.target.value)}
                placeholder={`Phản hồi ${comment.author.fullName}...`}
                className="w-full rounded-lg border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-3 py-2 text-xs text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted dark:placeholder:text-dark-text-muted focus:border-primary dark:focus:border-secondary focus:outline-none resize-none"
              />
              <div className="flex items-center justify-between gap-2">
                <span className="text-[11px] tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
                  {replyContent.trim().length}/{MAX_COMMENT_LENGTH}
                </span>
                <div className="flex items-center gap-2">
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    onClick={() => {
                      setIsReplying(false)
                      setReplyContent('')
                    }}
                  >
                    Hủy
                  </Button>
                  <Button
                    type="submit"
                    variant="primary"
                    size="sm"
                    isLoading={isSubmittingReply}
                    disabled={replyContent.trim().length < 2}
                  >
                    <Send className="h-3.5 w-3.5" aria-hidden="true" />
                    <span>Gửi trả lời</span>
                  </Button>
                </div>
              </div>
            </form>
          )}
        </div>
      </div>

      {/* Nested Level-2 Replies */}
      {!isReply && comment.replies && comment.replies.length > 0 && (
        <div className="ml-7 sm:ml-10 border-l border-neutral-border dark:border-dark-border pl-4 space-y-4">
          {comment.replies.map((reply) => (
            <CommentItem
              key={reply.id}
              comment={reply}
              isReply
              isAuthenticated={isAuthenticated}
              currentUserId={currentUserId}
              canModerateArticle={canModerateArticle}
              isSubmittingReply={isSubmittingReply}
              onReplySubmit={onReplySubmit}
              onRequestReport={onRequestReport}
              onRequestDelete={onRequestDelete}
            />
          ))}
        </div>
      )}
    </div>
  )
}
