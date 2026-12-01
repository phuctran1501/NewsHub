import { UserMinus } from 'lucide-react'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { EmptyState } from '@/components/common/EmptyState'
import { Pagination } from '@/components/common/Pagination'
import { Skeleton } from '@/components/common/Skeleton'
import { useToggleFollowCompany } from '@/features/companies/hooks/usePublicCompanies'
import { buildCompanyProfilePath, ROUTES } from '@/routes/paths'
import { formatPublishedDate } from '@/utils/date'
import { useFollowedCompaniesPage } from '../hooks/useUserDashboard'

const PAGE_SIZE = 10

function getCompanyMonogram(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean)
  if (parts.length === 0) return 'NH'
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase()
  return `${parts[0][0]}${parts[parts.length - 1][0]}`.toUpperCase()
}

export function FollowedCompaniesTab() {
  const navigate = useNavigate()
  const [pageNumber, setPageNumber] = useState(1)

  const { data: response, isLoading, isFetching, isError, refetch } = useFollowedCompaniesPage(
    pageNumber,
    PAGE_SIZE,
  )
  const toggleFollowMutation = useToggleFollowCompany()

  const items = response?.data ?? []
  const meta = response?.meta

  const handleUnfollow = (companyId: string, companyName: string) => {
    toggleFollowMutation.mutate(
      {
        companyId,
        companyName,
        isCurrentlyFollowing: true,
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

  return (
    <section aria-label="Tòa soạn đang theo dõi" className="space-y-5">
      <p className="text-sm text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
        {meta
          ? `Bạn đang theo dõi ${meta.totalCount} tòa soạn trên NewsHub.`
          : 'Các tòa soạn bạn đang đăng ký nhận thông báo khi có bài viết mới.'}
      </p>

      {isLoading ? (
        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          {Array.from({ length: 4 }).map((_, idx) => (
            <div
              key={idx}
              className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 space-y-3"
            >
              <div className="flex items-center gap-3">
                <Skeleton className="h-11 w-11 rounded-xl" />
                <div className="flex-1 space-y-2">
                  <Skeleton className="h-5 w-44" />
                  <Skeleton className="h-4 w-28" />
                </div>
              </div>
              <Skeleton className="h-4 w-full" />
            </div>
          ))}
        </div>
      ) : isError ? (
        <EmptyState
          title="Không thể tải danh sách tòa soạn"
          description="Đã xảy ra lỗi khi tải các tòa soạn bạn đang theo dõi. Vui lòng thử lại."
          actionLabel="Thử lại"
          onAction={() => void refetch()}
        />
      ) : items.length === 0 ? (
        <EmptyState
          title="Bạn chưa theo dõi tòa soạn nào"
          description="Theo dõi các tòa soạn uy tín để nhận thông báo thời gian thực mỗi khi họ xuất bản bài viết mới."
          actionLabel="Khám phá tòa soạn"
          onAction={() => navigate(ROUTES.HOME)}
        />
      ) : (
        <>
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            {items.map((company) => (
              <article
                key={company.companyId}
                className="flex flex-col rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 hover:border-primary dark:hover:border-secondary transition-colors"
              >
                <div className="flex items-start gap-3.5">
                  <Link
                    to={buildCompanyProfilePath(company.companyCode || company.companyId)}
                    className="flex h-11 w-11 shrink-0 items-center justify-center rounded-xl border border-neutral-border dark:border-dark-border bg-secondary-light/60 dark:bg-secondary/15 text-sm font-bold text-primary dark:text-secondary"
                  >
                    {getCompanyMonogram(company.companyName)}
                  </Link>

                  <div className="min-w-0 flex-1">
                    <Link
                      to={buildCompanyProfilePath(company.companyCode || company.companyId)}
                      className="block truncate text-base font-semibold text-neutral-text-main dark:text-dark-text-main hover:text-primary dark:hover:text-secondary transition-colors"
                    >
                      {company.companyName}
                    </Link>

                    <div className="mt-1 flex flex-wrap items-center gap-2 text-xs text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
                      <span className="font-mono text-[11px] rounded bg-neutral-bg dark:bg-dark-bg px-1.5 py-0.5 border border-neutral-border dark:border-dark-border">
                        #{company.companyCode}
                      </span>
                      <span>{company.memberCount} nhà báo</span>
                    </div>
                  </div>
                </div>

                <div className="mt-4 space-y-1 text-xs text-neutral-text-muted dark:text-dark-text-muted">
                  {company.ownerName && (
                    <p>
                      Chủ tòa soạn:{' '}
                      <span className="font-medium text-neutral-text-main dark:text-dark-text-main">
                        {company.ownerName}
                      </span>
                    </p>
                  )}
                  <p className="tabular-nums">
                    Theo dõi từ {formatPublishedDate(company.followedAt)}
                  </p>
                </div>

                <div className="mt-auto pt-4 flex items-center justify-between gap-2 border-t border-neutral-border dark:border-dark-border">
                  <Link
                    to={buildCompanyProfilePath(company.companyCode || company.companyId)}
                    className="text-xs font-semibold text-primary dark:text-secondary hover:underline"
                  >
                    Xem hồ sơ tòa soạn
                  </Link>

                  <button
                    type="button"
                    disabled={toggleFollowMutation.isPending}
                    onClick={() => handleUnfollow(company.companyId, company.companyName)}
                    className="inline-flex items-center gap-1 rounded-lg border border-neutral-border dark:border-dark-border px-2.5 py-1 text-xs font-medium text-neutral-text-muted dark:text-dark-text-muted hover:border-accent-crimson hover:text-accent-crimson disabled:opacity-50 transition-colors cursor-pointer"
                  >
                    <UserMinus size={13} strokeWidth={1.75} aria-hidden="true" />
                    <span>Bỏ theo dõi</span>
                  </button>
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
              itemLabel="tòa soạn"
              onPageChange={setPageNumber}
            />
          )}
        </>
      )}
    </section>
  )
}
