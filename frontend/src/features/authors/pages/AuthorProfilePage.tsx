import { ArrowLeft, Building2, Calendar, Eye, FileText } from 'lucide-react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { EmptyState } from '@/components/common/EmptyState'
import { Pagination } from '@/components/common/Pagination'
import { ArticleCardSkeleton, Skeleton } from '@/components/common/Skeleton'
import { UserAvatar } from '@/components/common/UserAvatar'
import { SelectDropdown } from '@/components/ui/select'
import { ArticleCard, usePublishedArticles } from '@/features/articles'
import { buildCompanyProfilePath, ROUTES } from '@/routes/paths'
import type { ArticleSortBy } from '@/types/article'
import { cn } from '@/utils/cn'
import { getCompanyMonogram } from '@/utils/company'
import { usePublicAuthorProfile } from '../hooks/useAuthors'

const SORT_OPTIONS: ReadonlyArray<{ value: ArticleSortBy; label: string }> = [
  { value: 'latest', label: 'Mới nhất' },
  { value: 'mostread', label: 'Đọc nhiều nhất' },
  { value: 'oldest', label: 'Cũ nhất' },
]

const PAGE_SIZE = 9

function parseSortBy(raw: string | null): ArticleSortBy {
  if (raw === 'mostread' || raw === 'oldest') return raw
  return 'latest'
}

function parsePageNumber(raw: string | null): number {
  const parsed = Number.parseInt(raw ?? '1', 10)
  return Number.isFinite(parsed) && parsed > 0 ? parsed : 1
}

