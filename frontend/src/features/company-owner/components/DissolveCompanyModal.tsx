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

interface DissolveCompanyModalProps {
  open: boolean
  companyName: string
  companyCode: string
  isSubmitting: boolean
  onOpenChange: (open: boolean) => void
  onConfirm: () => void
}

export function DissolveCompanyModal({
  open,
  companyName,
  companyCode,
  isSubmitting,
  onOpenChange,
  onConfirm,
}: DissolveCompanyModalProps) {
  const [codeInput, setCodeInput] = useState('')

  const isCodeMatched = codeInput.trim() === companyCode

  function handleOpenChange(nextOpen: boolean) {
    if (!nextOpen) {
      setCodeInput('')
    }
    onOpenChange(nextOpen)
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    if (!isCodeMatched) return
    onConfirm()
  }

  return (
    <Dialog open={open} onOpenChange={handleOpenChange}>
      <DialogContent className="max-w-md">
        <form onSubmit={handleSubmit} className="space-y-4">
          <DialogHeader>
            <DialogTitle>Xác nhận giải thể Tòa soạn</DialogTitle>
            <DialogDescription>
              Hành động này sẽ đóng vĩnh viễn Tòa soạn <strong>{companyName}</strong> và hủy mọi
              lời mời hoặc đơn gia nhập đang chờ. Toàn bộ bài nháp của bạn sẽ được giải phóng về cá
              nhân.
            </DialogDescription>
          </DialogHeader>

          <div className="space-y-1.5">
            <label
              htmlFor="dissolve-code-input"
              className="block text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
            >
              Nhập chính xác Mã định danh 8 số{' '}
              <span className="font-mono px-1.5 py-0.5 rounded border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg">
                {companyCode}
              </span>{' '}
              để xác nhận
            </label>
            <input
              id="dissolve-code-input"
              type="text"
              value={codeInput}
              onChange={(event) => setCodeInput(event.target.value)}
              placeholder={companyCode}
              autoComplete="off"
              className="w-full h-9 rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-bg px-3 font-mono text-xs text-neutral-text-main dark:text-dark-text-main focus:outline-none focus:border-primary dark:focus:border-secondary"
            />
          </div>

          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={isSubmitting}
              onClick={() => handleOpenChange(false)}
            >
              Hủy
            </Button>
            <Button
              type="submit"
              variant="primary"
              size="sm"
              disabled={!isCodeMatched}
              isLoading={isSubmitting}
            >
              Giải thể vĩnh viễn
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}
