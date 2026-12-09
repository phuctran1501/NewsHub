import { ArrowRight, Building2, FolderOpen, Loader2, Search, User } from 'lucide-react'
import { useEffect, useMemo, useState, type FormEvent, type KeyboardEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { UserAvatar } from '@/components/common/UserAvatar'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogTitle,
} from '@/components/ui/dialog'
import { Separator } from '@/components/ui/separator'
import { useCategories } from '@/features/categories/hooks/useCategories'
import { useDiscoverEntities } from '@/features/search/hooks/useDiscoverEntities'
import { useAuth } from '@/hooks/useAuth'
import {
  buildAuthorProfilePath,
  buildCategoryPath,
  buildCompanyProfilePath,
  buildSearchPath,
  ROUTES,
} from '@/routes/paths'
import { cn } from '@/utils/cn'
import { getCompanyMonogram } from '@/utils/company'

interface CommandSearchModalProps {
  isOpen: boolean
  onClose: () => void
}

interface NavigableItem {
  key: string
  to: string
}

const FALLBACK_CATEGORY_DESTINATIONS = [
  { label: 'Chuyên mục Thời sự', to: buildCategoryPath('thoi-su') },
  { label: 'Chuyên mục Kinh tế', to: buildCategoryPath('kinh-te') },
  { label: 'Chuyên mục Công nghệ', to: buildCategoryPath('cong-nghe') },
]

