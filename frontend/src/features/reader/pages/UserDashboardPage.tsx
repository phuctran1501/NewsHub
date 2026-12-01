import { Bookmark, Building2, Clock } from 'lucide-react'
import { useSearchParams } from 'react-router-dom'
import { cn } from '@/utils/cn'
import { BookmarksTab } from '../components/BookmarksTab'
import { FollowedCompaniesTab } from '../components/FollowedCompaniesTab'
import { ReadingHistoryTab } from '../components/ReadingHistoryTab'

export type DashboardTabKey = 'bookmarks' | 'history' | 'following'

const DASHBOARD_TABS: ReadonlyArray<{
  key: DashboardTabKey
  label: string
  Icon: typeof Bookmark
}> = [
  { key: 'bookmarks', label: 'Bài viết đã lưu', Icon: Bookmark },
  { key: 'history', label: 'Lịch sử đọc tin', Icon: Clock },
  { key: 'following', label: 'Tòa soạn đang theo dõi', Icon: Building2 },
]

function resolveTabKey(raw: string | null): DashboardTabKey {
  if (raw === 'history' || raw === 'following' || raw === 'bookmarks') {
    return raw
  }
  return 'bookmarks'
}

export function UserDashboardPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const activeTab = resolveTabKey(searchParams.get('tab'))

  const handleSelectTab = (tab: DashboardTabKey) => {
    const next = new URLSearchParams(searchParams)
    next.set('tab', tab)
    setSearchParams(next, { replace: true })
  }

  return (
    <div className="mx-auto w-full max-w-6xl px-4 sm:px-6 lg:px-8 py-8 pb-24 md:pb-12">
      <div className="pb-6 border-b border-neutral-border dark:border-dark-border">
        <h1 className="text-2xl sm:text-3xl font-bold tracking-tight text-neutral-text-main dark:text-dark-text-main">
          Không gian đọc cá nhân
        </h1>
        <p className="mt-1.5 text-sm text-neutral-text-muted dark:text-dark-text-muted">
          Quản lý kho bài viết đã lưu, lịch sử đọc gần đây và các tòa soạn bạn đang theo dõi.
        </p>
      </div>

      <div
        role="tablist"
        aria-label="Phân mục không gian đọc cá nhân"
        className="mt-6 flex items-center gap-1 overflow-x-auto border-b border-neutral-border dark:border-dark-border"
      >
        {DASHBOARD_TABS.map(({ key, label, Icon }) => {
          const isActive = activeTab === key
          return (
            <button
              key={key}
              type="button"
              role="tab"
              aria-selected={isActive}
              onClick={() => handleSelectTab(key)}
              className={cn(
                'relative inline-flex items-center gap-2 whitespace-nowrap px-4 py-3 text-sm font-semibold transition-colors cursor-pointer',
                isActive
                  ? 'text-primary dark:text-secondary'
                  : 'text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main',
              )}
            >
              <Icon size={15} strokeWidth={1.75} aria-hidden="true" />
              <span>{label}</span>
              {isActive && (
                <span
                  aria-hidden="true"
                  className="absolute inset-x-0 bottom-0 h-0.5 rounded-full bg-primary dark:bg-secondary"
                />
              )}
            </button>
          )
        })}
      </div>

      <div className="mt-6">
        {activeTab === 'bookmarks' && <BookmarksTab />}
        {activeTab === 'history' && <ReadingHistoryTab />}
        {activeTab === 'following' && <FollowedCompaniesTab />}
      </div>
    </div>
  )
}
