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
import type { PendingCompanyAdminDto } from '@/types/admin'
import { useReviewCompanyStatusMutation } from '../hooks/useAdminCompanies'

interface ReviewCompanyModalProps {
  company: PendingCompanyAdminDto | null
  decision: 'Approved' | 'Rejected' | null
  onClose: () => void
  onSuccess?: () => void
}

const MAX_REASON = 1000

export function ReviewCompanyModal({
  company,
  decision,
  onClose,
  onSuccess,
}: ReviewCompanyModalProps) {
  const [rejectionReason, setRejectionReason] = useState('')
  const reviewMutation = useReviewCompanyStatusMutation()

  const isReject = decision === 'Rejected'
  const trimmedReason = rejectionReason.trim()
  const canSubmit = !isReject || (trimmedReason.length > 0 && trimmedReason.length <= MAX_REASON)

  function handleOpenChange(open: boolean) {
    if (!open && !reviewMutation.isPending) {
      setRejectionReason('')
      onClose()
    }
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    if (!company || !decision || !canSubmit || reviewMutation.isPending) return

    await reviewMutation.mutateAsync({
      companyId: company.id,
      payload: {
        status: decision,
        rejectionReason: isReject ? trimmedReason : null,
      },
    })
    setRejectionReason('')
    onSuccess?.()
    onClose()
  }

  return (
    <Dialog open={Boolean(company && decision)} onOpenChange={handleOpenChange}>
      <DialogContent className="max-w-lg">
        <DialogHeader>
          <DialogTitle>
            {isReject ? 'Từ chối hồ sơ thành lập Tòa soạn' : 'Phê duyệt hoạt động Tòa soạn'}
          </DialogTitle>
          <DialogDescription>
            {isReject
              ? 'Vui lòng nêu rõ lý do từ chối để nhà báo sáng lập có thể bổ sung hoặc điều chỉnh hồ sơ.'
              : 'Sau khi phê duyệt, tòa soạn sẽ được kích hoạt chính thức và nhà báo sáng lập trở thành Chủ sở hữu (Owner).'}
          </DialogDescription>
        </DialogHeader>

        {company && (
          <form onSubmit={(e) => void handleSubmit(e)} className="mt-4 space-y-4">
            <div className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg/70 p-3.5 space-y-1.5 text-xs">
              <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
                {company.name}
              </p>
              <div className="flex flex-wrap gap-x-4 gap-y-1 text-neutral-text-muted dark:text-dark-text-muted">
                <span>
                  Mã định danh:{' '}
                  <strong className="font-mono text-neutral-text-main dark:text-dark-text-main">
                    {company.code}
                  </strong>
                </span>
                <span>
                  Mã số thuế:{' '}
                  <strong className="font-mono text-neutral-text-main dark:text-dark-text-main">
                    {company.taxCode}
                  </strong>
                </span>
              </div>
              <p className="text-neutral-text-muted dark:text-dark-text-muted">
                Người sáng lập:{' '}
                <strong className="text-neutral-text-main dark:text-dark-text-main">
                  {company.ownerName}
                </strong>{' '}
                ({company.ownerEmail})
                {company.ownerPressCardNumber ? ` · Thẻ NB: ${company.ownerPressCardNumber}` : ''}
              </p>
            </div>

            {isReject && (
              <div className="space-y-1.5">
                <div className="flex items-center justify-between gap-2">
                  <label
                    htmlFor="company-rejection-reason"
                    className="text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
                  >
                    Lý do từ chối hồ sơ (bắt buộc)
                  </label>
                  <span className="text-[11px] tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
                    {rejectionReason.length}/{MAX_REASON}
                  </span>
                </div>
                <textarea
                  id="company-rejection-reason"
                  rows={4}
                  maxLength={MAX_REASON}
                  value={rejectionReason}
                  onChange={(e) => setRejectionReason(e.target.value)}
                  placeholder="Ví dụ: Mã số thuế không khớp với giấy phép hoạt động báo chí..."
                  className="w-full rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-bg px-3 py-2.5 text-sm text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted/70 focus:outline-none focus:border-primary dark:focus:border-secondary transition-colors resize-none"
                  required
                />
              </div>
            )}

            <DialogFooter>
              <Button
                type="button"
                variant="outline"
                size="sm"
                disabled={reviewMutation.isPending}
                onClick={() => handleOpenChange(false)}
              >
                Hủy bỏ
              </Button>
              <Button
                type="submit"
                variant="primary"
                size="sm"
                isLoading={reviewMutation.isPending}
                disabled={!canSubmit}
              >
                {isReject ? 'Xác nhận từ chối' : 'Xác nhận phê duyệt'}
              </Button>
            </DialogFooter>
          </form>
        )}
      </DialogContent>
    </Dialog>
  )
}
