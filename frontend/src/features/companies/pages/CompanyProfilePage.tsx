import { useMemo, useState } from 'react'
import { useLocation, useNavigate, useParams } from 'react-router-dom'
import { Badge } from '@/components/common/Badge'
import { Button } from '@/components/common/Button'
import { EmptyState } from '@/components/common/EmptyState'
import { Skeleton } from '@/components/common/Skeleton'
import { ArticleCard, usePublishedArticles } from '@/features/articles'
import { useMyCompanies } from '@/features/journalist/hooks/useCompanyHub'
import { useAuth } from '@/hooks/useAuth'
import { ROUTES } from '@/routes/paths'
import type { ArticleSortBy } from '@/types/article'
import { usePublicCompanyProfile } from '../hooks/useCompanyProfile'
import { useFollowedCompanyIds, useToggleFollowCompany } from '../hooks/usePublicCompanies'

function getCompanyMonogram(name: string): string {
  const parts = name
    .trim()
    .split(/\s+/)
    .filter(Boolean)
  if (parts.length === 0) return 'NH'
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase()
  return `${parts[0][0]}${parts[parts.length - 1][0]}`.toUpperCase()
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

export function CompanyProfilePage() {
  const { idOrCode } = useParams<{ idOrCode: string }>()
  const navigate = useNavigate()
  const location = useLocation()
  const { isAuthenticated } = useAuth()

  const [sortBy, setSortBy] = useState<ArticleSortBy>('latest')
  const [pageNumber, setPageNumber] = useState(1)

  const {
    data: company,
    isLoading: isLoadingProfile,
    isError: isProfileError,
    refetch: refetchProfile,
  } = usePublicCompanyProfile(idOrCode)

  const { followedIds } = useFollowedCompanyIds()
  const toggleFollow = useToggleFollowCompany()

  const { data: myCompanies = [] } = useMyCompanies()

  const isInternalMember = useMemo(() => {
    if (!company) return false
    return myCompanies.some((c) => c.id === company.id)
  }, [myCompanies, company])

  const {
    data: articlesResult,
    isLoading: isLoadingArticles,
    isError: isArticlesError,
    refetch: refetchArticles,
  } = usePublishedArticles(
    {
      companyId: company?.id,
      pageNumber,
      pageSize: 12,
      sortBy,
    },
    { enabled: Boolean(company?.id) },
  )

  if (isLoadingProfile) {
    return (
      <div className="max-w-7xl mx-auto px-6 lg:px-12 py-8 space-y-6">
        <Skeleton className="h-44 w-full rounded-xl" />
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
          <Skeleton className="h-72 rounded-xl" />
          <Skeleton className="h-72 rounded-xl" />
          <Skeleton className="h-72 rounded-xl" />
        </div>
      </div>
    )
  }

  if (isProfileError || !company) {
    return (
      <div className="max-w-7xl mx-auto px-6 lg:px-12 py-12">
        <EmptyState
          title="Không tìm thấy Tòa soạn"
          description="Tòa soạn này không tồn tại, chưa được cấp phép hoạt động hoặc đã giải thể."
          actionLabel="Về trang chủ"
          onAction={() => navigate(ROUTES.HOME)}
        />
      </div>
    )
  }

  const isFollowing = followedIds.has(company.id)
  const articles = articlesResult?.data ?? []
  const totalPages = articlesResult?.meta.totalPages ?? 1
  const totalCount = articlesResult?.meta.totalCount ?? company.publishedArticleCount

  function handleFollowClick() {
    if (!company) return
    if (!isAuthenticated) {
      const redirect = encodeURIComponent(`${location.pathname}${location.search}`)
      navigate(`${ROUTES.AUTH.LOGIN}?redirect=${redirect}`)
      return
    }
    toggleFollow.mutate(
      {
        companyId: company.id,
        companyName: company.name,
        isCurrentlyFollowing: isFollowing,
      },
      {
        onSuccess: () => {
          void refetchProfile()
        },
      },
    )
  }

  return (
    <div className="max-w-7xl mx-auto px-6 lg:px-12 py-8 space-y-8">
      {/* Masthead Header */}
      <section className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-6 lg:p-7 flex flex-wrap items-center justify-between gap-6">
        <div className="flex items-start sm:items-center gap-4 min-w-0">
          <div
            aria-hidden="true"
            className="flex h-16 w-16 shrink-0 items-center justify-center rounded-xl border border-neutral-border dark:border-dark-border bg-secondary-light dark:bg-secondary/15 text-xl font-bold text-primary dark:text-secondary"
          >
            {getCompanyMonogram(company.name)}
          </div>

          <div className="min-w-0 space-y-1.5">
            <div className="flex flex-wrap items-center gap-2">
              <Badge variant="category">Tòa soạn xác thực</Badge>
              <span className="font-mono text-[11px] px-2 py-0.5 rounded-md border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg text-neutral-text-main dark:text-dark-text-main">
                ID: {company.code}
              </span>
            </div>

            <h1 className="text-2xl font-bold tracking-tight text-neutral-text-main dark:text-dark-text-main break-words">
              {company.name}
            </h1>

            <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
              {company.ownerName ? (
                <>
                  Người sáng lập:{' '}
                  <strong className="font-semibold text-neutral-text-main dark:text-dark-text-main">
                    {company.ownerName}
                  </strong>{' '}
                  ·{' '}
                </>
              ) : null}
              Thành lập {formatDate(company.createdAt)}
            </p>

            <div className="flex flex-wrap items-center gap-3 pt-1 text-xs text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
              <span>
                <strong className="font-semibold text-neutral-text-main dark:text-dark-text-main">
                  {company.publishedArticleCount}
                </strong>{' '}
                bài báo chính thức
              </span>
              <span aria-hidden="true">·</span>
              <span>
                <strong className="font-semibold text-neutral-text-main dark:text-dark-text-main">
                  {company.memberCount}
                </strong>{' '}
                phóng viên
              </span>
              <span aria-hidden="true">·</span>
              <span>
                <strong className="font-semibold text-neutral-text-main dark:text-dark-text-main">
                  {company.followerCount}
                </strong>{' '}
                người theo dõi
              </span>
            </div>
          </div>
        </div>

        <div className="shrink-0">
          {isInternalMember ? (
            <Badge variant="published">Thành viên Tòa soạn</Badge>
          ) : (
            <Button
              type="button"
              variant={isFollowing ? 'outline' : 'primary'}
              size="md"
              isLoading={toggleFollow.isPending}
              onClick={handleFollowClick}
            >
              {isFollowing ? 'Đang theo dõi' : '+ Theo dõi Tòa soạn'}
            </Button>
          )}
        </div>
      </section>

      {/* Published Articles Stream */}
      <section aria-labelledby="company-articles-heading" className="space-y-5">
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-neutral-border dark:border-dark-border pb-3">
          <h2
            id="company-articles-heading"
            className="text-lg font-bold tracking-tight text-neutral-text-main dark:text-dark-text-main"
          >
            Bài viết chính thức ({totalCount})
          </h2>

          <div className="flex items-center gap-1.5">
            <Button
              type="button"
              variant={sortBy === 'latest' ? 'primary' : 'outline'}
              size="sm"
              onClick={() => {
                setSortBy('latest')
                setPageNumber(1)
              }}
            >
              Mới nhất
            </Button>
            <Button
              type="button"
              variant={sortBy === 'mostread' ? 'primary' : 'outline'}
              size="sm"
              onClick={() => {
                setSortBy('mostread')
                setPageNumber(1)
              }}
            >
              Đọc nhiều nhất
            </Button>
          </div>
        </div>

        {isLoadingArticles ? (
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
            {Array.from({ length: 6 }).map((_, idx) => (
              <Skeleton key={idx} className="h-72 rounded-xl" />
            ))}
          </div>
        ) : isArticlesError ? (
          <EmptyState
            title="Không thể tải danh sách bài viết"
            description="Đã xảy ra lỗi khi tải bài viết của Tòa soạn. Vui lòng thử lại."
            actionLabel="Thử lại"
            onAction={() => void refetchArticles()}
          />
        ) : articles.length === 0 ? (
          <EmptyState
            title="Chưa có bài viết chính thức nào"
            description="Tòa soạn hiện chưa xuất bản bài viết nào công khai. Hãy theo dõi để nhận thông báo khi có tin mới."
          />
        ) : (
          <>
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
              {articles.map((article) => (
                <ArticleCard key={article.id} article={article} />
              ))}
            </div>

            {totalPages > 1 && (
              <div className="flex items-center justify-between pt-4 border-t border-neutral-border dark:border-dark-border text-xs">
                <span className="text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
                  Trang {pageNumber} / {totalPages}
                </span>
                <div className="flex items-center gap-2">
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    disabled={pageNumber <= 1}
                    onClick={() => setPageNumber((p) => Math.max(1, p - 1))}
                  >
                    Trang trước
                  </Button>
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    disabled={pageNumber >= totalPages}
                    onClick={() => setPageNumber((p) => p + 1)}
                  >
                    Trang sau
                  </Button>
                </div>
              </div>
            )}
          </>
        )}
      </section>
    </div>
  )
}
