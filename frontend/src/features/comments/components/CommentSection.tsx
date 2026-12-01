import { MessageSquare, Send } from 'lucide-react'
import { useMemo, useState, type FormEvent } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { Button } from '@/components/common/Button'
import { Pagination } from '@/components/common/Pagination'
import { Skeleton } from '@/components/common/Skeleton'
import { UserAvatar } from '@/components/common/UserAvatar'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { useMyCompanies } from '@/features/companies'
import { useAuth } from '@/hooks/useAuth'
import { ROUTES } from '@/routes/paths'
import type { CommentAuthorDto, CommentDto } from '@/types/comment'
import { isCompanyOwnerRole } from '@/types/company'
import {
  useArticleComments,
  useCreateComment,
  useDeleteComment,
  useReportComment,
} from '../hooks/useComments'
import { CommentItem } from './CommentItem'
import { ReportCommentModal } from './ReportCommentModal'

const MAX_COMMENT_LENGTH = 2000
const PAGE_SIZE = 10

interface CommentSectionProps {
  articleId: string
  articleCompanyId?: string | null
}

export function CommentSection({ articleId, articleCompanyId }: CommentSectionProps) {
  const { user, roleName, isAuthenticated } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()

  const [pageNumber, setPageNumber] = useState(1)
  const [content, setContent] = useState('')
  const [reportingComment, setReportingComment] = useState<CommentDto | null>(null)
  const [deletingComment, setDeletingComment] = useState<CommentDto | null>(null)

  const pageParams = useMemo(() => ({ pageNumber, pageSize: PAGE_SIZE }), [pageNumber])

  const {
    data: commentsResponse,
    isLoading,
    isError,
    refetch,
  } = useArticleComments(articleId, pageParams, Boolean(articleId))

  const shouldCheckOwner = isAuthenticated && roleName === 'Journalist' && Boolean(articleCompanyId)
  const { data: myCompanies = [] } = useMyCompanies()

  const canModerateArticle = useMemo(() => {
    if (!isAuthenticated) return false
    if (roleName === 'Admin') return true
    if (!shouldCheckOwner || !articleCompanyId) return false
    return myCompanies.some((c) => c.id === articleCompanyId && isCompanyOwnerRole(c.role))
  }, [isAuthenticated, roleName, shouldCheckOwner, articleCompanyId, myCompanies])

  const currentAuthor: CommentAuthorDto | null = useMemo(() => {
    if (!user) return null
    return {
      id: user.id,
      fullName: user.fullName,
      avatarUrl: user.avatarUrl ?? null,
    }
  }, [user])

  const createMutation = useCreateComment(articleId, currentAuthor, pageParams)
  const deleteMutation = useDeleteComment(articleId)
  const reportMutation = useReportComment(articleId)

  const comments = commentsResponse?.data ?? []
  const meta = commentsResponse?.meta
  const totalCount = meta?.totalCount ?? 0

  function handleLoginRedirect() {
    const returnUrl = `${location.pathname}${location.search}`
    navigate(`${ROUTES.AUTH.LOGIN}?returnUrl=${encodeURIComponent(returnUrl)}`)
  }

  async function handleSubmitRootComment(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const trimmed = content.trim()
    if (trimmed.length < 2 || trimmed.length > MAX_COMMENT_LENGTH) return

    if (pageNumber !== 1) {
      setPageNumber(1)
    }

    try {
      await createMutation.mutateAsync({ content: trimmed })
      setContent('')
    } catch {
      // Lỗi đã được xử lý và rollback trong useCreateComment
    }
  }

  async function handleReplySubmit(parentCommentId: string, replyText: string) {
    await createMutation.mutateAsync({
      content: replyText,
      parentCommentId,
    })
  }

  return (
    <section
      id="article-comments"
      aria-label="Khu vực thảo luận độc giả"
      className="border-t border-neutral-border dark:border-dark-border pt-7 space-y-6"
    >
      {/* Header */}
      <div className="flex items-center justify-between gap-3">
        <h2 className="inline-flex items-center gap-2 text-lg font-bold text-neutral-text-main dark:text-dark-text-main">
          <MessageSquare className="h-5 w-5 text-primary dark:text-secondary" aria-hidden="true" />
          <span>Thảo luận độc giả</span>
        </h2>
        <span className="text-xs font-semibold tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
          {totalCount} bình luận
        </span>
      </div>

      {/* Composer or Login Prompt */}
      {isAuthenticated && user ? (
        <form
          onSubmit={handleSubmitRootComment}
          className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg p-4 space-y-3"
        >
          <div className="flex items-start gap-3">
            <UserAvatar
              fullName={user.fullName}
              avatarUrl={user.avatarUrl}
              size="sm"
              className="h-8 w-8 shrink-0 mt-0.5 text-xs"
            />
            <textarea
              rows={3}
              maxLength={MAX_COMMENT_LENGTH}
              value={content}
              onChange={(event) => setContent(event.target.value)}
              placeholder="Chia sẻ góc nhìn văn minh, tôn trọng sự thật về bài viết này..."
              aria-label="Nhập bình luận của bạn"
              className="w-full rounded-lg border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface px-3.5 py-2.5 text-sm text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted dark:placeholder:text-dark-text-muted focus:border-primary dark:focus:border-secondary focus:outline-none resize-none"
            />
          </div>

          <div className="flex flex-wrap items-center justify-between gap-2 pl-11">
            <span className="text-xs tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
              {content.trim().length}/{MAX_COMMENT_LENGTH} ký tự
            </span>

            <Button
              type="submit"
              variant="primary"
              size="sm"
              isLoading={createMutation.isPending}
              disabled={content.trim().length < 2}
            >
              <Send className="h-3.5 w-3.5" aria-hidden="true" />
              <span>Gửi bình luận</span>
            </Button>
          </div>
        </form>
      ) : (
        <div className="flex flex-wrap items-center justify-between gap-4 rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-5 py-4">
          <div className="space-y-0.5">
            <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              Vui lòng đăng nhập để tham gia thảo luận
            </p>
            <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
              Bình luận của bạn góp phần xây dựng cộng đồng độc giả văn minh trên NewsHub.
            </p>
          </div>
          <Button type="button" variant="primary" size="sm" onClick={handleLoginRedirect}>
            Đăng nhập ngay
          </Button>
        </div>
      )}

      {/* Comments List */}
      {isLoading ? (
        <div className="space-y-5">
          {[1, 2, 3].map((item) => (
            <div key={item} className="flex items-start gap-3">
              <Skeleton className="h-8 w-8 rounded-full shrink-0" />
              <div className="flex-1 space-y-2">
                <Skeleton className="h-4 w-40" />
                <Skeleton className="h-4 w-full" />
                <Skeleton className="h-4 w-3/4" />
              </div>
            </div>
          ))}
        </div>
      ) : isError ? (
        <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-4 py-3 text-xs text-neutral-text-muted dark:text-dark-text-muted">
          <span>Không thể tải danh sách bình luận lúc này.</span>
          <Button type="button" variant="outline" size="sm" onClick={() => void refetch()}>
            Thử lại
          </Button>
        </div>
      ) : comments.length === 0 ? (
        <div className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-bg/60 dark:bg-dark-bg/60 px-5 py-8 text-center space-y-1">
          <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
            Chưa có bình luận nào cho bài viết này
          </p>
          <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
            Hãy là người đầu tiên chia sẻ ý kiến của bạn.
          </p>
        </div>
      ) : (
        <div className="divide-y divide-neutral-border dark:divide-dark-border">
          {comments.map((comment) => (
            <div key={comment.id} className="py-5 first:pt-1 last:pb-1">
              <CommentItem
                comment={comment}
                isAuthenticated={isAuthenticated}
                currentUserId={user?.id}
                canModerateArticle={canModerateArticle}
                isSubmittingReply={createMutation.isPending}
                onReplySubmit={handleReplySubmit}
                onRequestReport={(target) => setReportingComment(target)}
                onRequestDelete={(target) => setDeletingComment(target)}
              />
            </div>
          ))}
        </div>
      )}

      {meta && meta.totalPages > 1 && (
        <div className="pt-2">
          <Pagination
            pageNumber={meta.pageNumber}
            pageSize={meta.pageSize}
            totalCount={meta.totalCount}
            totalPages={meta.totalPages}
            hasPreviousPage={meta.hasPreviousPage}
            hasNextPage={meta.hasNextPage}
            onPageChange={(nextPage) => setPageNumber(nextPage)}
          />
        </div>
      )}

      {/* Report Modal */}
      <ReportCommentModal
        open={Boolean(reportingComment)}
        onOpenChange={(open) => {
          if (!open) setReportingComment(null)
        }}
        isSubmitting={reportMutation.isPending}
        onSubmit={async (payload) => {
          if (!reportingComment) return
          await reportMutation.mutateAsync({ commentId: reportingComment.id, payload })
        }}
      />

      {/* Delete Confirmation Dialog */}
      <Dialog
        open={Boolean(deletingComment)}
        onOpenChange={(open) => {
          if (!open) setDeletingComment(null)
        }}
      >
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Xác nhận xóa bình luận</DialogTitle>
            <DialogDescription>
              Hành động này sẽ xóa vĩnh viễn bình luận (kèm các câu trả lời bên dưới nếu có) và
              không thể hoàn tác.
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
                const isRootComment = !deletingComment.parentCommentId
                await deleteMutation.mutateAsync(deletingComment.id)
                if (isRootComment && comments.length <= 1 && pageNumber > 1) {
                  setPageNumber((p) => Math.max(1, p - 1))
                }
                setDeletingComment(null)
              }}
            >
              Xóa bình luận
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </section>
  )
}
