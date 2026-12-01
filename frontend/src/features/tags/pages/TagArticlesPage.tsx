import { ArrowLeft, Hash } from 'lucide-react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { Button } from '@/components/common/Button'
import { EmptyState } from '@/components/common/EmptyState'
import { Pagination } from '@/components/common/Pagination'
import { ArticleCardSkeleton, Skeleton } from '@/components/common/Skeleton'
import { ArticleCard } from '@/features/articles/components/ArticleCard'
import { buildSearchPath, ROUTES } from '@/routes/paths'
import { AppClientError } from '@/types/api'
import type { ArticleSortBy } from '@/types/article'
import { cn } from '@/utils/cn'
import { TrendingTagsCard } from '../components/TrendingTagsCard'
import { useArticlesByTag, useTagBySlug } from '../hooks/useTags'

const SORT_OPTIONS: ReadonlyArray<{ value: ArticleSortBy; label: string }> = [
  { value: 'latest', label: 'Mới nhất' },
  { value: 'mostread', label: 'Đọc nhiều nhất' },
  { value: 'oldest', label: 'Cũ nhất' },
]

const PAGE_SIZE = 8

function parseSortBy(raw: string | null): ArticleSortBy {
  if (raw === 'mostread' || raw === 'oldest') return raw
  return 'latest'
}

function parsePageNumber(raw: string | null): number {
  const parsed = Number.parseInt(raw ?? '1', 10)
  return Number.isFinite(parsed) && parsed > 0 ? parsed : 1
}

