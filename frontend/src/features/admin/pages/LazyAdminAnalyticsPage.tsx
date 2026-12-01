import { lazy, Suspense } from 'react'

const AdminAnalyticsPageImpl = lazy(() =>
  import('./AdminAnalyticsPage').then((mod) => ({ default: mod.AdminAnalyticsPage })),
)

function AdminAnalyticsSkeleton() {
  return (
    <div className="space-y-6">
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
        {[1, 2, 3, 4].map((idx) => (
          <div
            key={idx}
            className="h-28 rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 animate-pulse"
          />
        ))}
      </div>
      <div className="grid grid-cols-1 gap-4 lg:grid-cols-12">
        <div className="lg:col-span-5 h-72 rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 animate-pulse" />
        <div className="lg:col-span-7 h-72 rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 animate-pulse" />
      </div>
    </div>
  )
}

export function LazyAdminAnalyticsPage() {
  return (
    <Suspense fallback={<AdminAnalyticsSkeleton />}>
      <AdminAnalyticsPageImpl />
    </Suspense>
  )
}
