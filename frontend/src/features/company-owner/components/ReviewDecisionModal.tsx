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

interface ReviewDecisionModalProps {
  open: boolean
  mode: 'RequestChanges' | 'Reject'
  articleTitle: string
  isSubmitting: boolean
  onOpenChange: (open: boolean) => void
  onConfirm: (editorialNotes: string) => void
}

const MAX_NOTES_LENGTH = 1000

export function ReviewDecisionModal({
  open,
  mode,
  articleTitle,
  isSubmitting,
  onOpenChange,
  onConfirm,
}: ReviewDecisionModalProps) {
  const [notes, setNotes] = useState('')
  const [error, setError] = useState<string | null>(null)

  const isReject = mode === 'Reject'
  const trimmedLength = notes.trim().length

  function handleOpenChange(nextOpen: boolean) {
    if (!nextOpen) {
      setNotes('')
      setError(null)
    }
    onOpenChange(nextOpen)
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    const clean = notes.trim()
    if (!clean) {
      setError('Vui lòng nhập ghi chú biên tập rõ ràng trước khi xác nhận.')
      return
    }
    if (clean.length > MAX_NOTES_LENGTH) {
      setError(`Ghi chú biên tập không được vượt quá ${MAX_NOTES_LENGTH} ký tự.`)
      return
    }
    setError(null)
    onConfirm(clean)
  }

  return (
    <Dialog open={open} onOpenChange={handleOpenChange}>
      <DialogContent className="max-w-lg">
        <form onSubmit={handleSubmit} className="space-y-4">
          <DialogHeader>
            <DialogTitle>
              {isReject ? 'Từ chối đăng bài viết' : 'Yêu cầu phóng viên chỉnh sửa'}
            </DialogTitle>
            <DialogDescription>
              {isReject
                ? 'Bài viết sẽ chuyển sang trạng thái Bị từ chối và gửi lý do trực tiếp tới tác giả.'
                : 'Bài viết sẽ trả về Bản nháp để phóng viên chỉnh sửa theo góp ý của Ban biên tập.'}
            </DialogDescription>
          </DialogHeader>

          <div className="rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-3.5 py-2.5 text-xs text-neutral-text-main dark:text-dark-text-main">
            <span className="font-semibold">Bài viết:</span> {articleTitle}
          </div>

          <div className="space-y-1.5">
            <div className="flex items-center justify-between text-xs">
              <label
                htmlFor="editorial-notes-input"
                className="font-semibold text-neutral-text-main dark:text-dark-text-main"
              >
                {isReject ? 'Lý do từ chối đăng *' : 'Ghi chú yêu cầu chỉnh sửa *'}
              </label>
              <span className="tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
                {trimmedLength}/{MAX_NOTES_LENGTH}
              </span>
            </div>

            <textarea
              id="editorial-notes-input"
              rows={5}
              maxLength={MAX_NOTES_LENGTH}
              value={notes}
              onChange={(event) => {
                setNotes(event.target.value)
                if (error) setError(null)
              }}
              placeholder={
                isReject
                  ? 'Nêu rõ lý do bài viết không đáp ứng tiêu chuẩn biên tập hoặc trùng lặp nội dung...'
                  : 'Ghi rõ các đoạn cần bổ sung số liệu, kiểm chứng nguồn tin hoặc chỉnh sửa tiêu đề...'
              }
              className="w-full rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-bg px-3.5 py-2.5 text-sm text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted dark:placeholder:text-dark-text-muted focus:outline-none focus:border-primary dark:focus:border-secondary resize-y"
            />

            {error && <p className="text-xs font-medium text-accent-crimson">{error}</p>}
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
              variant={isReject ? 'primary' : 'secondary'}
              size="sm"
              isLoading={isSubmitting}
            >
              {isReject ? 'Xác nhận từ chối' : 'Gửi yêu cầu chỉnh sửa'}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}