export function TagArticlesPage() {
  const { slug } = useParams<{ slug: string }>()
  const navigate = useNavigate()
  const [searchParams, setSearchParams] = useSearchParams()

  const sortBy = parseSortBy(searchParams.get('sortBy'))
  const pageNumber = parsePageNumber(searchParams.get('page'))

  const {
    data: tagDetail,
    isLoading: isLoadingTag,
    isError: isTagError,
    error: tagError,
    refetch: refetchTag,
  } = useTagBySlug(slug)

  const isNotFound =
    isTagError &&
    tagError instanceof AppClientError &&
    tagError.status === 404

  const {
    data: articlesResponse,
    isLoading: isLoadingArticles,
    isFetching: isFetchingArticles,
    isError: isArticlesError,
    refetch: refetchArticles,
  } = useArticlesByTag(
    slug,
    { pageNumber, pageSize: PAGE_SIZE, sortBy },
    { enabled: Boolean(tagDetail) && !isTagError },
  )

  const articles = articlesResponse?.data ?? []
  const meta = articlesResponse?.meta
  const totalArticleCount = meta?.totalCount ?? tagDetail?.publishedArticleCount ?? 0

  const updateQueryParams = (updates: { sortBy?: ArticleSortBy; page?: number }) => {
    const next = new URLSearchParams(searchParams)
    if (updates.sortBy !== undefined) {
      if (updates.sortBy === 'latest') {
        next.delete('sortBy')
      } else {
        next.set('sortBy', updates.sortBy)
      }
    }
    if (updates.page !== undefined) {
      if (updates.page <= 1) {
        next.delete('page')
      } else {
        next.set('page', String(updates.page))
      }
    }
    setSearchParams(next)
  }

  if (isNotFound) {
    const fallbackKeyword = (slug ?? '').replace(/-/g, ' ').trim()
    return (
      <div className="w-full bg-neutral-bg dark:bg-dark-bg py-12">
        <div className="w-full px-4 sm:px-6 lg:px-10 xl:px-14">
          <div className="mx-auto max-w-290 grid grid-cols-1 lg:grid-cols-12 gap-8 items-start">
            <div className="lg:col-span-8 space-y-4">
              <EmptyState
                title={`Không tìm thấy dòng sự kiện "#${slug ?? ''}"`}
                description="Thẻ sự kiện này chưa tồn tại hoặc chưa có bài viết nào được gắn thẻ."
                actionLabel="Về trang chủ"
                onAction={() => navigate(ROUTES.HOME)}
              />
              {fallbackKeyword.length > 0 && (
                <div className="flex justify-center">
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    onClick={() => navigate(buildSearchPath(fallbackKeyword, 'keyword'))}
                  >
                    Tìm bài viết chứa từ khóa "{fallbackKeyword}"
                  </Button>
                </div>
              )}
            </div>
            <aside className="lg:col-span-4">
              <TrendingTagsCard limit={10} surface="surface" />
            </aside>
          </div>
        </div>
      </div>
    )
  }

  if (isTagError) {
    return (
      <div className="w-full bg-neutral-bg dark:bg-dark-bg py-12">
        <div className="w-full px-4 sm:px-6 lg:px-10 xl:px-14">
          <div className="mx-auto max-w-290 grid grid-cols-1 lg:grid-cols-12 gap-8 items-start">
            <div className="lg:col-span-8">
              <EmptyState
                title="Không thể tải thông tin dòng sự kiện"
                description="Đã xảy ra lỗi kết nối máy chủ. Vui lòng thử lại sau giây lát."
                actionLabel="Thử lại"
                onAction={() => void refetchTag()}
              />
            </div>
            <aside className="lg:col-span-4">
              <TrendingTagsCard limit={10} surface="surface" />
            </aside>
          </div>
        </div>
      </div>
    )
  }

  return (
    <div className="w-full bg-neutral-bg dark:bg-dark-bg pb-12">
      {/* Topic Header Band */}
      <div className="w-full border-b border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface py-7 lg:py-9">
        <div className="w-full px-4 sm:px-6 lg:px-10 xl:px-14">
          <div className="mx-auto max-w-290 space-y-5">
            {/* Breadcrumb */}
            <nav
              aria-label="Điều hướng phân cấp"
              className="flex flex-wrap items-center gap-2 text-xs text-neutral-text-muted dark:text-dark-text-muted"
            >
              <Link
                to={ROUTES.HOME}
                className="inline-flex items-center gap-1 hover:text-primary dark:hover:text-secondary transition-colors"
              >
                <ArrowLeft className="h-3.5 w-3.5" aria-hidden="true" />
                Trang chủ
              </Link>
              <span aria-hidden="true">/</span>
              <span>Dòng sự kiện</span>
              {tagDetail && (
                <>
                  <span aria-hidden="true">/</span>
                  <span className="font-semibold text-neutral-text-main dark:text-dark-text-main">
                    #{tagDetail.name}
                  </span>
                </>
              )}
            </nav>

            {/* Title & Sort Bar */}
            {isLoadingTag ? (
              <div className="space-y-3">
                <Skeleton className="h-9 w-72" />
                <Skeleton className="h-4 w-56" />
              </div>
            ) : (
              <div className="flex flex-col gap-4 md:flex-row md:items-end md:justify-between">
                <div className="flex items-start gap-3.5">
                  <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-xl border border-primary/20 dark:border-secondary/25 bg-secondary-light/70 dark:bg-secondary/15 text-primary dark:text-secondary">
                    <Hash className="h-6 w-6" aria-hidden="true" />
                  </div>
                  <div className="space-y-1">
                    <h1 className="text-2xl sm:text-3xl font-bold tracking-tight text-neutral-text-main dark:text-dark-text-main">
                      {tagDetail?.name ?? slug}
                    </h1>
                    <p className="text-sm text-neutral-text-muted dark:text-dark-text-muted">
                      Tổng hợp{' '}
                      <span className="font-semibold tabular-nums text-neutral-text-main dark:text-dark-text-main">
                        {totalArticleCount}
                      </span>{' '}
                      bài viết đã xuất bản thuộc chủ đề sự kiện này.
                    </p>
                  </div>
                </div>

                {/* Sort Controls */}
                <div
                  role="group"
                  aria-label="Sắp xếp bài viết"
                  className="inline-flex items-center rounded-lg border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg p-1 self-start md:self-auto"
                >
                  {SORT_OPTIONS.map((option) => {
                    const isSelected = sortBy === option.value
                    return (
                      <button
                        key={option.value}
                        type="button"
                        onClick={() => updateQueryParams({ sortBy: option.value, page: 1 })}
                        className={cn(
                          'rounded-md px-3 py-1.5 text-xs font-semibold transition-colors cursor-pointer',
                          isSelected
                            ? 'bg-primary text-neutral-surface dark:bg-secondary dark:text-dark-bg'
                            : 'text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main',
                        )}
                      >
                        {option.label}
                      </button>
                    )
                  })}
                </div>
              </div>
            )}
          </div>
        </div>
      </div>

      {/* Main Content: 8/4 Editorial Grid */}
      <div className="w-full pt-8">
        <div className="w-full px-4 sm:px-6 lg:px-10 xl:px-14">
          <div className="mx-auto max-w-290 grid grid-cols-1 lg:grid-cols-12 gap-8 items-start">
            {/* Articles List (8/12) */}
            <div className="lg:col-span-8 space-y-6">
              {isLoadingArticles || isLoadingTag ? (
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-6">
                  {Array.from({ length: 4 }).map((_, idx) => (
                    <ArticleCardSkeleton key={idx} />
                  ))}
                </div>
              ) : isArticlesError ? (
                <EmptyState
                  title="Không thể tải danh sách bài viết"
                  description="Đã xảy ra lỗi kết nối khi tải các bài viết thuộc dòng sự kiện này."
                  actionLabel="Thử lại"
                  onAction={() => void refetchArticles()}
                />
              ) : articles.length === 0 ? (
                <EmptyState
                  title="Chưa có bài viết xuất bản nào"
                  description={`Hiện chưa có bài viết công khai nào gắn thẻ #${tagDetail?.name ?? slug}.`}
                  actionLabel="Khám phá tin mới trên trang chủ"
                  onAction={() => navigate(ROUTES.HOME)}
                />
              ) : (
                <>
                  <div
                    className={cn(
                      'grid grid-cols-1 sm:grid-cols-2 gap-6 transition-opacity',
                      isFetchingArticles && 'opacity-70',
                    )}
                  >
                    {articles.map((article) => (
                      <ArticleCard key={article.id} article={article} />
                    ))}
                  </div>

                  {meta && meta.totalPages > 1 && (
                    <div className="pt-2">
                      <Pagination
                        pageNumber={meta.pageNumber}
                        pageSize={meta.pageSize}
                        totalCount={meta.totalCount}
                        totalPages={meta.totalPages}
                        hasPreviousPage={meta.hasPreviousPage}
                        hasNextPage={meta.hasNextPage}
                        onPageChange={(nextPage) => {
                          updateQueryParams({ page: nextPage })
                          window.scrollTo({ top: 0, behavior: 'smooth' })
                        }}
                      />
                    </div>
                  )}
                </>
              )}
            </div>

            {/* Right Sticky Sidebar (4/12): Cross-discovery of Trending Event Tags */}
            <aside className="lg:col-span-4 lg:sticky lg:top-28 space-y-5">
              <TrendingTagsCard limit={10} activeSlug={slug} surface="surface" />
            </aside>
          </div>
        </div>
      </div>
    </div>
  )
}
