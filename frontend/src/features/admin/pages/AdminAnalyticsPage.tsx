import { ExternalLink, RefreshCw } from 'lucide-react'
import {
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts'
import { Button } from '@/components/common/Button'
import { useTheme } from '@/hooks/useTheme'
import { buildArticleDetailPath } from '@/routes/paths'
import {
  useAdminAnalyticsQuery,
  useForceRefreshAdminAnalyticsMutation,
} from '../hooks/useAdminAnalytics'

function formatNumber(value: number): string {
  return new Intl.NumberFormat('vi-VN').format(value)
}

function formatUpdatedAt(timestamp: number): string {
  if (!timestamp) return ''
  return new Intl.DateTimeFormat('vi-VN', {
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  }).format(new Date(timestamp))
}

function truncateLabel(text: string, maxLength: number): string {
  if (text.length <= maxLength) return text
  return `${text.slice(0, maxLength - 1)}…`
}

const LIGHT_CHART_PALETTE = {
  published: '#1b3b6f',
  draft: '#5b84b8',
  archived: '#94a3b8',
  bar: '#1b3b6f',
  tick: '#64748b',
  grid: '#cbd5e1',
  cursor: 'rgba(27, 59, 111, 0.06)',
} as const

const DARK_CHART_PALETTE = {
  published: '#93c5fd',
  draft: '#38bdf8',
  archived: '#64748b',
  bar: '#93c5fd',
  tick: '#94a3b8',
  grid: '#334155',
  cursor: 'rgba(147, 197, 253, 0.10)',
} as const

interface ChartTooltipProps {
  active?: boolean
  label?: string
  payload?: ReadonlyArray<{
    name?: string
    value?: number | string
    payload?: {
      fullLabel?: string
      email?: string
      pct?: string
    }
  }>
  unit: string
}

function FlatChartTooltip({ active, label, payload, unit }: ChartTooltipProps) {
  if (!active || !payload || payload.length === 0) return null
  const first = payload[0]
  const displayTitle = first.payload?.fullLabel || label || first.name || ''
  const rawValue = typeof first.value === 'number' ? first.value : Number(first.value ?? 0)

  return (
    <div className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface px-3 py-2 text-xs">
      <p className="font-semibold text-neutral-text-main dark:text-dark-text-main">
        {displayTitle}
      </p>
      {first.payload?.email && (
        <p className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
          {first.payload.email}
        </p>
      )}
      <p className="mt-1 font-semibold tabular-nums text-primary dark:text-secondary">
        {formatNumber(rawValue)} {unit}
        {first.payload?.pct ? ` (${first.payload.pct})` : ''}
      </p>
    </div>
  )
}

export function AdminAnalyticsPage() {
  const { resolvedTheme } = useTheme()
  const palette = resolvedTheme === 'dark' ? DARK_CHART_PALETTE : LIGHT_CHART_PALETTE
  const analyticsQuery = useAdminAnalyticsQuery()
  const forceRefreshMutation = useForceRefreshAdminAnalyticsMutation()

  const data = analyticsQuery.data
  const isRefreshing = forceRefreshMutation.isPending || analyticsQuery.isFetching

  if (analyticsQuery.isLoading) {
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

  if (analyticsQuery.isError || !data) {
    return (
      <div className="rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-8 text-center space-y-3">
        <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
          Không thể tải bảng số liệu tổng quan lúc này.
        </p>
        <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
          Vui lòng kiểm tra kết nối máy chủ hoặc thử làm mới lại dữ liệu.
        </p>
        <Button
          type="button"
          variant="secondary"
          size="sm"
          onClick={() => void analyticsQuery.refetch()}
        >
          Thử lại
        </Button>
      </div>
    )
  }

  const totalArticles = Math.max(data.articlesCount.total, 0)
  const publishedPct =
    totalArticles > 0 ? ((data.articlesCount.published / totalArticles) * 100).toFixed(1) : '0.0'
  const draftPct =
    totalArticles > 0 ? ((data.articlesCount.draft / totalArticles) * 100).toFixed(1) : '0.0'
  const archivedPct =
    totalArticles > 0 ? ((data.articlesCount.archived / totalArticles) * 100).toFixed(1) : '0.0'

  const statusChartData = [
    {
      key: 'published',
      name: 'Đã xuất bản',
      value: data.articlesCount.published,
      pct: `${publishedPct}%`,
      color: palette.published,
    },
    {
      key: 'draft',
      name: 'Bản nháp',
      value: data.articlesCount.draft,
      pct: `${draftPct}%`,
      color: palette.draft,
    },
    {
      key: 'archived',
      name: 'Lưu trữ',
      value: data.articlesCount.archived,
      pct: `${archivedPct}%`,
      color: palette.archived,
    },
  ]

  const categoryChartData = data.topCategories.map((cat) => ({
    name: truncateLabel(cat.name, 14),
    fullLabel: cat.name,
    articleCount: cat.articleCount,
  }))

  const journalistChartData = data.topJournalists.map((j) => ({
    name: truncateLabel(j.fullName, 18),
    fullLabel: j.fullName,
    email: j.email,
    publishedArticlesCount: j.publishedArticlesCount,
  }))

  const maxBookmark = Math.max(1, ...data.topBookmarkedArticles.map((x) => x.bookmarkCount))

  return (
    <div className="space-y-6">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
          {analyticsQuery.dataUpdatedAt
            ? `Cập nhật lúc ${formatUpdatedAt(analyticsQuery.dataUpdatedAt)}`
            : 'Bộ đệm Redis TTL 15 phút'}
        </p>
        <Button
          type="button"
          variant="secondary"
          size="sm"
          isLoading={isRefreshing}
          onClick={() => forceRefreshMutation.mutate()}
          className="self-start sm:self-auto"
        >
          {!isRefreshing && <RefreshCw size={14} strokeWidth={1.75} />}
          <span>Làm mới dữ liệu</span>
        </Button>
      </div>

      {/* Hàng 1: 4 KPI Summary Cards */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <section className="rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 space-y-1.5">
          <h2 className="text-xs font-semibold text-neutral-text-muted dark:text-dark-text-muted">
            Tổng bài viết
          </h2>
          <p className="text-3xl font-bold tracking-tight tabular-nums text-neutral-text-main dark:text-dark-text-main">
            {formatNumber(data.articlesCount.total)}
          </p>
          <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
            Toàn kho nội dung hệ thống
          </p>
        </section>

        <section className="rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 space-y-1.5">
          <h2 className="text-xs font-semibold text-neutral-text-muted dark:text-dark-text-muted">
            Đã xuất bản
          </h2>
          <div className="flex items-baseline gap-2">
            <p className="text-3xl font-bold tracking-tight tabular-nums text-primary dark:text-secondary">
              {formatNumber(data.articlesCount.published)}
            </p>
            <span className="text-xs font-semibold tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
              ({publishedPct}%)
            </span>
          </div>
          <p className="text-xs tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
            {formatNumber(data.articlesCount.draft)} Nháp ·{' '}
            {formatNumber(data.articlesCount.archived)} Lưu trữ
          </p>
        </section>

        <section className="rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 space-y-1.5">
          <h2 className="text-xs font-semibold text-neutral-text-muted dark:text-dark-text-muted">
            Xuất bản mới
          </h2>
          <div className="flex items-baseline gap-2">
            <p className="text-3xl font-bold tracking-tight tabular-nums text-neutral-text-main dark:text-dark-text-main">
              {formatNumber(data.recentArticles.last7Days)}
            </p>
            <span className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
              trong 7 ngày
            </span>
          </div>
          <p className="text-xs tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
            30 ngày gần nhất:{' '}
            <strong className="text-neutral-text-main dark:text-dark-text-main">
              {formatNumber(data.recentArticles.last30Days)} bài
            </strong>
          </p>
        </section>

        <section className="rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 space-y-1.5">
          <h2 className="text-xs font-semibold text-neutral-text-muted dark:text-dark-text-muted">
            Tổng lượt đọc
          </h2>
          <p className="text-3xl font-bold tracking-tight tabular-nums text-neutral-text-main dark:text-dark-text-main">
            {formatNumber(data.totalReads)}
          </p>
          <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
            Cộng dồn toàn hệ thống
          </p>
        </section>
      </div>

      {/* Hàng 2: Donut Chart (5 cột) + Column Chart Chuyên mục (7 cột) */}
      <div className="grid grid-cols-1 gap-4 lg:grid-cols-12">
        <section className="lg:col-span-5 rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 flex flex-col justify-between gap-4">
          <div>
            <h2 className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              Cơ cấu trạng thái bài viết
            </h2>
            <p className="mt-0.5 text-xs text-neutral-text-muted dark:text-dark-text-muted">
              Tỷ lệ phân bổ giữa bài xuất bản, bản nháp và lưu trữ
            </p>
          </div>

          {totalArticles === 0 ? (
            <p className="py-12 text-center text-xs text-neutral-text-muted dark:text-dark-text-muted">
              Chưa có bài viết nào trong hệ thống.
            </p>
          ) : (
            <div className="grid grid-cols-1 items-center gap-4 sm:grid-cols-2">
              <div className="relative h-52 w-full">
                <ResponsiveContainer width="100%" height="100%">
                  <PieChart>
                    <Pie
                      data={statusChartData}
                      dataKey="value"
                      nameKey="name"
                      cx="50%"
                      cy="50%"
                      innerRadius={56}
                      outerRadius={82}
                      paddingAngle={2}
                      stroke="none"
                    >
                      {statusChartData.map((entry) => (
                        <Cell key={entry.key} fill={entry.color} />
                      ))}
                    </Pie>
                    <Tooltip content={<FlatChartTooltip unit="bài" />} />
                  </PieChart>
                </ResponsiveContainer>
                <div className="pointer-events-none absolute inset-0 flex flex-col items-center justify-center">
                  <span className="text-2xl font-bold tabular-nums text-neutral-text-main dark:text-dark-text-main">
                    {formatNumber(totalArticles)}
                  </span>
                  <span className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                    tổng bài
                  </span>
                </div>
              </div>

              <ul className="space-y-3">
                {statusChartData.map((entry) => (
                  <li key={entry.key} className="flex items-center justify-between gap-2 text-xs">
                    <span className="flex items-center gap-2 text-neutral-text-main dark:text-dark-text-main">
                      <span
                        className="h-2.5 w-2.5 rounded-full shrink-0"
                        style={{ backgroundColor: entry.color }}
                      />
                      <span className="font-medium">{entry.name}</span>
                    </span>
                    <span className="tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
                      <strong className="text-neutral-text-main dark:text-dark-text-main">
                        {formatNumber(entry.value)}
                      </strong>{' '}
                      ({entry.pct})
                    </span>
                  </li>
                ))}
              </ul>
            </div>
          )}
        </section>

        <section className="lg:col-span-7 rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 space-y-4">
          <div>
            <h2 className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              Top 5 chuyên mục sôi nổi nhất
            </h2>
            <p className="mt-0.5 text-xs text-neutral-text-muted dark:text-dark-text-muted">
              Số lượng bài viết đã xuất bản theo từng chuyên mục
            </p>
          </div>

          {categoryChartData.length === 0 ? (
            <p className="py-12 text-center text-xs text-neutral-text-muted dark:text-dark-text-muted">
              Chưa có bài viết xuất bản nào được gắn chuyên mục.
            </p>
          ) : (
            <div className="h-56 w-full">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart
                  data={categoryChartData}
                  margin={{ top: 8, right: 12, left: -12, bottom: 4 }}
                >
                  <CartesianGrid
                    strokeDasharray="3 3"
                    vertical={false}
                    stroke={palette.grid}
                    strokeOpacity={0.5}
                  />
                  <XAxis
                    dataKey="name"
                    tick={{ fontSize: 11, fill: palette.tick }}
                    axisLine={false}
                    tickLine={false}
                  />
                  <YAxis
                    allowDecimals={false}
                    tick={{ fontSize: 11, fill: palette.tick }}
                    axisLine={false}
                    tickLine={false}
                  />
                  <Tooltip
                    cursor={{ fill: palette.cursor }}
                    content={<FlatChartTooltip unit="bài xuất bản" />}
                  />
                  <Bar
                    dataKey="articleCount"
                    fill={palette.bar}
                    radius={[6, 6, 0, 0]}
                    maxBarSize={44}
                  />
                </BarChart>
              </ResponsiveContainer>
            </div>
          )}
        </section>
      </div>

      {/* Hàng 3: Horizontal Bar Nhà báo (6 cột) + Ranked Bar Bài viết Bookmark (6 cột) */}
      <div className="grid grid-cols-1 gap-4 lg:grid-cols-12">
        <section className="lg:col-span-6 rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 space-y-4">
          <div>
            <h2 className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              Top 5 nhà báo tích cực nhất
            </h2>
            <p className="mt-0.5 text-xs text-neutral-text-muted dark:text-dark-text-muted">
              Xếp hạng theo tổng số bài báo đã xuất bản chính thức
            </p>
          </div>

          {journalistChartData.length === 0 ? (
            <p className="py-12 text-center text-xs text-neutral-text-muted dark:text-dark-text-muted">
              Chưa có dữ liệu bài xuất bản từ đội ngũ nhà báo.
            </p>
          ) : (
            <div className="h-60 w-full">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart
                  data={journalistChartData}
                  layout="vertical"
                  margin={{ top: 4, right: 20, left: 8, bottom: 4 }}
                >
                  <CartesianGrid
                    strokeDasharray="3 3"
                    horizontal={false}
                    stroke={palette.grid}
                    strokeOpacity={0.5}
                  />
                  <XAxis
                    type="number"
                    allowDecimals={false}
                    tick={{ fontSize: 11, fill: palette.tick }}
                    axisLine={false}
                    tickLine={false}
                  />
                  <YAxis
                    type="category"
                    dataKey="name"
                    width={120}
                    tick={{ fontSize: 11, fill: palette.tick }}
                    axisLine={false}
                    tickLine={false}
                  />
                  <Tooltip
                    cursor={{ fill: palette.cursor }}
                    content={<FlatChartTooltip unit="bài xuất bản" />}
                  />
                  <Bar
                    dataKey="publishedArticlesCount"
                    fill={palette.bar}
                    radius={[0, 6, 6, 0]}
                    barSize={22}
                  />
                </BarChart>
              </ResponsiveContainer>
            </div>
          )}
        </section>

        <section className="lg:col-span-6 rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 space-y-4">
          <div>
            <h2 className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              Top 5 bài viết được lưu nhiều nhất
            </h2>
            <p className="mt-0.5 text-xs text-neutral-text-muted dark:text-dark-text-muted">
              Nội dung thu hút lượng bookmark cao nhất từ độc giả
            </p>
          </div>

          {data.topBookmarkedArticles.length === 0 ? (
            <p className="py-12 text-center text-xs text-neutral-text-muted dark:text-dark-text-muted">
              Chưa có dữ liệu lưu bài viết từ độc giả.
            </p>
          ) : (
            <ol className="space-y-4">
              {data.topBookmarkedArticles.map((article, index) => {
                const widthPct = Math.max(8, Math.round((article.bookmarkCount / maxBookmark) * 100))
                return (
                  <li key={article.articleId} className="space-y-1.5">
                    <div className="flex items-start justify-between gap-3">
                      <a
                        href={buildArticleDetailPath(article.slug)}
                        target="_blank"
                        rel="noreferrer"
                        className="group inline-flex items-start gap-2 text-xs font-medium text-neutral-text-main dark:text-dark-text-main hover:text-primary dark:hover:text-secondary min-w-0"
                      >
                        <span className="shrink-0 tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
                          {index + 1}.
                        </span>
                        <span className="line-clamp-1 group-hover:underline">{article.title}</span>
                        <ExternalLink
                          size={12}
                          strokeWidth={1.75}
                          className="mt-0.5 shrink-0 opacity-60"
                        />
                      </a>
                      <span className="shrink-0 text-xs font-semibold tabular-nums text-neutral-text-main dark:text-dark-text-main">
                        {formatNumber(article.bookmarkCount)} lượt lưu
                      </span>
                    </div>
                    <div className="h-2.5 w-full overflow-hidden rounded-full bg-neutral-bg dark:bg-dark-border">
                      <div
                        style={{ width: `${widthPct}%` }}
                        className="h-full rounded-full bg-primary dark:bg-secondary transition-all duration-200"
                      />
                    </div>
                  </li>
                )
              })}
            </ol>
          )}
        </section>
      </div>
    </div>
  )
}