function formatDate(value: string): string {
  const date = new Date(value)
  if (Number.isNaN(date.getTime())) return ''
  return date.toLocaleDateString('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  })
}

export function AuthorProfilePage() {
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()
  const [searchParams, setSearchParams] = useSearchParams()

  const sortBy = parseSortBy(searchParams.get('sortBy'))
  const pageNumber = parsePageNumber(searchParams.get('page'))

  const {
    data: author,
    isLoading: isLoadingProfile,
    isError: isProfileError,
  } = usePublicAuthorProfile(id)

  const {
    data: articlesResult,
    isLoading: isLoadingArticles,
    isFetching: isFetchingArticles,
    isError: isArticlesError,
    refetch: refetchArticles,
  } = usePublishedArticles(
    {
      authorId: author?.id,
      pageNumber,
      pageSize: PAGE_SIZE,
      sortBy,
    },
    { enabled: Boolean(author?.id) },
  )

  function updateQueryParams(next: { sortBy?: ArticleSortBy; page?: number }) {
    const nextParams = new URLSearchParams()
    const finalSort = next.sortBy ?? sortBy
    const finalPage = next.page ?? 1
    if (finalSort !== 'latest') nextParams.set('sortBy', finalSort)
    if (finalPage > 1) nextParams.set('page', String(finalPage))
    setSearchParams(nextParams)
  }

  if (isLoadingProfile) {
    return (
      <div className="max-w-7xl mx-auto px-6 lg:px-12 py-8 space-y-6">
        <Skeleton className="h-44 w-full rounded-2xl" />
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
          <ArticleCardSkeleton />
          <ArticleCardSkeleton />
          <ArticleCardSkeleton />
        </div>
      </div>
    )
  }

  if (isProfileError || !author) {
    return (
      <div className="max-w-7xl mx-auto px-6 lg:px-12 py-12">
        <EmptyState
          title="Không tìm thấy hồ sơ tác giả"
          description="Tác giả này không tồn tại hoặc tài khoản hiện không khả dụng."
          actionLabel="Về trang chủ"
          onAction={() => navigate(ROUTES.HOME)}
        />
      </div>
    )
  }

  const articles = articlesResult?.data ?? []
  const meta = articlesResult?.meta

  return (
    <div className="max-w-7xl mx-auto px-6 lg:px-12 py-8 space-y-8">
      <div>
        <button
          type="button"
          onClick={() => navigate(-1)}
          className="inline-flex items-center gap-1.5 text-xs font-medium text-neutral-text-muted dark:text-dark-text-muted hover:text-primary dark:hover:text-secondary transition-colors cursor-pointer"
        >
          <ArrowLeft size={14} strokeWidth={1.75} aria-hidden="true" />
          Quay lại
        </button>
      </div>

      {/* Author Masthead Card */}
      <section
        aria-labelledby="author-profile-heading"
        className="rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-6 sm:p-8"
      >
        <div className="flex flex-col md:flex-row md:items-start justify-between gap-6">
          <div className="flex flex-col sm:flex-row sm:items-start gap-5 min-w-0">
            <UserAvatar
              fullName={author.fullName}
              avatarUrl={author.avatarUrl}
              size="xl"
              className="h-20 w-20 sm:h-24 sm:w-24 shrink-0"
            />

            <div className="space-y-2.5 min-w-0">
              <h1
                id="author-profile-heading"
                className="text-2xl sm:text-3xl font-extrabold tracking-tight text-neutral-text-main dark:text-dark-text-main"
              >
                {author.fullName}
              </h1>

              <p className="text-sm leading-relaxed text-neutral-text-muted dark:text-dark-text-muted max-w-2xl">
                {author.bio || 'Phóng viên và cộng tác viên nội dung trên hệ thống Thời Báo Số NewsHub.'}
              </p>

              <div className="flex flex-wrap items-center gap-x-5 gap-y-2 pt-1 text-xs text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
                <span className="inline-flex items-center gap-1.5">
                  <FileText size={14} strokeWidth={1.75} aria-hidden="true" />
                  <strong className="font-semibold text-neutral-text-main dark:text-dark-text-main">
                    {author.publishedArticleCount.toLocaleString('vi-VN')}
                  </strong>{' '}
                  bài viết đã xuất bản
                </span>
                <span className="inline-flex items-center gap-1.5">
                  <Eye size={14} strokeWidth={1.75} aria-hidden="true" />
                  <strong className="font-semibold text-neutral-text-main dark:text-dark-text-main">
                    {author.totalViews.toLocaleString('vi-VN')}
                  </strong>{' '}
                  lượt đọc
                </span>
                {author.joinedAt && (
                  <span className="inline-flex items-center gap-1.5">
                    <Calendar size={14} strokeWidth={1.75} aria-hidden="true" />
                    Tham gia {formatDate(author.joinedAt)}
                  </span>
                )}
              </div>

              {author.companies.length > 0 && (
                <div className="flex flex-wrap items-center gap-2 pt-2">
                  <span className="inline-flex items-center gap-1 text-xs font-medium text-neutral-text-muted dark:text-dark-text-muted">
                    <Building2 size={13} strokeWidth={1.75} aria-hidden="true" />
                    Tòa soạn công tác:
                  </span>
                  {author.companies.map((company) => (
                    <Link
                      key={company.id}
                      to={buildCompanyProfilePath(company.code)}
                      className="inline-flex items-center gap-2 rounded-full border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-3 py-1 text-xs font-semibold text-primary dark:text-secondary hover:border-primary dark:hover:border-secondary transition-colors"
                    >
                      {company.avatarUrl ? (
                        <img
                          src={company.avatarUrl}
                          alt={company.name}
                          className="h-4 w-4 rounded-full object-cover"
                        />
                      ) : (
                        <span className="text-[10px] font-bold">
                          {getCompanyMonogram(company.name)}
                        </span>
                      )}
                      <span>{company.name}</span>
                    </Link>
                  ))}
                </div>
              )}
            </div>
          </div>
        </div>
      </section>

      {/* Published Articles Section */}
      <section aria-labelledby="author-articles-heading" className="space-y-5">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3 border-b border-neutral-border dark:border-dark-border pb-3">
          <h2
            id="author-articles-heading"
            className="text-xl font-bold tracking-[-0.015em] text-neutral-text-main dark:text-dark-text-main"
          >
            Bài viết của {author.fullName}
          </h2>

          <div className="flex items-center gap-2 self-start sm:self-auto">
            <span className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
              Sắp xếp:
            </span>
            <SelectDropdown
              aria-label="Sắp xếp bài viết của tác giả"
              value={sortBy}
              onValueChange={(value) => updateQueryParams({ sortBy: value as ArticleSortBy, page: 1 })}
              options={SORT_OPTIONS.map((opt) => ({ value: opt.value, label: opt.label }))}
              className="w-40"
            />
          </div>
        </div>

        {isLoadingArticles ? (
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
            {[0, 1, 2, 3, 4, 5].map((idx) => (
              <ArticleCardSkeleton key={idx} />
            ))}
          </div>
        ) : isArticlesError ? (
          <EmptyState
            title="Không thể tải danh sách bài viết"
            description="Đã xảy ra lỗi khi tải bài viết của tác giả này. Vui lòng thử lại."
            actionLabel="Thử lại"
            onAction={() => void refetchArticles()}
          />
        ) : articles.length === 0 ? (
          <EmptyState
            title="Chưa có bài viết đã xuất bản"
            description="Tác giả này hiện chưa có bài báo nào ở trạng thái công khai."
          />
        ) : (
          <div className="space-y-6">
            <div
              className={cn(
                'grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6 transition-opacity duration-150',
                isFetchingArticles && 'opacity-70',
              )}
            >
              {articles.map((article) => (
                <ArticleCard key={article.id} article={article} />
              ))}
            </div>

            {meta && (
              <Pagination
                pageNumber={meta.pageNumber}
                pageSize={meta.pageSize}
                totalCount={meta.totalCount}
                totalPages={meta.totalPages}
                hasPreviousPage={meta.hasPreviousPage}
                hasNextPage={meta.hasNextPage}
                isFetching={isFetchingArticles}
                onPageChange={(nextPage) => {
                  updateQueryParams({ page: nextPage })
                  window.scrollTo({ top: 0, behavior: 'smooth' })
                }}
              />
            )}
          </div>
        )}
      </section>
    </div>
  )
}
