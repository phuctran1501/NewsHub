import DOMPurify from 'dompurify'
import { FileCheck2, MessageSquare } from 'lucide-react'
import { useMemo, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { Badge } from '@/components/common/Badge'
import { Button } from '@/components/common/Button'
import { EmptyState } from '@/components/common/EmptyState'
import { Skeleton } from '@/components/common/Skeleton'
import { UserAvatar } from '@/components/common/UserAvatar'
import { SelectDropdown } from '@/components/ui/select'
import { buttonVariants } from '@/components/ui/variants'
import { CommentModerationTab } from '@/features/comments'
import { useMyCompanies } from '@/features/companies'
import { useAuth } from '@/hooks/useAuth'
import {
  ROUTES,
  buildCmsCompanyMembersPath,
  buildCompanyProfilePath,
} from '@/routes/paths'
import { isCompanyOwnerRole } from '@/types/company'
import { cn } from '@/utils/cn'
import { ReviewDecisionModal } from '../components/ReviewDecisionModal'
import {
  useEditorialArticleDetail,
  usePendingEditorialArticles,
  useReviewEditorialArticle,
} from '../hooks/useEditorialReview'

function formatDateTime(value: string): string {
  const date = new Date(value)
  if (Number.isNaN(date.getTime())) return ''
  return date.toLocaleString('vi-VN', {
    hour: '2-digit',
    minute: '2-digit',
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  })
}

export function EditorialReviewDashboardPage() {
  const { roleName } = useAuth()
  const navigate = useNavigate()
  const [searchParams, setSearchParams] = useSearchParams()
  const [pageNumber, setPageNumber] = useState(1)
  const [selectedArticleId, setSelectedArticleId] = useState<string>('')
  const [decisionModalMode, setDecisionModalMode] = useState<'RequestChanges' | 'Reject' | null>(
    null,
  )

  const { data: myCompanies = [], isLoading: isLoadingCompanies } = useMyCompanies()

  const ownedCompanies = useMemo(
    () => myCompanies.filter((company) => isCompanyOwnerRole(company.role)),
    [myCompanies],
  )

  const companyIdFromUrl = searchParams.get('companyId') ?? ''
  const activeReviewTab = searchParams.get('tab') === 'comments' ? 'comments' : 'articles'
  const activeCompany = useMemo(() => {
    if (ownedCompanies.length === 0) return null
    return ownedCompanies.find((c) => c.id === companyIdFromUrl) ?? ownedCompanies[0]
  }, [ownedCompanies, companyIdFromUrl])

  const {
    data: pendingResult,
    isLoading: isLoadingQueue,
    isError: isQueueError,
    refetch: refetchQueue,
  } = usePendingEditorialArticles(activeCompany?.id, { pageNumber, pageSize: 10 })

  const pendingItems = useMemo(() => pendingResult?.data ?? [], [pendingResult?.data])
  const effectiveSelectedArticleId = useMemo(() => {
    if (pendingItems.length === 0) return ''
    if (pendingItems.some((item) => item.id === selectedArticleId)) {
      return selectedArticleId
    }
    return pendingItems[0].id
  }, [pendingItems, selectedArticleId])

  const selectedQueueItem = useMemo(
    () => pendingItems.find((item) => item.id === effectiveSelectedArticleId) ?? null,
    [pendingItems, effectiveSelectedArticleId],
  )

  const {
    data: articleDetail,
    isLoading: isLoadingDetail,
    isError: isDetailError,
    refetch: refetchDetail,
  } = useEditorialArticleDetail(effectiveSelectedArticleId || undefined)

  const reviewMutation = useReviewEditorialArticle()
  const rawContentHtml = articleDetail?.contentHtml ?? ''

  const sanitizedHtml = useMemo(() => {
    if (!rawContentHtml) return ''
    return DOMPurify.sanitize(rawContentHtml, {
      ADD_ATTR: ['target', 'rel', 'width', 'height', 'data-list-style'],
    })
  }, [rawContentHtml])

  if (roleName !== 'Journalist') {
    return (
      <EmptyState
        title="Không gian dành riêng cho Chủ Tòa soạn"
        description="Bảng duyệt bài viết tòa soạn chỉ áp dụng cho tài khoản Nhà báo đang sở hữu Tòa soạn."
      />
    )
  }

  if (isLoadingCompanies) {
    return (
      <div className="space-y-4">
        <Skeleton className="h-10 w-72" />
        <div className="grid grid-cols-1 lg:grid-cols-[340px_1fr] gap-4">
          <Skeleton className="h-96 rounded-xl" />
          <Skeleton className="h-96 rounded-xl" />
        </div>
      </div>
    )
  }

  if (!activeCompany) {
    return (
      <EmptyState
        title="Bạn chưa sở hữu Tòa soạn nào"
        description="Chỉ Chủ sở hữu Tòa soạn (Owner) mới có quyền kiểm duyệt bài viết nộp lên. Bạn có thể đăng ký thành lập Tòa soạn mới hoặc xem danh sách tòa soạn đang tham gia."
        actionLabel="Mở Không gian Tòa soạn"
        onAction={() => navigate(ROUTES.CMS.COMPANIES)}
      />
    )
  }

  function handleSelectCompany(nextCompanyId: string) {
    const next = new URLSearchParams(searchParams)
    next.set('companyId', nextCompanyId)
    setSearchParams(next)
    setPageNumber(1)
    setSelectedArticleId('')
  }

  function handleSelectReviewTab(nextTab: 'articles' | 'comments') {
    const next = new URLSearchParams(searchParams)
    if (nextTab === 'articles') {
      next.delete('tab')
    } else {
      next.set('tab', 'comments')
    }
    setSearchParams(next)
  }

  function advanceAfterReview() {
    setSelectedArticleId('')
    if (pendingItems.length <= 1 && pageNumber > 1) {
      setPageNumber((prev) => Math.max(1, prev - 1))
    }
  }

  function handleApprove() {
    if (!activeCompany || !effectiveSelectedArticleId) return
    reviewMutation.mutate(
      {
        companyId: activeCompany.id,
        articleId: effectiveSelectedArticleId,
        payload: { action: 'Approve' },
      },
      {
        onSuccess: () => {
          advanceAfterReview()
        },
      },
    )
  }

  function handleConfirmDecision(editorialNotes: string) {
    if (!activeCompany || !effectiveSelectedArticleId || !decisionModalMode) return
    reviewMutation.mutate(
      {
        companyId: activeCompany.id,
        articleId: effectiveSelectedArticleId,
        payload: {
          action: decisionModalMode,
          editorialNotes,
        },
      },
      {
        onSuccess: () => {
          setDecisionModalMode(null)
          advanceAfterReview()
        },
      },
    )
  }

  const totalPending = pendingResult?.meta.totalCount ?? 0
  const totalPages = pendingResult?.meta.totalPages ?? 1

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="space-y-0.5">
          <h1 className="text-xl font-bold tracking-tight text-neutral-text-main dark:text-dark-text-main">
            Bảng Duyệt Bài Viết Tòa Soạn
          </h1>
          <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
            Thẩm định nội dung phóng viên nộp lên trước khi xuất bản chính thức dưới danh nghĩa Tòa
            soạn.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          {ownedCompanies.length > 1 ? (
            <SelectDropdown
              ariaLabel="Chọn Tòa soạn quản lý"
              value={activeCompany.id}
              onValueChange={handleSelectCompany}
              options={ownedCompanies.map((company) => ({
                value: company.id,
                label: `${company.name} (${company.code})`,
              }))}
              className="min-w-56"
            />
          ) : (
            <div className="inline-flex h-9 items-center gap-2 rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface px-3 text-xs font-semibold text-neutral-text-main dark:text-dark-text-main">
              <span>{activeCompany.name}</span>
              <span className="font-mono text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                {activeCompany.code}
              </span>
            </div>
          )}

          <Link
            to={buildCmsCompanyMembersPath(activeCompany.id)}
            className={buttonVariants({ variant: 'outline', size: 'sm' })}
          >
            Quản lý nhân sự
          </Link>

          <Link
            to={buildCompanyProfilePath(activeCompany.code)}
            className={buttonVariants({ variant: 'secondary', size: 'sm' })}
          >
            Hồ sơ công khai
          </Link>
        </div>
      </div>

      {/* Switcher: Duyệt bài viết vs Kiểm duyệt bình luận */}
      <div className="inline-flex items-center gap-1 rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-1">
        <button
          type="button"
          onClick={() => handleSelectReviewTab('articles')}
          className={cn(
            'inline-flex items-center gap-1.5 rounded-lg px-3.5 py-2 text-xs font-semibold transition-colors cursor-pointer',
            activeReviewTab === 'articles'
              ? 'bg-primary text-white dark:bg-secondary dark:text-primary'
              : 'text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main',
          )}
        >
          <FileCheck2 className="h-3.5 w-3.5" aria-hidden="true" />
          <span>Duyệt bài viết</span>
        </button>
        <button
          type="button"
          onClick={() => handleSelectReviewTab('comments')}
          className={cn(
            'inline-flex items-center gap-1.5 rounded-lg px-3.5 py-2 text-xs font-semibold transition-colors cursor-pointer',
            activeReviewTab === 'comments'
              ? 'bg-primary text-white dark:bg-secondary dark:text-primary'
              : 'text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main',
          )}
        >
          <MessageSquare className="h-3.5 w-3.5" aria-hidden="true" />
          <span>Kiểm duyệt bình luận</span>
        </button>
      </div>

      {activeReviewTab === 'comments' ? (
        <CommentModerationTab key={activeCompany.id} companyId={activeCompany.id} />
      ) : isLoadingQueue ? (
        <div className="grid grid-cols-1 lg:grid-cols-[340px_1fr] gap-4">
          <Skeleton className="h-130 rounded-xl" />
          <Skeleton className="h-130 rounded-xl" />
        </div>
      ) : isQueueError ? (
        <EmptyState
          title="Không thể tải danh sách bài chờ duyệt"
          description="Đã xảy ra lỗi khi kết nối tới hàng đợi biên tập. Vui lòng thử lại."
          actionLabel="Thử lại"
          onAction={() => void refetchQueue()}
        />
      ) : pendingItems.length === 0 ? (
        <EmptyState
          title="Không có bài viết nào đang chờ duyệt"
          description={`Tòa soạn ${activeCompany.name} hiện đã xử lý hết các bài nộp. Khi phóng viên nộp bài mới, bài viết sẽ xuất hiện tại đây.`}
          actionLabel="Quản lý nhân sự Tòa soạn"
          onAction={() => navigate(buildCmsCompanyMembersPath(activeCompany.id))}
        />
      ) : (
        <div className="grid grid-cols-1 lg:grid-cols-[340px_1fr] gap-4 items-start">
          {/* Left Queue */}
          <section
            aria-label="Hàng đợi bài viết chờ duyệt"
            className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface overflow-hidden"
          >
            <div className="flex items-center justify-between gap-2 px-4 py-3 border-b border-neutral-border dark:border-dark-border bg-neutral-bg/60 dark:bg-dark-bg/60">
              <h2 className="text-xs font-bold text-neutral-text-main dark:text-dark-text-main">
                Hàng đợi chờ duyệt ({totalPending})
              </h2>
              <Badge variant="pending">Chờ duyệt</Badge>
            </div>

            <div className="divide-y divide-neutral-border dark:divide-dark-border max-h-155 overflow-y-auto">
              {pendingItems.map((item) => {
                const isSelected = item.id === effectiveSelectedArticleId
                return (
                  <button
                    key={item.id}
                    type="button"
                    onClick={() => setSelectedArticleId(item.id)}
                    className={cn(
                      'w-full text-left px-4 py-3.5 transition-colors duration-150 cursor-pointer',
                      isSelected
                        ? 'bg-sidebar-active dark:bg-dark-border/80'
                        : 'hover:bg-neutral-bg dark:hover:bg-dark-bg/60',
                    )}
                  >
                    <p
                      className={cn(
                        'text-xs font-semibold line-clamp-2 leading-snug',
                        isSelected
                          ? 'text-primary dark:text-secondary'
                          : 'text-neutral-text-main dark:text-dark-text-main',
                      )}
                    >
                      {item.title}
                    </p>
                    <div className="mt-2 flex items-center justify-between gap-2 text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                      <span className="truncate font-medium">{item.authorName}</span>
                      <span className="shrink-0 tabular-nums">{item.readingTimeMinutes} phút đọc</span>
                    </div>
                    <p className="mt-1 text-[11px] text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
                      Nộp lúc {formatDateTime(item.updatedAt ?? item.createdAt)}
                    </p>
                  </button>
                )
              })}
            </div>

            {totalPages > 1 && (
              <div className="flex items-center justify-between gap-2 px-4 py-2.5 border-t border-neutral-border dark:border-dark-border bg-neutral-bg/50 dark:bg-dark-bg/50 text-xs">
                <span className="text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
                  Trang {pageNumber}/{totalPages}
                </span>
                <div className="flex items-center gap-1.5">
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    disabled={pageNumber <= 1}
                    onClick={() => setPageNumber((p) => Math.max(1, p - 1))}
                  >
                    Trước
                  </Button>
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    disabled={pageNumber >= totalPages}
                    onClick={() => setPageNumber((p) => p + 1)}
                  >
                    Sau
                  </Button>
                </div>
              </div>
            )}
          </section>

          {/* Right Article Reader & Editorial Controls */}
          <section
            aria-label="Nội dung thẩm định bài viết"
            className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface overflow-hidden"
          >
            {isLoadingDetail ? (
              <div className="p-6 space-y-4">
                <Skeleton className="h-6 w-32" />
                <Skeleton className="h-8 w-4/5" />
                <Skeleton className="aspect-video w-full rounded-xl" />
                <Skeleton className="h-4 w-full" />
                <Skeleton className="h-4 w-11/12" />
                <Skeleton className="h-4 w-3/4" />
              </div>
            ) : isDetailError || !articleDetail ? (
              <div className="p-6">
                <EmptyState
                  title="Không thể tải toàn văn bài viết"
                  description="Vui lòng thử tải lại để đọc nội dung thẩm định."
                  actionLabel="Tải lại"
                  onAction={() => void refetchDetail()}
                />
              </div>
            ) : (
              <>
                <div className="p-6 lg:p-7 max-h-155 overflow-y-auto space-y-5">
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <div className="flex flex-wrap items-center gap-1.5">
                      {articleDetail.categories.length > 0 ? (
                        articleDetail.categories.map((cat) => (
                          <Badge key={cat.id} variant="category">
                            {cat.name}
                          </Badge>
                        ))
                      ) : (
                        <Badge variant="neutral">Chưa gắn chuyên mục</Badge>
                      )}
                    </div>
                    <span className="text-xs text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
                      Nộp lúc {formatDateTime(articleDetail.updatedAt ?? articleDetail.createdAt)}
                    </span>
                  </div>

                  <h2 className="font-serif text-2xl font-bold leading-snug text-neutral-text-main dark:text-dark-text-main">
                    {articleDetail.title}
                  </h2>

                  <div className="flex flex-wrap items-center justify-between gap-3 pb-4 border-b border-neutral-border dark:border-dark-border">
                    <div className="flex items-center gap-2.5 min-w-0">
                      <UserAvatar
                        fullName={articleDetail.author.fullName}
                        avatarUrl={articleDetail.author.avatarUrl}
                        size="sm"
                      />
                      <div className="min-w-0">
                        <p className="text-xs font-bold text-neutral-text-main dark:text-dark-text-main truncate">
                          {articleDetail.author.fullName}
                        </p>
                        <p className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                          Ước tính {articleDetail.readingTimeMinutes} phút đọc
                          {articleDetail.sourceName ? ` · Nguồn: ${articleDetail.sourceName}` : ''}
                        </p>
                      </div>
                    </div>

                    {articleDetail.sourceUrl && (
                      <a
                        href={articleDetail.sourceUrl}
                        target="_blank"
                        rel="noopener noreferrer"
                        className="text-xs font-semibold text-primary dark:text-secondary hover:underline"
                      >
                        Kiểm tra nguồn trích dẫn
                      </a>
                    )}
                  </div>

                  {articleDetail.coverImage?.url && (
                    <figure className="overflow-hidden rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg">
                      <img
                        src={articleDetail.coverImage.url}
                        alt={articleDetail.title}
                        className="w-full aspect-video object-cover"
                      />
                    </figure>
                  )}

                  <div
                    className="article-prose max-w-3xl text-[15px] leading-[1.75] text-neutral-text-main dark:text-dark-text-main"
                    dangerouslySetInnerHTML={{ __html: sanitizedHtml }}
                  />
                </div>

                {/* Editorial Decision Footer — Strict Button Palette: outline, secondary, primary */}
                <div className="flex flex-wrap items-center justify-between gap-3 px-5 py-3.5 border-t border-neutral-border dark:border-dark-border bg-neutral-bg/70 dark:bg-dark-bg/70">
                  <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
                    Quyết định sẽ gửi thông báo trực tiếp tới tác giả{' '}
                    <span className="font-semibold text-neutral-text-main dark:text-dark-text-main">
                      {selectedQueueItem?.authorName ?? articleDetail.author.fullName}
                    </span>
                    .
                  </p>

                  <div className="flex flex-wrap items-center gap-2">
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      disabled={reviewMutation.isPending}
                      onClick={() => setDecisionModalMode('Reject')}
                    >
                      Từ chối đăng
                    </Button>
                    <Button
                      type="button"
                      variant="secondary"
                      size="sm"
                      disabled={reviewMutation.isPending}
                      onClick={() => setDecisionModalMode('RequestChanges')}
                    >
                      Yêu cầu chỉnh sửa
                    </Button>
                    <Button
                      type="button"
                      variant="primary"
                      size="sm"
                      isLoading={
                        reviewMutation.isPending &&
                        reviewMutation.variables?.payload.action === 'Approve'
                      }
                      disabled={reviewMutation.isPending}
                      onClick={handleApprove}
                    >
                      Duyệt xuất bản ngay
                    </Button>
                  </div>
                </div>
              </>
            )}
          </section>
        </div>
      )}

      {decisionModalMode && articleDetail && (
        <ReviewDecisionModal
          open={Boolean(decisionModalMode)}
          mode={decisionModalMode}
          articleTitle={articleDetail.title}
          isSubmitting={reviewMutation.isPending}
          onOpenChange={(open) => {
            if (!open) setDecisionModalMode(null)
          }}
          onConfirm={handleConfirmDecision}
        />
      )}
    </div>
  )
}
