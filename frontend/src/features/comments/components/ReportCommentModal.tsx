import * as Dialog from '@radix-ui/react-dialog'
import { X } from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { Button } from '@/components/common/Button'
import { REPORT_REASON_VALUES, type ReportReasonValue } from '@/types/article'
import type { ReportCommentPayload } from '@/types/comment'
import { cn } from '@/utils/cn'

interface ReportCommentModalProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  isSubmitting: boolean
  onSubmit: (payload: ReportCommentPayload) => Promise<void>
}

const COMMENT_REPORT_REASONS: { value: ReportReasonValue; label: string; hint: string }[] = [
  {
    value: REPORT_REASON_VALUES.Harassment,
    label: 'Ngôn từ thô tục, xúc phạm hoặc công kích',
    hint: 'Lăng mạ cá nhân, tổ chức hoặc kích động thù hằn.',
  },
  {
    value: REPORT_REASON_VALUES.Spam,
    label: 'Spam, quảng cáo hoặc lừa đảo',
    hint: 'Chèn đường dẫn rác, quảng cáo cá độ, lặp nội dung vô nghĩa.',
  },
  {
    value: REPORT_REASON_VALUES.Misinformation,
    label: 'Thông tin sai sự thật, xuyên tạc',
    hint: 'Lan truyền tin giả gây hoang mang trong cộng đồng.',
  },
  {
    value: REPORT_REASON_VALUES.Other,
    label: 'Lý do vi phạm khác',
    hint: 'Nội dung không phù hợp với tiêu chuẩn thảo luận văn minh.',
  },
]

export function ReportCommentModal({
  open,
  onOpenChange,
  isSubmitting,
  onSubmit,
}: ReportCommentModalProps) {
  const [reason, setReason] = useState<ReportReasonValue>(REPORT_REASON_VALUES.Harassment)
  const [details, setDetails] = useState('')

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    try {
      await onSubmit({
        reason,
        details: details.trim() ? details.trim() : undefined,
      })
      setDetails('')
      setReason(REPORT_REASON_VALUES.Harassment)
      onOpenChange(false)
    } catch {
      // Lỗi đã được xử lý và hiển thị toast ở hook
    }
  }

  return (
    <Dialog.Root open={open} onOpenChange={onOpenChange}>
      <Dialog.Portal>
        <Dialog.Overlay className="fixed inset-0 z-50 bg-dark-bg/60 backdrop-blur-[2px]" />
        <Dialog.Content className="fixed left-1/2 top-1/2 z-50 w-[calc(100%-2rem)] max-w-lg -translate-x-1/2 -translate-y-1/2 rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-6 focus:outline-none">
          <div className="flex items-start justify-between gap-4 border-b border-neutral-border dark:border-dark-border pb-3">
            <div>
              <Dialog.Title className="text-base font-bold text-neutral-text-main dark:text-dark-text-main">
                Báo cáo bình luận vi phạm
              </Dialog.Title>
              <Dialog.Description className="mt-1 text-xs text-neutral-text-muted dark:text-dark-text-muted">
                Chọn lý do phù hợp để Ban biên tập xem xét và xử lý bình luận này.
              </Dialog.Description>
            </div>
            <Dialog.Close asChild>
              <button
                type="button"
                aria-label="Đóng hộp thoại báo cáo"
                className="rounded-lg p-1.5 text-neutral-text-muted hover:bg-neutral-bg dark:hover:bg-dark-bg hover:text-neutral-text-main dark:hover:text-dark-text-main transition-colors cursor-pointer"
              >
                <X className="h-4 w-4" aria-hidden="true" />
              </button>
            </Dialog.Close>
          </div>

          <form onSubmit={handleSubmit} className="mt-4 space-y-4">
            <fieldset className="space-y-2">
              <legend className="text-xs font-semibold text-neutral-text-main dark:text-dark-text-main">
                Lý do báo cáo
              </legend>
              <div className="space-y-2">
                {COMMENT_REPORT_REASONS.map((item) => {
                  const isSelected = reason === item.value
                  return (
                    <label
                      key={item.value}
                      className={cn(
                        'flex cursor-pointer items-start gap-2.5 rounded-lg border p-3 transition-colors',
                        isSelected
                          ? 'border-primary bg-secondary-light/40 dark:border-secondary dark:bg-secondary/10'
                          : 'border-neutral-border dark:border-dark-border bg-neutral-bg/60 dark:bg-dark-bg/60 hover:border-primary/40 dark:hover:border-secondary/40',
                      )}
                    >
                      <input
                        type="radio"
                        name="comment-report-reason"
                        checked={isSelected}
                        onChange={() => setReason(item.value)}
                        className="mt-0.5 accent-primary dark:accent-secondary"
                      />
                      <span className="space-y-0.5">
                        <span className="block text-xs font-semibold text-neutral-text-main dark:text-dark-text-main">
                          {item.label}
                        </span>
                        <span className="block text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                          {item.hint}
                        </span>
                      </span>
                    </label>
                  )
                })}
              </div>
            </fieldset>

            <div className="space-y-1.5">
              <div className="flex items-center justify-between">
                <label
                  htmlFor="comment-report-details"
                  className="text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
                >
                  Chi tiết bổ sung (tùy chọn)
                </label>
                <span className="text-[11px] tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
                  {details.length}/500
                </span>
              </div>
              <textarea
                id="comment-report-details"
                rows={3}
                maxLength={500}
                value={details}
                onChange={(event) => setDetails(event.target.value)}
                placeholder="Mô tả ngắn gọn vấn đề bạn phát hiện..."
                className="w-full rounded-lg border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-3 py-2 text-xs text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted dark:placeholder:text-dark-text-muted focus:border-primary dark:focus:border-secondary focus:outline-none resize-none"
              />
            </div>

            <div className="flex items-center justify-end gap-2 pt-2">
              <Dialog.Close asChild>
                <Button type="button" variant="outline" size="sm" disabled={isSubmitting}>
                  Hủy bỏ
                </Button>
              </Dialog.Close>
              <Button type="submit" variant="primary" size="sm" isLoading={isSubmitting}>
                Gửi báo cáo
              </Button>
            </div>
          </form>
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  )
}
