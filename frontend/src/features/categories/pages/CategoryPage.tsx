import { Search, X } from 'lucide-react'
import { useEffect, useMemo, useRef, useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { Badge } from '@/components/common/Badge'
import { EmptyState } from '@/components/common/EmptyState'
import { Pagination } from '@/components/common/Pagination'
import { ArticleCardSkeleton, Skeleton } from '@/components/common/Skeleton'
import { SelectDropdown } from '@/components/ui/select'
import { ArticleCard } from '@/features/articles/components/ArticleCard'
import { usePublishedArticles } from '@/features/articles/hooks/usePublishedArticles'
import { buildCategoryPath, ROUTES } from '@/routes/paths'
import { AppClientError } from '@/types/api'
import type { ArticleSortBy } from '@/types/article'
import { cn } from '@/utils/cn'
import { CATEGORY_GROUPS, normalizeVietnameseText } from '../constants/categoryGroups'
import { useCategories, useCategoryBySlug } from '../hooks/useCategories'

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

export function CategoryPage() {
  const { slug } = useParams<{ slug: string }>()
  const navigate = useNavigate()
  const [searchParams, setSearchParams] = useSearchParams()

  const sortBy = parseSortBy(searchParams.get('sortBy'))
  const pageNumber = parsePageNumber(searchParams.get('page'))

  const [selectedGroupKey, setSelectedGroupKey] = useState<string>('all')
  const [categorySearch, setCategorySearch] = useState('')
  const [isSearchDropdownOpen, setIsSearchDropdownOpen] = useState(false)
  const searchBoxRef = useRef<HTMLDivElement>(null)

  const { data: categories = [] } = useCategories()
  const {
    data: categoryDetail,
    isLoading: isLoadingCategory,
    isError: isCategoryError,
    error: categoryError,
  } = useCategoryBySlug(slug)

  const matchedFromList = categories.find((c) => c.slug === slug)
  const displayCategory = categoryDetail ?? matchedFromList

  const {
    data: articlesResponse,
    isLoading: isLoadingArticles,
    isFetching: isFetchingArticles,
    isError: isArticlesError,
    refetch: refetchArticles,
  } = usePublishedArticles(
    {
      categorySlug: slug,
      pageNumber,
      pageSize: PAGE_SIZE,
      sortBy,
    },
    { enabled: Boolean(displayCategory) && !isCategoryError },
  )

  const articles = articlesResponse?.data ?? []
  const meta = articlesResponse?.meta
  const totalArticleCount = meta?.totalCount ?? matchedFromList?.articleCount ?? 0

  const groupFilterOptions = useMemo(
    () => [
      { value: 'all', label: `Tất cả nhóm (${categories.length})` },
      ...CATEGORY_GROUPS.map((group) => ({ value: group.key, label: group.title })),
    ],
    [categories.length],
  )

  const categoriesInSelectedGroup = useMemo(() => {
    if (selectedGroupKey === 'all') return categories
    const groupDef = CATEGORY_GROUPS.find((g) => g.key === selectedGroupKey)
    if (!groupDef) return categories
    const slugSet = new Set(groupDef.slugs)
    return categories.filter((c) => slugSet.has(c.slug.toLowerCase()))
  }, [categories, selectedGroupKey])

  const categorySelectOptions = useMemo(
    () => [
      { value: '__home__', label: 'Tất cả bài viết (Trang chủ)' },
      ...categoriesInSelectedGroup.map((cat) => ({
        value: cat.slug,
        label: cat.name,
      })),
    ],
    [categoriesInSelectedGroup],
  )

  const searchResults = useMemo(() => {
    const clean = normalizeVietnameseText(categorySearch)
    const pool = categoriesInSelectedGroup
    if (!clean) return pool.slice(0, 8)
    return pool.filter((cat) => {
      const normalizedName = normalizeVietnameseText(cat.name)
      const normalizedSlug = cat.slug.toLowerCase()
      return normalizedName.includes(clean) || normalizedSlug.includes(clean)
    })
  }, [categoriesInSelectedGroup, categorySearch])

  useEffect(() => {
    if (!isSearchDropdownOpen) return
    function handleOutsideClick(event: MouseEvent) {
      if (searchBoxRef.current && !searchBoxRef.current.contains(event.target as Node)) {
        setIsSearchDropdownOpen(false)
      }
    }
    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape') {
        setIsSearchDropdownOpen(false)
      }
    }
    document.addEventListener('mousedown', handleOutsideClick)
    window.addEventListener('keydown', handleKeyDown)
    return () => {
      document.removeEventListener('mousedown', handleOutsideClick)
      window.removeEventListener('keydown', handleKeyDown)
    }
  }, [isSearchDropdownOpen])

  function updateQueryParams(next: { page?: number; sortBy?: ArticleSortBy }) {
    const nextParams = new URLSearchParams(searchParams)
    if (next.sortBy) {
      if (next.sortBy === 'latest') {
        nextParams.delete('sortBy')
      } else {
        nextParams.set('sortBy', next.sortBy)
      }
      nextParams.delete('page')
    }
    if (next.page !== undefined) {
      if (next.page <= 1) {
        nextParams.delete('page')
      } else {
        nextParams.set('page', String(next.page))
      }
    }
    setSearchParams(nextParams)
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }

  function handleSelectCategory(nextSlug: string) {
    setIsSearchDropdownOpen(false)
    setCategorySearch('')
    if (nextSlug === '__home__') {
      navigate(ROUTES.HOME)
      return
    }
    navigate(buildCategoryPath(nextSlug))
  }

  const isNotFound =
    isCategoryError && categoryError instanceof AppClientError && categoryError.status === 404

  if (isNotFound) {
    return (
      <div className="mx-auto max-w-7xl px-6 py-12 lg:px-12">
        <EmptyState
          title="Không tìm thấy chuyên mục"
          description={`Chuyên mục "${slug ?? ''}" không tồn tại hoặc đã được thay đổi đường dẫn.`}
          actionLabel="Về trang chủ"
          onAction={() => navigate(ROUTES.HOME)}
        />
      </div>
    )
  }

  const activeCategoryValue = categoriesInSelectedGroup.some((c) => c.slug === slug)
    ? (slug ?? '__home__')
    : ''

  return (
    <div className="mx-auto max-w-7xl px-6 py-8 lg:px-12 lg:py-10 space-y-6">
      <section
        aria-labelledby="category-page-heading"
        className="rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-6 sm:p-8 space-y-3"
      >
        <nav
          aria-label="Đường dẫn"
          className="flex items-center gap-2 text-xs text-neutral-text-muted dark:text-dark-text-muted"
        >
          <Link
            to={ROUTES.HOME}
            className="hover:text-primary dark:hover:text-secondary transition-colors"
          >
            Trang chủ
          </Link>
          <span aria-hidden="true">/</span>
          <span className="font-semibold text-neutral-text-main dark:text-dark-text-main">
            {displayCategory?.name ?? slug}
          </span>
        </nav>

        {isLoadingCategory && !displayCategory ? (
          <div className="space-y-2.5">
            <Skeleton className="h-8 w-56" />
            <Skeleton className="h-4 w-full max-w-xl" />
          </div>
        ) : (
          <>
            <div className="flex flex-wrap items-center justify-between gap-3">
              <h1
                id="category-page-heading"
                className="text-2xl sm:text-3xl font-extrabold tracking-tight text-neutral-text-main dark:text-dark-text-main"
              >
                {displayCategory?.name ?? slug}
              </h1>
              <Badge variant="category" className="tabular-nums">
                {totalArticleCount} bài viết đã xuất bản
              </Badge>
            </div>

            {displayCategory?.description && (
              <p className="text-sm leading-relaxed text-neutral-text-muted dark:text-dark-text-muted max-w-2xl">
                {displayCategory.description}
              </p>
            )}
          </>
        )}
      </section>

      {/* Compact Category Filter & Search Toolbar */}
      <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-3 rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-3">
        <div className="flex flex-col sm:flex-row sm:items-center gap-2.5 flex-1 min-w-0">
          <SelectDropdown
            ariaLabel="Lọc theo nhóm chủ đề"
            value={selectedGroupKey}
            onValueChange={setSelectedGroupKey}
            options={groupFilterOptions}
            className="w-full sm:w-48 shrink-0"
          />

          <SelectDropdown
            ariaLabel="Chọn chuyên mục"
            value={activeCategoryValue}
            onValueChange={handleSelectCategory}
            options={categorySelectOptions}
            placeholder={displayCategory?.name ?? 'Chọn chuyên mục'}
            className="w-full sm:w-52 shrink-0"
          />

          <div ref={searchBoxRef} className="relative flex-1 min-w-44">
            <Search
              size={14}
              strokeWidth={1.75}
              className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-neutral-text-muted dark:text-dark-text-muted"
            />
            <input
              type="text"
              value={categorySearch}
              onFocus={() => setIsSearchDropdownOpen(true)}
              onChange={(event) => {
                setCategorySearch(event.target.value)
                setIsSearchDropdownOpen(true)
              }}
              placeholder="Tìm nhanh chuyên mục (VD: Chứng khoán, Bóng đá...)"
              aria-label="Tìm nhanh chuyên mục"
              className="h-9 w-full rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-bg/60 dark:bg-dark-bg pl-8 pr-8 text-xs text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted dark:placeholder:text-dark-text-muted focus:outline-none focus:border-primary dark:focus:border-secondary"
            />
            {categorySearch && (
              <button
                type="button"
                aria-label="Xóa từ khóa tìm chuyên mục"
                onClick={() => setCategorySearch('')}
                className="absolute right-2.5 top-1/2 -translate-y-1/2 text-neutral-text-muted hover:text-neutral-text-main dark:text-dark-text-muted dark:hover:text-dark-text-main cursor-pointer"
              >
                <X size={13} strokeWidth={1.75} />
              </button>
            )}

            {isSearchDropdownOpen && (
              <div className="absolute left-0 right-0 top-full mt-1.5 z-40 max-h-64 overflow-y-auto rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-1 shadow-[0_8px_24px_rgba(15,23,42,0.08)]">
                {searchResults.length === 0 ? (
                  <p className="px-3 py-2.5 text-xs text-neutral-text-muted dark:text-dark-text-muted">
                    Không tìm thấy chuyên mục phù hợp.
                  </p>
                ) : (
                  searchResults.map((cat) => {
                    const isCurrent = cat.slug === slug
                    return (
                      <button
                        key={cat.id}
                        type="button"
                        onClick={() => handleSelectCategory(cat.slug)}
                        className={cn(
                          'w-full flex items-center justify-between gap-2 rounded-lg px-2.5 py-2 text-left text-xs transition-colors cursor-pointer',
                          isCurrent
                            ? 'bg-sidebar-active dark:bg-dark-border font-semibold text-primary dark:text-secondary'
                            : 'font-medium text-neutral-text-main dark:text-dark-text-main hover:bg-neutral-bg dark:hover:bg-dark-border/60',
                        )}
                      >
                        <span className="truncate">{cat.name}</span>
                        <span className="text-[11px] tabular-nums text-neutral-text-muted dark:text-dark-text-muted shrink-0">
                          {cat.articleCount} bài
                        </span>
                      </button>
                    )
                  })
                )}
              </div>
            )}
          </div>
        </div>

        <div
          role="group"
          aria-label="Sắp xếp bài viết"
          className="inline-flex shrink-0 rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-bg/60 dark:bg-dark-bg p-1 gap-1 self-start lg:self-auto"
        >
          {SORT_OPTIONS.map((option) => {
            const isActive = sortBy === option.value
            return (
              <button
                key={option.value}
                type="button"
                onClick={() => updateQueryParams({ sortBy: option.value })}
                className={cn(
                  'rounded-[7px] px-3 py-1.5 text-xs font-semibold transition-colors cursor-pointer',
                  isActive
                    ? 'bg-primary text-white dark:bg-secondary dark:text-dark-bg'
                    : 'text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main',
                )}
              >
                {option.label}
              </button>
            )
          })}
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
          title="Không thể tải bài viết của chuyên mục"
          description="Kết nối máy chủ đang bị gián đoạn. Vui lòng thử tải lại."
          actionLabel="Thử lại"
          onAction={() => void refetchArticles()}
        />
      ) : articles.length === 0 ? (
        <EmptyState
          title="Chuyên mục chưa có bài viết nào"
          description="Hiện chưa có bài viết đã xuất bản trong chuyên mục này. Bạn có thể chọn chuyên mục khác hoặc quay lại trang chủ."
          actionLabel="Về trang chủ"
          onAction={() => navigate(ROUTES.HOME)}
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
              onPageChange={(nextPage) => updateQueryParams({ page: nextPage })}
            />
          )}
        </div>
      )}
    </div>
  )
}
