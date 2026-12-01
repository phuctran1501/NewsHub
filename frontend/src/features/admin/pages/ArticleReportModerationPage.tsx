import { ChevronLeft, ChevronRight, ExternalLink, Flag, MessageSquare } from 'lucide-react'
import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { Button } from '@/components/common/Button'
import { CommentModerationTab } from '@/features/comments'
import { buildArticleDetailPath } from '@/routes/paths'
import {
  getReportReasonLabel,
  getReportStatusLabel,
  resolveReportStatusName,
  type AdminArticleReportDto,
  type ReportStatusName,
} from '@/types/admin'
import { cn } from '@/utils/cn'
import { ResolveReportModal } from '../components/ResolveReportModal'
import { useAdminReportsQuery } from '../hooks/useAdminReports'

const STATUS_TABS: Array<{ value: ReportStatusName | ''; label: string }> = [
  { value: 'Pending', label: 'Chờ xử lý' },
  { value: 'Resolved', label: 'Đã xử lý' },
  { value: 'Dismissed', label: 'Đã bác bỏ' },
  { value: '', label: 'Tất cả' },
]

function formatDate(dateString: string): string {
  return new Intl.DateTimeFormat('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  }).format(new Date(dateString))
}

function getStatusBadgeClass(status: ReportStatusName): string {
  switch (status) {
    case 'Resolved':
      return 'bg-emerald-50 dark:bg-emerald-950/50 border-emerald-200 dark:border-emerald-800/60 text-emerald-700 dark:text-emerald-300'
    case 'Dismissed':
      return 'bg-neutral-bg dark:bg-dark-border/60 border-neutral-border dark:border-dark-border text-neutral-text-muted dark:text-dark-text-muted'
    default:
      return 'bg-amber-50 dark:bg-amber-950/40 border-amber-200 dark:border-amber-800/60 text-amber-800 dark:text-amber-300'
  }
}

export function ArticleReportModerationPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const activeModerationTab = searchParams.get('tab') === 'comments' ? 'comments' : 'articles'
  const [statusFilter, setStatusFilter] = useState<ReportStatusName | ''>('Pending')
  const [pageNumber, setPageNumber] = useState(1)
  const [selectedReport, setSelectedReport] = useState<AdminArticleReportDto | null>(null)
  const [decision, setDecision] = useState<'Resolved' | 'Dismissed' | null>(null)

  const reportsQuery = useAdminReportsQuery({
    pageNumber,
    pageSize: 10,
    status: statusFilter,
  })

  const items = reportsQuery.data?.data ?? []
  const meta = reportsQuery.data?.meta

  function handleSwitchMainTab(nextTab: 'articles' | 'comments') {
    const next = new URLSearchParams(searchParams)
    if (nextTab === 'articles') {
      next.delete('tab')
    } else {
      next.set('tab', 'comments')
    }
    setSearchParams(next)
  }

  function handleSelectStatus(nextStatus: ReportStatusName | '') {
    setStatusFilter(nextStatus)
    setPageNumber(1)
  }

  function openResolve(report: AdminArticleReportDto, nextDecision: 'Resolved' | 'Dismissed') {
    setSelectedReport(report)
    setDecision(nextDecision)
  }

  function closeResolve() {
    setSelectedReport(null)
    setDecision(null)
  }

  return (
    <div className="space-y-5">
      {/* Main Moderation Switcher: Article Reports vs Comment Moderation */}
      <div className="inline-flex items-center gap-1 rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-1">
        <button
          type="button"
          onClick={() => handleSwitchMainTab('articles')}
          className={cn(
            'inline-flex items-center gap-1.5 rounded-lg px-3.5 py-2 text-xs font-semibold transition-colors cursor-pointer',
            activeModerationTab === 'articles'
              ? 'bg-primary text-white dark:bg-secondary dark:text-primary'
              : 'text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main',
          )}
        >
          <Flag className="h-3.5 w-3.5" aria-hidden="true" />
          <span>Báo cáo bài viết</span>
        </button>
        <button
          type="button"
          onClick={() => handleSwitchMainTab('comments')}
          className={cn(
            'inline-flex items-center gap-1.5 rounded-lg px-3.5 py-2 text-xs font-semibold transition-colors cursor-pointer',
            activeModerationTab === 'comments'
              ? 'bg-primary text-white dark:bg-secondary dark:text-primary'
              : 'text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main',
          )}
        >
          <MessageSquare className="h-3.5 w-3.5" aria-hidden="true" />
          <span>Kiểm duyệt bình luận</span>
        </button>
      </div>

      {activeModerationTab === 'comments' ? (
        <CommentModerationTab />
      ) : (
        <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="inline-flex items-center gap-1 rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-1">
          {STATUS_TABS.map((tab) => {
            const isActive = statusFilter === tab.value
            return (
              <button
                key={tab.value || 'ALL'}
                type="button"
                onClick={() => handleSelectStatus(tab.value)}
                className={cn(
                  'rounded-lg px-3 py-1.5 text-xs font-semibold transition-colors cursor-pointer',
                  isActive
                    ? 'bg-primary text-white dark:bg-secondary dark:text-primary'
                    : 'text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main',
                )}
              >
                {tab.label}
              </button>
            )
          })}
        </div>

        {meta && (
          <span className="text-xs font-semibold tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
            {meta.totalCount} báo cáo
          </span>
        )}
      </div>

      <div className="overflow-hidden rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface">
        {reportsQuery.isLoading ? (
          <div className="p-6 space-y-3">
            {[1, 2, 3].map((row) => (
              <div
                key={row}
                className="h-16 rounded-xl bg-neutral-bg dark:bg-dark-border/50 animate-pulse"
              />
            ))}
          </div>
        ) : reportsQuery.isError ? (
          <div className="p-8 text-center space-y-3">
            <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              Không thể tải danh sách báo cáo vi phạm.
            </p>
            <Button
              type="button"
              variant="secondary"
              size="sm"
              onClick={() => void reportsQuery.refetch()}
            >
              Thử lại
            </Button>
          </div>
        ) : items.length === 0 ? (
          <div className="p-12 text-center space-y-2">
            <Flag
              size={28}
              strokeWidth={1.5}
              className="mx-auto text-neutral-text-muted dark:text-dark-text-muted"
            />
            <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              Không có báo cáo vi phạm nào trong mục này
            </p>
            <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
              Khi độc giả gửi phản ánh nội dung bài viết, báo cáo sẽ xuất hiện tại đây để kiểm
              duyệt.
            </p>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs">
              <thead className="border-b border-neutral-border dark:border-dark-border bg-neutral-bg/70 dark:bg-dark-bg/60 text-neutral-text-muted dark:text-dark-text-muted">
                <tr>
                  <th className="px-4 py-3 font-semibold">Bài viết bị báo cáo</th>
                  <th className="px-4 py-3 font-semibold">Lý do &amp; Chi tiết</th>
                  <th className="px-4 py-3 font-semibold">Người báo cáo</th>
                  <th className="px-4 py-3 font-semibold">Trạng thái</th>
                  <th className="px-4 py-3 font-semibold text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-neutral-border dark:divide-dark-border">
                {items.map((report) => {
                  const statusName = resolveReportStatusName(report.status)
                  const isPending = statusName === 'Pending'

                  return (
                    <tr
                      key={report.id}
                      className="hover:bg-neutral-bg/50 dark:hover:bg-dark-border/25 transition-colors"
                    >
                      <td className="px-4 py-3.5 align-top max-w-xs">
                        <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main line-clamp-2">
                          {report.articleTitle}
                        </p>
                        {report.articleSlug && (
                          <a
                            href={buildArticleDetailPath(report.articleSlug)}
                            target="_blank"
                            rel="noreferrer"
                            className="mt-1 inline-flex items-center gap-1 text-[11px] font-medium text-primary dark:text-secondary hover:underline"
                          >
                            <span>Mở bài viết kiểm chứng</span>
                            <ExternalLink size={11} strokeWidth={1.75} />
                          </a>
                        )}
                      </td>

                      <td className="px-4 py-3.5 align-top max-w-sm space-y-1">
                        <span className="inline-flex rounded-md border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-2 py-0.5 text-[11px] font-semibold text-neutral-text-main dark:text-dark-text-main">
                          {getReportReasonLabel(report.reason)}
                        </span>
                        {report.details ? (
                          <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted leading-relaxed line-clamp-3">
                            {report.details}
                          </p>
                        ) : (
                          <p className="text-[11px] text-neutral-text-muted/70 italic">
                            Không có mô tả bổ sung
                          </p>
                        )}
                      </td>

                      <td className="px-4 py-3.5 align-top whitespace-nowrap space-y-0.5">
                        <p className="font-semibold text-neutral-text-main dark:text-dark-text-main">
                          {report.reporter?.fullName ?? 'Độc giả ẩn danh'}
                        </p>
                        {report.reporter?.email && (
                          <p className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                            {report.reporter.email}
                          </p>
                        )}
                        <p className="tabular-nums text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                          {formatDate(report.createdAt)}
                        </p>
                      </td>

                      <td className="px-4 py-3.5 align-top whitespace-nowrap">
                        <span
                          className={cn(
                            'inline-flex rounded-full border px-2.5 py-0.5 text-[11px] font-semibold',
                            getStatusBadgeClass(statusName),
                          )}
                        >
                          {getReportStatusLabel(statusName)}
                        </span>
                        {report.resolvedAt && (
                          <p className="mt-1 tabular-nums text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                            {formatDate(report.resolvedAt)}
                          </p>
                        )}
                      </td>

                      <td className="px-4 py-3.5 align-top text-right whitespace-nowrap">
                        {isPending ? (
                          <div className="inline-flex items-center gap-2">
                            <Button
                              type="button"
                              variant="primary"
                              size="sm"
                              onClick={() => openResolve(report, 'Resolved')}
                            >
                              Xử lý
                            </Button>
                            <Button
                              type="button"
                              variant="outline"
                              size="sm"
                              onClick={() => openResolve(report, 'Dismissed')}
                            >
                              Bác bỏ
                            </Button>
                          </div>
                        ) : (
                          <span className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                            Đã hoàn tất
                          </span>
                        )}
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        )}

        {meta && meta.totalPages > 1 && (
          <div className="flex items-center justify-between border-t border-neutral-border dark:border-dark-border px-4 py-3 text-xs">
            <span className="tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
              Trang {meta.pageNumber} / {meta.totalPages}
            </span>
            <div className="inline-flex items-center gap-2">
              <Button
                type="button"
                variant="outline"
                size="sm"
                disabled={!meta.hasPreviousPage}
                onClick={() => setPageNumber((p) => Math.max(1, p - 1))}
                className="gap-1"
              >
                <ChevronLeft size={14} strokeWidth={1.75} />
                <span>Trước</span>
              </Button>
              <Button
                type="button"
                variant="outline"
                size="sm"
                disabled={!meta.hasNextPage}
                onClick={() => setPageNumber((p) => p + 1)}
                className="gap-1"
              >
                <span>Sau</span>
                <ChevronRight size={14} strokeWidth={1.75} />
              </Button>
            </div>
          </div>
        )}
      </div>

      <ResolveReportModal
        report={selectedReport}
        decision={decision}
        onClose={closeResolve}
        onSuccess={() => {
          if (items.length <= 1 && pageNumber > 1) {
            setPageNumber((p) => Math.max(1, p - 1))
          }
        }}
      />
        </div>
      )}
    </div>
  )
}
