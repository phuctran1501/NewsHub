import { Hash, RefreshCw, TrendingUp } from 'lucide-react'
import { Link } from 'react-router-dom'
import { Skeleton } from '@/components/common/Skeleton'
import { buildTagPath } from '@/routes/paths'
import { cn } from '@/utils/cn'
import { useTrendingTags } from '../hooks/useTags'

interface TrendingTagsCardProps {
  limit?: number
  activeSlug?: string
  surface?: 'surface' | 'bg'
  className?: string
}

export function TrendingTagsCard({
  limit = 10,
  activeSlug,
  surface = 'surface',
  className,
}: TrendingTagsCardProps) {
  const {
    data: tags = [],
    isLoading,
    isError,
    refetch,
  } = useTrendingTags(limit)

  const surfaceClass =
    surface === 'bg'
      ? 'bg-neutral-bg dark:bg-dark-bg'
      : 'bg-neutral-surface dark:bg-dark-surface'

  return (
    <section
      aria-label="Chủ đề dòng sự kiện nổi bật"
      className={cn(
        'rounded-xl border border-neutral-border dark:border-dark-border p-5 space-y-4',
        surfaceClass,
        className,
      )}
    >
      <div className="flex items-center justify-between gap-2 border-b border-neutral-border dark:border-dark-border pb-3">
        <h2 className="inline-flex items-center gap-2 text-sm font-bold text-neutral-text-main dark:text-dark-text-main">
          <TrendingUp className="h-4 w-4 text-primary dark:text-secondary" aria-hidden="true" />
          <span>Chủ đề đang nóng</span>
        </h2>
        <span className="text-[11px] font-medium text-neutral-text-muted dark:text-dark-text-muted">
          7 ngày qua
        </span>
      </div>

      {isLoading ? (
        <div className="flex flex-wrap gap-2">
          {Array.from({ length: 8 }).map((_, idx) => (
            <Skeleton key={idx} className="h-7 w-24 rounded-full" />
          ))}
        </div>
      ) : isError ? (
        <div className="flex items-center justify-between gap-3 rounded-lg border border-neutral-border dark:border-dark-border px-3 py-2.5 text-xs text-neutral-text-muted dark:text-dark-text-muted">
          <span>Không thể tải chủ đề nổi bật.</span>
          <button
            type="button"
            onClick={() => void refetch()}
            className="inline-flex items-center gap-1 font-semibold text-primary dark:text-secondary hover:underline cursor-pointer"
          >
            <RefreshCw className="h-3.5 w-3.5" aria-hidden="true" />
            Thử lại
          </button>
        </div>
      ) : tags.length === 0 ? (
        <p className="text-xs leading-relaxed text-neutral-text-muted dark:text-dark-text-muted">
          Chưa có thẻ dòng sự kiện nổi bật trong tuần này.
        </p>
      ) : (
        <div className="flex flex-wrap gap-2">
          {tags.map((tag) => {
            const isActive = activeSlug?.toLowerCase() === tag.slug.toLowerCase()
            const countDisplay = tag.recentArticleCount > 0 ? tag.recentArticleCount : tag.usageCount

            return (
              <Link
                key={tag.id}
                to={buildTagPath(tag.slug)}
                aria-current={isActive ? 'page' : undefined}
                className={cn(
                  'group inline-flex items-center gap-1.5 rounded-full border px-3 py-1 text-xs font-medium transition-colors',
                  isActive
                    ? 'border-primary bg-primary text-neutral-surface dark:border-secondary dark:bg-secondary dark:text-dark-bg font-semibold'
                    : 'border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg text-neutral-text-main dark:text-dark-text-main hover:border-primary/50 hover:text-primary dark:hover:border-secondary/50 dark:hover:text-secondary',
                )}
              >
                <Hash
                  className={cn(
                    'h-3 w-3 shrink-0',
                    isActive
                      ? 'opacity-90'
                      : 'text-neutral-text-muted dark:text-dark-text-muted group-hover:text-primary dark:group-hover:text-secondary',
                  )}
                  aria-hidden="true"
                />
                <span className="truncate max-w-44">{tag.name}</span>
                {countDisplay > 0 && (
                  <span
                    className={cn(
                      'text-[10px] font-semibold tabular-nums',
                      isActive
                        ? 'opacity-85'
                        : 'text-neutral-text-muted dark:text-dark-text-muted',
                    )}
                  >
                    {countDisplay}
                  </span>
                )}
              </Link>
            )
          })}
        </div>
      )}
    </section>
  )
}