export function CommandSearchModal({ isOpen, onClose }: CommandSearchModalProps) {
  const navigate = useNavigate()
  const { isAuthenticated } = useAuth()
  const [query, setQuery] = useState('')
  const [debouncedQuery, setDebouncedQuery] = useState('')
  const [activeIndex, setActiveIndex] = useState(-1)
  const { data: categories } = useCategories()

  const cleanQuery = query.trim()

  useEffect(() => {
    if (!isOpen || cleanQuery.length < 2) return
    const timer = window.setTimeout(() => {
      setDebouncedQuery(cleanQuery)
    }, 240)
    return () => window.clearTimeout(timer)
  }, [isOpen, cleanQuery])

  const effectiveDiscoverQuery = cleanQuery.length >= 2 ? debouncedQuery : ''
  const isDiscoverActive = cleanQuery.length >= 2
  const { data: discoverData, isFetching: isDiscoverFetching } = useDiscoverEntities(
    effectiveDiscoverQuery,
    4,
    isOpen && effectiveDiscoverQuery.length >= 2,
  )

  const searchLabel = isAuthenticated ? 'Tìm kiếm thông minh' : 'Tìm kiếm bài viết'
  const searchRoute = isAuthenticated ? ROUTES.SEARCH : buildSearchPath(undefined, 'keyword')
  const articleSearchTarget = buildSearchPath(
    cleanQuery,
    isAuthenticated ? 'ai' : 'keyword',
    'articles',
  )

  const categoryDestinations = useMemo(
    () =>
      categories && categories.length > 0
        ? categories.slice(0, 4).map((cat) => ({
            label: `Chuyên mục ${cat.name}`,
            to: buildCategoryPath(cat.slug),
          }))
        : FALLBACK_CATEGORY_DESTINATIONS,
    [categories],
  )

  const quickDestinations = useMemo(
    () => [
      { label: 'Trang chủ Thời Báo Số', to: ROUTES.HOME },
      { label: searchLabel, to: searchRoute },
      { label: 'Tìm kiếm Tác giả', to: buildSearchPath(undefined, 'keyword', 'authors') },
      { label: 'Tìm kiếm Tòa soạn', to: buildSearchPath(undefined, 'keyword', 'companies') },
      ...categoryDestinations,
    ],
    [categoryDestinations, searchLabel, searchRoute],
  )

  const matchedCategories = useMemo(
    () => (isDiscoverActive ? (discoverData?.categories ?? []) : []),
    [discoverData?.categories, isDiscoverActive],
  )
  const matchedAuthors = useMemo(
    () => (isDiscoverActive ? (discoverData?.authors ?? []) : []),
    [discoverData?.authors, isDiscoverActive],
  )
  const matchedCompanies = useMemo(
    () => (isDiscoverActive ? (discoverData?.companies ?? []) : []),
    [discoverData?.companies, isDiscoverActive],
  )

  const flatItems = useMemo<NavigableItem[]>(() => {
    if (!isDiscoverActive) {
      return quickDestinations.map((item) => ({ key: item.to, to: item.to }))
    }

    const items: NavigableItem[] = []
    for (const cat of matchedCategories) {
      items.push({ key: `cat-${cat.id}`, to: buildCategoryPath(cat.slug) })
    }
    for (const author of matchedAuthors) {
      items.push({ key: `auth-${author.id}`, to: buildAuthorProfilePath(author.id) })
    }
    for (const company of matchedCompanies) {
      items.push({ key: `comp-${company.id}`, to: buildCompanyProfilePath(company.code) })
    }
    items.push({ key: 'search-articles', to: articleSearchTarget })
    return items
  }, [
    articleSearchTarget,
    isDiscoverActive,
    matchedAuthors,
    matchedCategories,
    matchedCompanies,
    quickDestinations,
  ])

  const handleClose = () => {
    setQuery('')
    setDebouncedQuery('')
    setActiveIndex(-1)
    onClose()
  }

  const navigateToTarget = (target: string) => {
    handleClose()
    navigate(target)
  }

  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!cleanQuery) return
    if (activeIndex >= 0 && activeIndex < flatItems.length) {
      navigateToTarget(flatItems[activeIndex].to)
      return
    }
    navigateToTarget(articleSearchTarget)
  }

  const handleInputKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
    if (flatItems.length === 0) return

    if (event.key === 'ArrowDown') {
      event.preventDefault()
      setActiveIndex((prev) => (prev + 1) % flatItems.length)
    } else if (event.key === 'ArrowUp') {
      event.preventDefault()
      setActiveIndex((prev) => (prev <= 0 ? flatItems.length - 1 : prev - 1))
    }
  }

  const hasAnyEntityMatch =
    matchedCategories.length > 0 || matchedAuthors.length > 0 || matchedCompanies.length > 0

  let renderOffset = 0

  return (
    <Dialog open={isOpen} onOpenChange={(open) => !open && handleClose()}>
      <DialogContent hideCloseButton className="max-w-xl p-0 overflow-hidden">
        <DialogTitle className="sr-only">Tìm kiếm nhanh trên NewsHub</DialogTitle>
        <DialogDescription className="sr-only">
          Tìm kiếm bài viết, chuyên mục, tác giả và tòa soạn hoặc chuyển nhanh bằng bàn phím.
        </DialogDescription>

        <form onSubmit={handleSubmit} className="flex items-center gap-3 px-4 h-12">
          {isDiscoverActive && isDiscoverFetching ? (
            <Loader2
              size={16}
              strokeWidth={1.75}
              className="text-primary dark:text-secondary shrink-0 animate-spin"
              aria-hidden="true"
            />
          ) : (
            <Search
              size={16}
              strokeWidth={1.75}
              className="text-neutral-text-muted dark:text-dark-text-muted shrink-0"
              aria-hidden="true"
            />
          )}
          <input
            autoFocus
            type="search"
            value={query}
            onChange={(event) => {
              setQuery(event.target.value)
              setActiveIndex(-1)
            }}
            onKeyDown={handleInputKeyDown}
            placeholder="Tìm bài viết, chuyên mục, tác giả, tòa soạn..."
            className="w-full bg-transparent text-sm text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted dark:placeholder:text-dark-text-muted outline-none"
          />
          <kbd className="rounded border border-neutral-border dark:border-dark-border px-1.5 py-0.5 font-mono text-[10px] text-neutral-text-muted dark:text-dark-text-muted">
            ESC
          </kbd>
        </form>

        <Separator />

        <div className="max-h-[65vh] overflow-y-auto p-2 space-y-2">
          {!isDiscoverActive ? (
            <div className="space-y-0.5">
              <p className="px-2.5 py-1 text-[11px] font-semibold text-neutral-text-muted dark:text-dark-text-muted">
                Điều hướng nhanh
              </p>
              {quickDestinations.map((item, idx) => (
                <button
                  key={item.to}
                  type="button"
                  onMouseEnter={() => setActiveIndex(idx)}
                  onClick={() => navigateToTarget(item.to)}
                  className={cn(
                    'w-full flex items-center justify-between text-left px-2.5 py-2 rounded-[8px] text-xs font-medium transition-colors cursor-pointer',
                    activeIndex === idx
                      ? 'bg-sidebar-active dark:bg-dark-border text-primary dark:text-secondary'
                      : 'text-neutral-text-main dark:text-dark-text-main hover:bg-sidebar-active dark:hover:bg-dark-border hover:text-primary dark:hover:text-secondary',
                  )}
                >
                  <span>{item.label}</span>
                  <ArrowRight size={13} className="opacity-50 shrink-0" aria-hidden="true" />
                </button>
              ))}
            </div>
          ) : (
            <div className="space-y-2.5">
              {matchedCategories.length > 0 && (
                <div className="space-y-0.5">
                  <div className="flex items-center justify-between px-2.5 py-1">
                    <span className="inline-flex items-center gap-1.5 text-[11px] font-semibold text-neutral-text-muted dark:text-dark-text-muted">
                      <FolderOpen size={12} strokeWidth={1.75} aria-hidden="true" />
                      Chuyên mục
                    </span>
                    <button
                      type="button"
                      onClick={() => navigateToTarget(buildSearchPath(cleanQuery, 'keyword', 'categories'))}
                      className="text-[11px] font-semibold text-primary dark:text-secondary hover:underline cursor-pointer"
                    >
                      Xem tất cả
                    </button>
                  </div>
                  {matchedCategories.map((cat) => {
                    const idx = renderOffset++
                    return (
                      <button
                        key={cat.id}
                        type="button"
                        onMouseEnter={() => setActiveIndex(idx)}
                        onClick={() => navigateToTarget(buildCategoryPath(cat.slug))}
                        className={cn(
                          'w-full flex items-center justify-between gap-3 text-left px-2.5 py-2 rounded-[8px] transition-colors cursor-pointer',
                          activeIndex === idx
                            ? 'bg-sidebar-active dark:bg-dark-border text-primary dark:text-secondary'
                            : 'text-neutral-text-main dark:text-dark-text-main hover:bg-sidebar-active dark:hover:bg-dark-border',
                        )}
                      >
                        <div className="min-w-0">
                          <p className="text-xs font-semibold truncate">{cat.name}</p>
                          {cat.description && (
                            <p className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted truncate">
                              {cat.description}
                            </p>
                          )}
                        </div>
                        <ArrowRight size={13} className="opacity-50 shrink-0" aria-hidden="true" />
                      </button>
                    )
                  })}
                </div>
              )}

              {matchedAuthors.length > 0 && (
                <div className="space-y-0.5">
                  <div className="flex items-center justify-between px-2.5 py-1">
                    <span className="inline-flex items-center gap-1.5 text-[11px] font-semibold text-neutral-text-muted dark:text-dark-text-muted">
                      <User size={12} strokeWidth={1.75} aria-hidden="true" />
                      Tác giả
                    </span>
                    <button
                      type="button"
                      onClick={() => navigateToTarget(buildSearchPath(cleanQuery, 'keyword', 'authors'))}
                      className="text-[11px] font-semibold text-primary dark:text-secondary hover:underline cursor-pointer"
                    >
                      Xem tất cả
                    </button>
                  </div>
                  {matchedAuthors.map((author) => {
                    const idx = renderOffset++
                    return (
                      <button
                        key={author.id}
                        type="button"
                        onMouseEnter={() => setActiveIndex(idx)}
                        onClick={() => navigateToTarget(buildAuthorProfilePath(author.id))}
                        className={cn(
                          'w-full flex items-center justify-between gap-3 text-left px-2.5 py-2 rounded-[8px] transition-colors cursor-pointer',
                          activeIndex === idx
                            ? 'bg-sidebar-active dark:bg-dark-border text-primary dark:text-secondary'
                            : 'text-neutral-text-main dark:text-dark-text-main hover:bg-sidebar-active dark:hover:bg-dark-border',
                        )}
                      >
                        <div className="flex items-center gap-2.5 min-w-0">
                          <UserAvatar
                            fullName={author.fullName}
                            avatarUrl={author.avatarUrl}
                            size="sm"
                            className="h-7 w-7"
                          />
                          <div className="min-w-0">
                            <p className="text-xs font-semibold truncate">{author.fullName}</p>
                            {author.bio && (
                              <p className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted truncate">
                                {author.bio}
                              </p>
                            )}
                          </div>
                        </div>
                        <span className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted shrink-0 tabular-nums">
                          {author.publishedArticleCount} bài
                        </span>
                      </button>
                    )
                  })}
                </div>
              )}

              {matchedCompanies.length > 0 && (
                <div className="space-y-0.5">
                  <div className="flex items-center justify-between px-2.5 py-1">
                    <span className="inline-flex items-center gap-1.5 text-[11px] font-semibold text-neutral-text-muted dark:text-dark-text-muted">
                      <Building2 size={12} strokeWidth={1.75} aria-hidden="true" />
                      Tòa soạn
                    </span>
                    <button
                      type="button"
                      onClick={() => navigateToTarget(buildSearchPath(cleanQuery, 'keyword', 'companies'))}
                      className="text-[11px] font-semibold text-primary dark:text-secondary hover:underline cursor-pointer"
                    >
                      Xem tất cả
                    </button>
                  </div>
                  {matchedCompanies.map((company) => {
                    const idx = renderOffset++
                    return (
                      <button
                        key={company.id}
                        type="button"
                        onMouseEnter={() => setActiveIndex(idx)}
                        onClick={() => navigateToTarget(buildCompanyProfilePath(company.code))}
                        className={cn(
                          'w-full flex items-center justify-between gap-3 text-left px-2.5 py-2 rounded-[8px] transition-colors cursor-pointer',
                          activeIndex === idx
                            ? 'bg-sidebar-active dark:bg-dark-border text-primary dark:text-secondary'
                            : 'text-neutral-text-main dark:text-dark-text-main hover:bg-sidebar-active dark:hover:bg-dark-border',
                        )}
                      >
                        <div className="flex items-center gap-2.5 min-w-0">
                          {company.avatarUrl ? (
                            <img
                              src={company.avatarUrl}
                              alt={company.name}
                              className="h-7 w-7 shrink-0 rounded-[7px] border border-neutral-border dark:border-dark-border object-cover"
                            />
                          ) : (
                            <span
                              aria-hidden="true"
                              className="flex h-7 w-7 shrink-0 items-center justify-center rounded-[7px] border border-neutral-border dark:border-dark-border bg-secondary-light dark:bg-secondary/15 text-[10px] font-bold text-primary dark:text-secondary"
                            >
                              {getCompanyMonogram(company.name)}
                            </span>
                          )}
                          <div className="min-w-0">
                            <p className="text-xs font-semibold truncate">{company.name}</p>
                            <p className="font-mono text-[10px] text-neutral-text-muted dark:text-dark-text-muted">
                              ID: {company.code}
                            </p>
                          </div>
                        </div>
                        <span className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted shrink-0 tabular-nums">
                          {company.publishedArticleCount} bài
                        </span>
                      </button>
                    )
                  })}
                </div>
              )}

              {!isDiscoverFetching && !hasAnyEntityMatch && effectiveDiscoverQuery.length >= 2 && (
                <p className="px-2.5 py-1.5 text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                  Chưa có chuyên mục, tác giả hoặc tòa soạn khớp trực tiếp. Nhấn Enter để tìm trong kho bài viết.
                </p>
              )}

              <div className="border-t border-neutral-border dark:border-dark-border pt-1.5">
                {(() => {
                  const actionIdx = renderOffset++
                  return (
                    <button
                      type="button"
                      onMouseEnter={() => setActiveIndex(actionIdx)}
                      onClick={() => navigateToTarget(articleSearchTarget)}
                      className={cn(
                        'w-full flex items-center justify-between gap-2 text-left px-2.5 py-2.5 rounded-[8px] text-xs font-semibold transition-colors cursor-pointer',
                        activeIndex === actionIdx
                          ? 'bg-primary text-white dark:bg-secondary dark:text-dark-bg'
                          : 'text-primary dark:text-secondary hover:bg-sidebar-active dark:hover:bg-dark-border',
                      )}
                    >
                      <span className="inline-flex items-center gap-2 truncate">
                        <Search size={14} strokeWidth={1.75} className="shrink-0" aria-hidden="true" />
                        <span className="truncate">
                          Tìm tất cả bài viết về &ldquo;{cleanQuery}&rdquo;
                        </span>
                      </span>
                      <kbd
                        className={cn(
                          'rounded border px-1.5 py-0.5 font-mono text-[10px] shrink-0',
                          activeIndex === actionIdx
                            ? 'border-current/30 text-current'
                            : 'border-neutral-border dark:border-dark-border text-neutral-text-muted dark:text-dark-text-muted',
                        )}
                      >
                        Enter
                      </kbd>
                    </button>
                  )
                })()}
              </div>
            </div>
          )}
        </div>
      </DialogContent>
    </Dialog>
  )
}
