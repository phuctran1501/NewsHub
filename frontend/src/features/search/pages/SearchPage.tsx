import { ArrowRight, Building2, FileText, FolderOpen, Search, User } from 'lucide-react'
import { useMemo, useState, type FormEvent } from 'react'
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router-dom'
import { Badge } from '@/components/common/Badge'
import { Button } from '@/components/common/Button'
import { EmptyState } from '@/components/common/EmptyState'
import { Loading } from '@/components/common/Loading'
import { Pagination } from '@/components/common/Pagination'
import { ArticleCardSkeleton, Skeleton } from '@/components/common/Skeleton'
import { UserAvatar } from '@/components/common/UserAvatar'
import { ArticleCard } from '@/features/articles/components/ArticleCard'
import { usePublicAuthors } from '@/features/authors'
import { useCategories } from '@/features/categories/hooks/useCategories'
import {
  useFollowedCompanyIds,
  usePublicCompanies,
  useToggleFollowCompany,
} from '@/features/companies'
import { useAuth } from '@/hooks/useAuth'
import {
  buildAuthorProfilePath,
  buildCategoryPath,
  buildCompanyProfilePath,
  ROUTES,
} from '@/routes/paths'
import { AppClientError } from '@/types/api'
import type { SearchMode, SearchTab } from '@/types/search'
import { cn } from '@/utils/cn'
import { getCompanyMonogram } from '@/utils/company'
import { normalizeVietnameseText } from '@/utils/text'
import { SemanticResultCard } from '../components/SemanticResultCard'
import { useAiSemanticSearch, useKeywordSearch } from '../hooks/useArticleSearch'
import { useDiscoverEntities } from '../hooks/useDiscoverEntities'

const SUGGESTED_QUERIES = [
  'Tác động của trí tuệ nhân tạo đến báo chí hiện đại',
  'Xu hướng kinh tế số và đầu tư bán dẫn tại Việt Nam',
  'Chuyển đổi mô hình tòa soạn số đa đơn vị',
]

const ENTITY_PAGE_SIZE = 9
const AUTHOR_PAGE_SIZE = 12

function parseTab(raw: string | null): SearchTab {
  if (raw === 'categories' || raw === 'authors' || raw === 'companies') return raw
  return 'articles'
}

function parseMode(raw: string | null): SearchMode {
  return raw === 'keyword' ? 'keyword' : 'ai'
}

function parsePage(raw: string | null): number {
  const parsed = Number.parseInt(raw ?? '1', 10)
  return Number.isFinite(parsed) && parsed > 0 ? parsed : 1
}

