import { ExternalLink } from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { Button } from '@/components/common/Button'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { buildArticleDetailPath } from '@/routes/paths'
import { getReportReasonLabel, type AdminArticleReportDto } from '@/types/admin'
import { useResolveArticleReportMutation } from '../hooks/useAdminReports'

interface ResolveReportModalProps {
  report: AdminArticleReportDto | null
  decision: 'Resolved' | 'Dismissed' | null
  onClose: () => void
  onSuccess?: () => void
}

const MAX_NOTE = 500

export function ResolveReportModal({
  report,
  decision,
  onClose,
  onSuccess,
}: ResolveReportModalProps) {
  const [archiveArticle, setArchiveArticle] = useState(true)
  const [adminNote, setAdminNote] = useState('')
  const resolveMutation = useResolveArticleReportMutation()

  const isResolve = decision === 'Resolved'

  function handleOpenChange(open: boolean) {
    if (!open && !resolveMutation.isPending) {
      setArchiveArticle(true)
      setAdminNote('')
      onClose()
    }
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    if (!report || !decision || resolveMutation.isPending) return

    await resolveMutation.mutateAsync({
      reportId: report.id,
      payload: {
        status: decision,
        archiveArticle: isResolve ? archiveArticle : false,
        adminNote: adminNote.trim() || null,
      },
    })
    setArchiveArticle(true)
    setAdminNote('')
    onSuccess?.()
    onClose()
  }

  return (
    <Dialog open={Boolean(report && decision)} onOpenChange={handleOpenChange}>
      <DialogContent className="max-w-lg">
        <DialogHeader>
          <DialogTitle>
            {isResolve ? 'Xác nhận xử lý báo cáo vi phạm' : 'Bác bỏ báo cáo vi phạm'}
          </DialogTitle>
          <DialogDescription>
            {isResolve
              ? 'Đánh dấu báo cáo là hợp lệ. Bạn có thể đồng thời gỡ bài viết sang trạng thái Lưu trữ (Archived) và dọn bộ đệm hiển thị.'
              : 'Đánh dấu báo cáo không có cơ sở vi phạm. Bài viết sẽ tiếp tục được giữ nguyên trên trang đọc tin.'}
          </DialogDescription>
        </DialogHeader>

        {report && (
          <form onSubmit={(e) => void handleSubmit(e)} className="mt-4 space-y-4">
            <div className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg/70 p-3.5 space-y-2 text-xs">
              <div className="flex items-start justify-between gap-2">
                <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main leading-snug">
                  {report.articleTitle}
                </p>
                {report.articleSlug && (
                  <a
                    href={buildArticleDetailPath(report.articleSlug)}
                    target="_blank"
                    rel="noreferrer"
                    className="inline-flex shrink-0 items-center gap-1 text-primary dark:text-secondary hover:underline"
                  >
                    <span>Xem bài</span>
                    <ExternalLink size={12} strokeWidth={1.75} />
                  </a>
                )}
              </div>

              <p className="text-neutral-text-muted dark:text-dark-text-muted">
                Lý do:{' '}
                <strong className="text-neutral-text-main dark:text-dark-text-main">
                  {getReportReasonLabel(report.reason)}
                </strong>
              </p>

              {report.details && (
                <p className="text-neutral-text-muted dark:text-dark-text-muted leading-relaxed">
                  Phản ánh: &ldquo;{report.details}&rdquo;
                </p>
              )}
            </div>

            {isResolve && (
              <label className="flex items-start gap-2.5 rounded-xl border border-neutral-border dark:border-dark-border p-3 cursor-pointer">
                <input
                  type="checkbox"
                  checked={archiveArticle}
                  onChange={(e) => setArchiveArticle(e.target.checked)}
                  className="mt-0.5 h-4 w-4 rounded border-neutral-border text-primary focus:ring-primary cursor-pointer"
                />
                <span className="text-xs leading-relaxed text-neutral-text-main dark:text-dark-text-main">
                  <strong>Gỡ bài viết sang Lưu trữ (Archived)</strong>, xóa bộ đệm Redis và gửi
                  thông báo cảnh báo tới tác giả.
                </span>
              </label>
            )}

            <div className="space-y-1.5">
              <div className="flex items-center justify-between gap-2">
                <label
                  htmlFor="report-admin-note"
                  className="text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
                >
                  Ghi chú của Quản trị viên (tùy chọn)
                </label>
                <span className="text-[11px] tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
                  {adminNote.length}/{MAX_NOTE}
                </span>
              </div>
              <textarea
                id="report-admin-note"
                rows={3}
                maxLength={MAX_NOTE}
                value={adminNote}
                onChange={(e) => setAdminNote(e.target.value)}
                placeholder="Ghi chú biên bản kiểm duyệt gửi kèm thông báo cho tác giả hoặc lưu nhật ký..."
                className="w-full rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-bg px-3 py-2 text-sm text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted/70 focus:outline-none focus:border-primary dark:focus:border-secondary transition-colors resize-none"
              />
            </div>

            <DialogFooter>
              <Button
                type="button"
                variant="outline"
                size="sm"
                disabled={resolveMutation.isPending}
                onClick={() => handleOpenChange(false)}
              >
                Hủy bỏ
              </Button>
              <Button
                type="submit"
                variant="primary"
                size="sm"
                isLoading={resolveMutation.isPending}
              >
                {isResolve ? 'Hoàn tất xử lý' : 'Xác nhận bác bỏ'}
              </Button>
            </DialogFooter>
          </form>
        )}
      </DialogContent>
    </Dialog>
  )
}