export function SearchPage() {
  const { isAuthenticated, isInitializing } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [searchParams, setSearchParams] = useSearchParams()

  const activeQuery = (searchParams.get('q') ?? '').trim()
  const activeTab = parseTab(searchParams.get('tab'))
  const requestedMode = parseMode(searchParams.get('mode'))
  const mode: SearchMode = isAuthenticated ? requestedMode : 'keyword'
  const pageNumber = parsePage(searchParams.get('page'))

  const [inputValue, setInputValue] = useState(activeQuery)
  const [prevActiveQuery, setPrevActiveQuery] = useState(activeQuery)

  if (activeQuery !== prevActiveQuery) {
    setPrevActiveQuery(activeQuery)
    setInputValue(activeQuery)
  }

  const aiSearch = useAiSemanticSearch(
    activeQuery,
    10,
    !isInitializing && activeTab === 'articles' && isAuthenticated && mode === 'ai',
  )
  const keywordSearch = useKeywordSearch(
    {
      query: activeQuery,
      pageNumber,
      pageSize: ENTITY_PAGE_SIZE,
      sortBy: 'latest',
    },
    !isInitializing && activeTab === 'articles' && mode === 'keyword',
  )

  const discoverEntities = useDiscoverEntities(
    activeQuery,
    4,
    activeTab === 'articles' && activeQuery.length >= 2,
  )

  const categoriesQuery = useCategories()

  const authorsQuery = usePublicAuthors(
    {
      searchTerm: activeQuery || undefined,
      pageNumber,
      pageSize: AUTHOR_PAGE_SIZE,
    },
    activeTab === 'authors',
  )

  const companiesQuery = usePublicCompanies(
    {
      searchTerm: activeQuery || undefined,
      pageNumber,
      pageSize: ENTITY_PAGE_SIZE,
    },
    activeTab === 'companies',
  )
  const { followedIds } = useFollowedCompanyIds()
  const toggleFollow = useToggleFollowCompany()

  const filteredCategories = useMemo(() => {
    const all = categoriesQuery.data ?? []
    if (!activeQuery) return all
    const needle = normalizeVietnameseText(activeQuery)
    return all.filter((cat) => {
      const nameNorm = normalizeVietnameseText(cat.name)
      const descNorm = cat.description ? normalizeVietnameseText(cat.description) : ''
      const slugNorm = cat.slug.toLowerCase()
      return (
        nameNorm.includes(needle) ||
        descNorm.includes(needle) ||
        slugNorm.includes(needle.replace(/\s+/g, '-'))
      )
    })
  }, [activeQuery, categoriesQuery.data])

  function navigateSearch(next: {
    q?: string
    tab?: SearchTab
    mode?: SearchMode
    page?: number
  }) {
    const nextParams = new URLSearchParams()
    const finalQ = (next.q ?? activeQuery).trim()
    const finalTab = next.tab ?? activeTab
    const finalMode = next.mode ?? mode
    const finalPage = next.page ?? 1

    if (finalQ) nextParams.set('q', finalQ)
    if (finalTab !== 'articles') nextParams.set('tab', finalTab)
    if (finalTab === 'articles' && finalMode === 'keyword') nextParams.set('mode', 'keyword')
    if (
      finalPage > 1 &&
      ((finalTab === 'articles' && finalMode === 'keyword') ||
        finalTab === 'authors' ||
        finalTab === 'companies')
    ) {
      nextParams.set('page', String(finalPage))
    }

    setSearchParams(nextParams)
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const clean = inputValue.trim()
    if (activeTab === 'articles' && !clean) return
    navigateSearch({ q: clean, page: 1 })
  }

  function handleFollowCompany(companyId: string, companyName: string, isCurrentlyFollowing: boolean) {
    if (!isAuthenticated) {
      const redirect = encodeURIComponent(`${location.pathname}${location.search}`)
      navigate(`${ROUTES.AUTH.LOGIN}?redirect=${redirect}`)
      return
    }
    toggleFollow.mutate({
      companyId,
      companyName,
      isCurrentlyFollowing,
    })
  }

  const isAiRateLimited =
    aiSearch.isError && aiSearch.error instanceof AppClientError && aiSearch.error.status === 429

  const searchPlaceholder =
    activeTab === 'categories'
      ? 'Lọc chuyên mục theo tên hoặc lĩnh vực (VD: Kinh tế, Năng lượng)...'
      : activeTab === 'authors'
        ? 'Tìm tác giả, phóng viên theo họ tên...'
        : activeTab === 'companies'
          ? 'Tìm tòa soạn theo tên hoặc mã 8 số...'
          : mode === 'ai'
            ? 'Đặt câu hỏi ngôn ngữ tự nhiên (VD: Ảnh hưởng của AI đến thị trường lao động)...'
            : 'Nhập từ khóa có trong tiêu đề bài viết...'

  const relatedDiscover = discoverEntities.data
  const hasRelatedEntities =
    Boolean(relatedDiscover) &&
    ((relatedDiscover?.categories.length ?? 0) > 0 ||
      (relatedDiscover?.authors.length ?? 0) > 0 ||
      (relatedDiscover?.companies.length ?? 0) > 0)

  const entityTabs: ReadonlyArray<{
    id: SearchTab
    label: string
    icon: typeof FileText
    badgeCount?: number
  }> = [
    { id: 'articles', label: 'Bài viết', icon: FileText },
    {
      id: 'categories',
      label: 'Chuyên mục',
      icon: FolderOpen,
      badgeCount: categoriesQuery.data ? filteredCategories.length : undefined,
    },
    {
      id: 'authors',
      label: 'Tác giả',
      icon: User,
      badgeCount: activeTab === 'authors' ? authorsQuery.data?.meta.totalCount : undefined,
    },
    {
      id: 'companies',
      label: 'Tòa soạn',
      icon: Building2,
      badgeCount: activeTab === 'companies' ? companiesQuery.data?.meta.totalCount : undefined,
    },
  ]

  return (
    <div className="mx-auto max-w-7xl px-6 py-8 lg:px-12 lg:py-10 space-y-8">
      <section
        aria-labelledby="search-page-heading"
        className="rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-6 sm:p-8 space-y-5"
      >
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
          <h1
            id="search-page-heading"
            className="text-2xl font-extrabold tracking-tight text-neutral-text-main dark:text-dark-text-main"
          >
            Tìm kiếm trên NewsHub
          </h1>

          {activeTab === 'articles' && isAuthenticated && (
            <div
              role="tablist"
              aria-label="Chế độ tìm kiếm bài viết"
              className="inline-flex rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg p-1 gap-1 self-start sm:self-auto"
            >
              <button
                type="button"
                role="tab"
                aria-selected={mode === 'ai'}
                onClick={() => navigateSearch({ mode: 'ai', page: 1 })}
                className={cn(
                  'rounded-[7px] px-3.5 py-1.5 text-xs font-semibold transition-colors cursor-pointer',
                  mode === 'ai'
                    ? 'bg-primary text-white dark:bg-secondary dark:text-dark-bg'
                    : 'text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main',
                )}
              >
                Tìm kiếm thông minh
              </button>
              <button
                type="button"
                role="tab"
                aria-selected={mode === 'keyword'}
                onClick={() => navigateSearch({ mode: 'keyword', page: 1 })}
                className={cn(
                  'rounded-[7px] px-3.5 py-1.5 text-xs font-semibold transition-colors cursor-pointer',
                  mode === 'keyword'
                    ? 'bg-primary text-white dark:bg-secondary dark:text-dark-bg'
                    : 'text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main',
                )}
              >
                Từ khóa tiêu đề
              </button>
            </div>
          )}
        </div>

        {/* Entity Scope Tabs */}
        <div
          role="tablist"
          aria-label="Phạm vi tìm kiếm"
          className="flex flex-wrap items-center gap-2 border-b border-neutral-border dark:border-dark-border pb-4"
        >
          {entityTabs.map((tab) => {
            const Icon = tab.icon
            const isSelected = activeTab === tab.id
            return (
              <button
                key={tab.id}
                type="button"
                role="tab"
                aria-selected={isSelected}
                onClick={() => navigateSearch({ tab: tab.id, q: inputValue.trim(), page: 1 })}
                className={cn(
                  'inline-flex items-center gap-2 rounded-[10px] border px-3.5 py-2 text-xs font-semibold transition-colors cursor-pointer',
                  isSelected
                    ? 'border-primary bg-primary text-white dark:border-secondary dark:bg-secondary dark:text-dark-bg'
                    : 'border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg text-neutral-text-main dark:text-dark-text-main hover:border-primary dark:hover:border-secondary',
                )}
              >
                <Icon size={14} strokeWidth={1.75} aria-hidden="true" />
                <span>{tab.label}</span>
                {typeof tab.badgeCount === 'number' && (
                  <span
                    className={cn(
                      'rounded-full px-1.5 py-0.5 text-[10px] tabular-nums',
                      isSelected
                        ? 'bg-white/20 text-white dark:bg-dark-bg/20 dark:text-dark-bg'
                        : 'bg-neutral-surface dark:bg-dark-surface text-neutral-text-muted dark:text-dark-text-muted',
                    )}
                  >
                    {tab.badgeCount}
                  </span>
                )}
              </button>
            )
          })}
        </div>

        <form onSubmit={handleSubmit} className="space-y-3">
          <div className="flex items-center gap-2.5 rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg p-1.5 pl-4 focus-within:border-primary dark:focus-within:border-secondary transition-colors duration-150">
            <Search
              size={16}
              strokeWidth={1.75}
              className="shrink-0 text-neutral-text-muted dark:text-dark-text-muted"
              aria-hidden="true"
            />
            <input
              type="search"
              value={inputValue}
              onChange={(event) => setInputValue(event.target.value)}
              maxLength={activeTab === 'articles' && mode === 'ai' ? 200 : 100}
              placeholder={searchPlaceholder}
              aria-label="Nội dung tìm kiếm trên NewsHub"
              className="w-full bg-transparent py-2 text-sm text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted dark:placeholder:text-dark-text-muted outline-none"
            />
            <Button type="submit" variant="primary" size="sm" className="h-9 px-4 shrink-0">
              Tìm kiếm
            </Button>
          </div>

          <div className="flex flex-wrap items-center justify-between gap-2 text-xs text-neutral-text-muted dark:text-dark-text-muted">
            <div className="flex flex-wrap items-center gap-2">
              {activeTab === 'articles' ? (
                <>
                  <Badge variant="category">
                    {mode === 'ai' ? 'Tìm kiếm thông minh' : 'Tìm kiếm từ khóa'}
                  </Badge>
                  {activeQuery && mode === 'ai' && aiSearch.data && (
                    <span>
                      Tìm thấy{' '}
                      <strong className="text-neutral-text-main dark:text-dark-text-main tabular-nums">
                        {aiSearch.data.length}
                      </strong>{' '}
                      bài viết tương đồng cho &ldquo;{activeQuery}&rdquo;
                    </span>
                  )}
                  {activeQuery && mode === 'keyword' && keywordSearch.data && (
                    <span>
                      Tìm thấy{' '}
                      <strong className="text-neutral-text-main dark:text-dark-text-main tabular-nums">
                        {keywordSearch.data.meta.totalCount}
                      </strong>{' '}
                      kết quả cho &ldquo;{activeQuery}&rdquo;
                    </span>
                  )}
                </>
              ) : activeTab === 'categories' ? (
                <span>
                  Hiển thị{' '}
                  <strong className="text-neutral-text-main dark:text-dark-text-main tabular-nums">
                    {filteredCategories.length}
                  </strong>{' '}
                  chuyên mục{activeQuery ? ` khớp "${activeQuery}"` : ' trong hệ thống'}
                </span>
              ) : activeTab === 'authors' && authorsQuery.data ? (
                <span>
                  Tìm thấy{' '}
                  <strong className="text-neutral-text-main dark:text-dark-text-main tabular-nums">
                    {authorsQuery.data.meta.totalCount}
                  </strong>{' '}
                  tác giả{activeQuery ? ` cho "${activeQuery}"` : ''}
                </span>
              ) : activeTab === 'companies' && companiesQuery.data ? (
                <span>
                  Tìm thấy{' '}
                  <strong className="text-neutral-text-main dark:text-dark-text-main tabular-nums">
                    {companiesQuery.data.meta.totalCount}
                  </strong>{' '}
                  tòa soạn{activeQuery ? ` cho "${activeQuery}"` : ''}
                </span>
              ) : null}
            </div>

            {activeTab === 'articles' && mode === 'ai' && <span>Tối đa 200 ký tự</span>}
          </div>
        </form>
      </section>

      {/* TAB 1: ARTICLES */}
      {activeTab === 'articles' && (
        <>
          {activeQuery && hasRelatedEntities && relatedDiscover && (
            <section
              aria-label="Chuyên mục, tác giả và tòa soạn liên quan"
              className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-4 space-y-3"
            >
              <p className="text-xs font-semibold text-neutral-text-muted dark:text-dark-text-muted">
                Chuyên mục, tác giả &amp; tòa soạn khớp với &ldquo;{activeQuery}&rdquo;:
              </p>
              <div className="flex flex-wrap gap-2">
                {relatedDiscover.categories.map((cat) => (
                  <Link
                    key={cat.id}
                    to={buildCategoryPath(cat.slug)}
                    className="inline-flex items-center gap-1.5 rounded-full border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-3 py-1.5 text-xs font-medium text-neutral-text-main dark:text-dark-text-main hover:border-primary dark:hover:border-secondary hover:text-primary dark:hover:text-secondary transition-colors"
                  >
                    <FolderOpen size={13} strokeWidth={1.75} aria-hidden="true" />
                    <span>{cat.name}</span>
                  </Link>
                ))}
                {relatedDiscover.authors.map((author) => (
                  <Link
                    key={author.id}
                    to={buildAuthorProfilePath(author.id)}
                    className="inline-flex items-center gap-1.5 rounded-full border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-3 py-1.5 text-xs font-medium text-neutral-text-main dark:text-dark-text-main hover:border-primary dark:hover:border-secondary hover:text-primary dark:hover:text-secondary transition-colors"
                  >
                    <User size={13} strokeWidth={1.75} aria-hidden="true" />
                    <span>{author.fullName}</span>
                  </Link>
                ))}
                {relatedDiscover.companies.map((company) => (
                  <Link
                    key={company.id}
                    to={buildCompanyProfilePath(company.code)}
                    className="inline-flex items-center gap-1.5 rounded-full border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-3 py-1.5 text-xs font-medium text-neutral-text-main dark:text-dark-text-main hover:border-primary dark:hover:border-secondary hover:text-primary dark:hover:text-secondary transition-colors"
                  >
                    <Building2 size={13} strokeWidth={1.75} aria-hidden="true" />
                    <span>{company.name}</span>
                  </Link>
                ))}
              </div>
            </section>
          )}

          {isInitializing && activeQuery ? (
            <Loading mode="section" size="md" label="Đang tải kết quả tìm kiếm..." />
          ) : !activeQuery ? (
            isAuthenticated ? (
              <section className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-6 sm:p-8 space-y-4">
                <h2 className="text-base font-bold text-neutral-text-main dark:text-dark-text-main">
                  Gợi ý câu hỏi tìm kiếm thông minh
                </h2>
                <p className="text-sm text-neutral-text-muted dark:text-dark-text-muted">
                  Nhập một câu hỏi tự nhiên, chọn nhanh chủ đề bên dưới hoặc chuyển tab để tra cứu
                  Chuyên mục, Tác giả và Tòa soạn.
                </p>
                <div className="flex flex-wrap gap-2">
                  {SUGGESTED_QUERIES.map((sample) => (
                    <button
                      key={sample}
                      type="button"
                      onClick={() => {
                        setInputValue(sample)
                        navigateSearch({ q: sample, tab: 'articles', mode: 'ai', page: 1 })
                      }}
                      className="rounded-full border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-3.5 py-1.5 text-xs font-medium text-neutral-text-main dark:text-dark-text-main hover:border-primary dark:hover:border-secondary hover:text-primary dark:hover:text-secondary transition-colors cursor-pointer"
                    >
                      {sample}
                    </button>
                  ))}
                </div>
              </section>
            ) : (
              <EmptyState
                title="Nhập từ khóa để tìm kiếm bài viết"
                description="Nhập từ khóa có trong tiêu đề bài viết ở ô phía trên, hoặc chuyển sang tab Chuyên mục, Tác giả, Tòa soạn để duyệt trực tiếp."
              />
            )
          ) : mode === 'ai' ? (
            aiSearch.isLoading || aiSearch.isFetching ? (
              <Loading
                mode="section"
                size="md"
                label="Đang phân tích ngữ nghĩa với NewsHub AI..."
              />
            ) : isAiRateLimited ? (
              <EmptyState
                title="Bạn đang thao tác tìm kiếm thông minh quá nhanh"
                description="Hệ thống giới hạn 30 lượt tìm kiếm thông minh mỗi phút để đảm bảo hiệu năng. Bạn có thể chuyển sang tìm kiếm từ khóa ngay."
                actionLabel="Chuyển sang tìm theo từ khóa"
                onAction={() => navigateSearch({ mode: 'keyword', page: 1 })}
              />
            ) : aiSearch.isError ? (
              <EmptyState
                title="Không thể thực hiện tìm kiếm thông minh"
                description="Dịch vụ tìm kiếm thông minh tạm thời gián đoạn. Bạn có thể thử lại hoặc tìm bằng từ khóa tiêu đề."
                actionLabel="Chuyển sang tìm theo từ khóa"
                onAction={() => navigateSearch({ mode: 'keyword', page: 1 })}
              />
            ) : (aiSearch.data?.length ?? 0) === 0 ? (
              <EmptyState
                title="Chưa tìm thấy bài viết khớp ngữ nghĩa"
                description={`Không có bài viết nào đạt ngưỡng tương đồng cho "${activeQuery}". Hãy thử diễn đạt ngắn gọn hơn hoặc tìm theo từ khóa tiêu đề.`}
                actionLabel="Thử tìm theo từ khóa"
                onAction={() => navigateSearch({ mode: 'keyword', page: 1 })}
              />
            ) : (
              <div className="space-y-3">
                {(aiSearch.data ?? []).map((item) => (
                  <SemanticResultCard key={item.articleId} item={item} />
                ))}
              </div>
            )
          ) : keywordSearch.isLoading ? (
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
              {[0, 1, 2, 3, 4, 5].map((idx) => (
                <ArticleCardSkeleton key={idx} />
              ))}
            </div>
          ) : keywordSearch.isError ? (
            <EmptyState
              title="Không thể tải kết quả tìm kiếm"
              description="Kết nối máy chủ đang gặp sự cố. Vui lòng thử lại."
              actionLabel="Thử lại"
              onAction={() => void keywordSearch.refetch()}
            />
          ) : (keywordSearch.data?.data.length ?? 0) === 0 ? (
            <EmptyState
              title="Không có bài viết nào khớp từ khóa"
              description={
                isAuthenticated
                  ? `Không tìm thấy tiêu đề nào chứa "${activeQuery}". Hãy thử chuyển sang Tìm kiếm thông minh để mở rộng theo ý nghĩa câu hỏi.`
                  : `Không tìm thấy tiêu đề nào chứa "${activeQuery}". Hãy thử lại với từ khóa ngắn gọn hơn.`
              }
              actionLabel={isAuthenticated ? 'Thử Tìm kiếm thông minh' : undefined}
              onAction={isAuthenticated ? () => navigateSearch({ mode: 'ai', page: 1 }) : undefined}
            />
          ) : (
            <div className="space-y-6">
              <div
                className={cn(
                  'grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6 transition-opacity duration-150',
                  keywordSearch.isFetching && 'opacity-70',
                )}
              >
                {(keywordSearch.data?.data ?? []).map((article) => (
                  <ArticleCard key={article.id} article={article} />
                ))}
              </div>

              {keywordSearch.data?.meta && (
                <Pagination
                  pageNumber={keywordSearch.data.meta.pageNumber}
                  pageSize={keywordSearch.data.meta.pageSize}
                  totalCount={keywordSearch.data.meta.totalCount}
                  totalPages={keywordSearch.data.meta.totalPages}
                  hasPreviousPage={keywordSearch.data.meta.hasPreviousPage}
                  hasNextPage={keywordSearch.data.meta.hasNextPage}
                  isFetching={keywordSearch.isFetching}
                  onPageChange={(nextPage) => {
                    navigateSearch({ page: nextPage })
                    window.scrollTo({ top: 0, behavior: 'smooth' })
                  }}
                />
              )}
            </div>
          )}
        </>
      )}

      {/* TAB 2: CATEGORIES */}
      {activeTab === 'categories' && (
        categoriesQuery.isLoading ? (
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
            {[0, 1, 2, 3, 4, 5].map((idx) => (
              <Skeleton key={idx} className="h-28 rounded-xl" />
            ))}
          </div>
        ) : categoriesQuery.isError ? (
          <EmptyState
            title="Không thể tải danh sách chuyên mục"
            description="Kết nối máy chủ đang gặp sự cố. Vui lòng thử lại."
            actionLabel="Thử lại"
            onAction={() => void categoriesQuery.refetch()}
          />
        ) : filteredCategories.length === 0 ? (
          <EmptyState
            title="Không tìm thấy chuyên mục phù hợp"
            description={`Không có chuyên mục nào khớp với "${activeQuery}". Hãy thử từ khóa ngắn hơn hoặc xóa bộ lọc.`}
            actionLabel="Xem tất cả chuyên mục"
            onAction={() => {
              setInputValue('')
              navigateSearch({ q: '', tab: 'categories', page: 1 })
            }}
          />
        ) : (
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
            {filteredCategories.map((cat) => (
              <Link
                key={cat.id}
                to={buildCategoryPath(cat.slug)}
                className="group flex flex-col justify-between gap-3 rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 hover:border-primary dark:hover:border-secondary transition-colors"
              >
                <div className="space-y-1.5">
                  <div className="flex items-center justify-between gap-2">
                    <h2 className="text-base font-bold text-neutral-text-main dark:text-dark-text-main group-hover:text-primary dark:group-hover:text-secondary transition-colors truncate">
                      {cat.name}
                    </h2>
                    <ArrowRight
                      size={15}
                      strokeWidth={1.75}
                      className="shrink-0 text-neutral-text-muted dark:text-dark-text-muted group-hover:text-primary dark:group-hover:text-secondary transition-colors"
                      aria-hidden="true"
                    />
                  </div>
                  {cat.description && (
                    <p className="text-xs leading-relaxed text-neutral-text-muted dark:text-dark-text-muted line-clamp-2">
                      {cat.description}
                    </p>
                  )}
                </div>

                <div className="flex items-center justify-between border-t border-neutral-border dark:border-dark-border pt-3 text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                  <span className="font-mono">/{cat.slug}</span>
                  <span className="tabular-nums font-medium">
                    {cat.articleCount > 0 ? `${cat.articleCount} bài viết` : 'Chuyên mục tin tức'}
                  </span>
                </div>
              </Link>
            ))}
          </div>
        )
      )}

      {/* TAB 3: AUTHORS */}
      {activeTab === 'authors' && (
        authorsQuery.isLoading ? (
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-5">
            {[0, 1, 2, 3, 4, 5].map((idx) => (
              <Skeleton key={idx} className="h-36 rounded-xl" />
            ))}
          </div>
        ) : authorsQuery.isError ? (
          <EmptyState
            title="Không thể tải danh sách tác giả"
            description="Kết nối máy chủ đang gặp sự cố. Vui lòng thử lại."
            actionLabel="Thử lại"
            onAction={() => void authorsQuery.refetch()}
          />
        ) : (authorsQuery.data?.data.length ?? 0) === 0 ? (
          <EmptyState
            title="Không tìm thấy tác giả phù hợp"
            description={
              activeQuery
                ? `Không có tác giả hoặc nhà báo nào khớp với "${activeQuery}".`
                : 'Hiện chưa có tác giả công khai nào trên hệ thống.'
            }
            actionLabel={activeQuery ? 'Xem tất cả tác giả' : undefined}
            onAction={
              activeQuery
                ? () => {
                    setInputValue('')
                    navigateSearch({ q: '', tab: 'authors', page: 1 })
                  }
                : undefined
            }
          />
        ) : (
          <div className="space-y-6">
            <div
              className={cn(
                'grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-5 transition-opacity duration-150',
                authorsQuery.isFetching && 'opacity-70',
              )}
            >
              {(authorsQuery.data?.data ?? []).map((author) => (
                <Link
                  key={author.id}
                  to={buildAuthorProfilePath(author.id)}
                  className="group flex flex-col justify-between gap-4 rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 hover:border-primary dark:hover:border-secondary transition-colors"
                >
                  <div className="flex items-start gap-3.5 min-w-0">
                    <UserAvatar
                      fullName={author.fullName}
                      avatarUrl={author.avatarUrl}
                      size="md"
                      className="h-12 w-12 shrink-0"
                    />
                    <div className="min-w-0 space-y-1">
                      <h2 className="text-sm font-bold text-neutral-text-main dark:text-dark-text-main group-hover:text-primary dark:group-hover:text-secondary transition-colors truncate">
                        {author.fullName}
                      </h2>
                      {author.primaryCompanyName && (
                        <p className="text-[11px] font-semibold text-primary dark:text-secondary truncate">
                          {author.primaryCompanyName}
                        </p>
                      )}
                      <p className="text-xs leading-relaxed text-neutral-text-muted dark:text-dark-text-muted line-clamp-2">
                        {author.bio || 'Phóng viên và biên tập viên nội dung trên NewsHub.'}
                      </p>
                    </div>
                  </div>

                  <div className="flex items-center justify-between border-t border-neutral-border dark:border-dark-border pt-3 text-xs text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
                    <span>
                      <strong className="font-semibold text-neutral-text-main dark:text-dark-text-main">
                        {author.publishedArticleCount}
                      </strong>{' '}
                      bài đã xuất bản
                    </span>
                    <span className="inline-flex items-center gap-1 font-semibold text-primary dark:text-secondary">
                      Hồ sơ
                      <ArrowRight size={13} strokeWidth={1.75} aria-hidden="true" />
                    </span>
                  </div>
                </Link>
              ))}
            </div>

            {authorsQuery.data?.meta && (
              <Pagination
                pageNumber={authorsQuery.data.meta.pageNumber}
                pageSize={authorsQuery.data.meta.pageSize}
                totalCount={authorsQuery.data.meta.totalCount}
                totalPages={authorsQuery.data.meta.totalPages}
                hasPreviousPage={authorsQuery.data.meta.hasPreviousPage}
                hasNextPage={authorsQuery.data.meta.hasNextPage}
                isFetching={authorsQuery.isFetching}
                onPageChange={(nextPage) => {
                  navigateSearch({ page: nextPage })
                  window.scrollTo({ top: 0, behavior: 'smooth' })
                }}
              />
            )}
          </div>
        )
      )}

      {/* TAB 4: COMPANIES / NEWSROOMS */}
      {activeTab === 'companies' && (
        companiesQuery.isLoading ? (
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-5">
            {[0, 1, 2, 3, 4, 5].map((idx) => (
              <Skeleton key={idx} className="h-40 rounded-xl" />
            ))}
          </div>
        ) : companiesQuery.isError ? (
          <EmptyState
            title="Không thể tải danh sách tòa soạn"
            description="Kết nối máy chủ đang gặp sự cố. Vui lòng thử lại."
            actionLabel="Thử lại"
            onAction={() => void companiesQuery.refetch()}
          />
        ) : (companiesQuery.data?.data.length ?? 0) === 0 ? (
          <EmptyState
            title="Không tìm thấy tòa soạn phù hợp"
            description={
              activeQuery
                ? `Không có tòa soạn được cấp phép nào khớp với "${activeQuery}".`
                : 'Hiện chưa có tòa soạn công khai nào trên hệ thống.'
            }
            actionLabel={activeQuery ? 'Xem tất cả tòa soạn' : undefined}
            onAction={
              activeQuery
                ? () => {
                    setInputValue('')
                    navigateSearch({ q: '', tab: 'companies', page: 1 })
                  }
                : undefined
            }
          />
        ) : (
          <div className="space-y-6">
            <div
              className={cn(
                'grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-5 transition-opacity duration-150',
                companiesQuery.isFetching && 'opacity-70',
              )}
            >
              {(companiesQuery.data?.data ?? []).map((company) => {
                const isFollowing = followedIds.has(company.id)
                const isMutatingThis =
                  toggleFollow.isPending && toggleFollow.variables?.companyId === company.id

                return (
                  <article
                    key={company.id}
                    className="flex flex-col justify-between gap-4 rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 hover:border-primary dark:hover:border-secondary-dark transition-colors duration-150"
                  >
                    <div className="flex items-start justify-between gap-3">
                      <Link
                        to={buildCompanyProfilePath(company.code)}
                        className="flex items-center gap-3 min-w-0 group"
                      >
                        {company.avatarUrl ? (
                          <img
                            src={company.avatarUrl}
                            alt={company.name}
                            className="h-11 w-11 shrink-0 rounded-[10px] border border-neutral-border dark:border-dark-border object-cover"
                          />
                        ) : (
                          <div
                            aria-hidden="true"
                            className="flex h-11 w-11 shrink-0 items-center justify-center rounded-[10px] border border-neutral-border dark:border-dark-border bg-secondary-light dark:bg-secondary/15 text-sm font-bold text-primary dark:text-secondary"
                          >
                            {getCompanyMonogram(company.name)}
                          </div>
                        )}

                        <div className="min-w-0">
                          <h2 className="truncate text-sm font-bold text-neutral-text-main dark:text-dark-text-main group-hover:text-primary dark:group-hover:text-secondary transition-colors">
                            {company.name}
                          </h2>
                          <p className="font-mono text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                            ID: {company.code}
                          </p>
                        </div>
                      </Link>

                      <Button
                        type="button"
                        variant={isFollowing ? 'outline' : 'primary'}
                        size="sm"
                        isLoading={isMutatingThis}
                        onClick={() => handleFollowCompany(company.id, company.name, isFollowing)}
                        className="shrink-0"
                      >
                        {isFollowing ? 'Đang theo dõi' : '+ Theo dõi'}
                      </Button>
                    </div>

                    {company.address && (
                      <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted line-clamp-1">
                        {company.address}
                      </p>
                    )}

                    <div className="flex flex-wrap items-center gap-3 border-t border-neutral-border dark:border-dark-border pt-3 text-xs text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
                      <span>
                        <strong className="font-semibold text-neutral-text-main dark:text-dark-text-main">
                          {company.publishedArticleCount}
                        </strong>{' '}
                        bài xuất bản
                      </span>
                      <span aria-hidden="true">•</span>
                      <span>
                        <strong className="font-semibold text-neutral-text-main dark:text-dark-text-main">
                          {company.followerCount}
                        </strong>{' '}
                        người theo dõi
                      </span>
                    </div>
                  </article>
                )
              })}
            </div>

            {companiesQuery.data?.meta && (
              <Pagination
                pageNumber={companiesQuery.data.meta.pageNumber}
                pageSize={companiesQuery.data.meta.pageSize}
                totalCount={companiesQuery.data.meta.totalCount}
                totalPages={companiesQuery.data.meta.totalPages}
                hasPreviousPage={companiesQuery.data.meta.hasPreviousPage}
                hasNextPage={companiesQuery.data.meta.hasNextPage}
                isFetching={companiesQuery.isFetching}
                onPageChange={(nextPage) => {
                  navigateSearch({ page: nextPage })
                  window.scrollTo({ top: 0, behavior: 'smooth' })
                }}
              />
            )}
          </div>
        )
      )}
    </div>
  )
}
