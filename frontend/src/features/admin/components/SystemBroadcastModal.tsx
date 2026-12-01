import { Megaphone } from 'lucide-react'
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
import { useSendSystemBroadcastMutation } from '../hooks/useAdminReports'

interface SystemBroadcastModalProps {
  open: boolean
  onOpenChange: (open: boolean) => void
}

const MAX_TITLE = 150
const MAX_MESSAGE = 500

export function SystemBroadcastModal({ open, onOpenChange }: SystemBroadcastModalProps) {
  const [title, setTitle] = useState('')
  const [message, setMessage] = useState('')
  const broadcastMutation = useSendSystemBroadcastMutation()

  const trimmedTitle = title.trim()
  const trimmedMessage = message.trim()
  const isValid =
    trimmedTitle.length > 0 &&
    trimmedTitle.length <= MAX_TITLE &&
    trimmedMessage.length > 0 &&
    trimmedMessage.length <= MAX_MESSAGE

  function handleOpenChange(nextOpen: boolean) {
    if (!nextOpen && !broadcastMutation.isPending) {
      setTitle('')
      setMessage('')
    }
    onOpenChange(nextOpen)
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    if (!isValid || broadcastMutation.isPending) return

    await broadcastMutation.mutateAsync({
      title: trimmedTitle,
      message: trimmedMessage,
    })
    setTitle('')
    setMessage('')
    onOpenChange(false)
  }

  return (
    <Dialog open={open} onOpenChange={handleOpenChange}>
      <DialogContent className="max-w-lg">
        <DialogHeader>
          <DialogTitle>Phát sóng thông báo khẩn cấp</DialogTitle>
          <DialogDescription>
            Thông báo sẽ được đẩy tức thì qua SignalR tới toàn bộ người dùng đang trực tuyến trên
            NewsHub.
          </DialogDescription>
        </DialogHeader>

        <form onSubmit={(e) => void handleSubmit(e)} className="mt-4 space-y-4">
          <div className="space-y-1.5">
            <div className="flex items-center justify-between gap-2">
              <label
                htmlFor="broadcast-title"
                className="text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
              >
                Tiêu đề thông báo
              </label>
              <span className="text-[11px] tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
                {title.length}/{MAX_TITLE}
              </span>
            </div>
            <input
              id="broadcast-title"
              type="text"
              maxLength={MAX_TITLE}
              value={title}
              onChange={(e) => setTitle(e.target.value)}
              placeholder="Ví dụ: Bảo trì hệ thống định kỳ lúc 23:00 hôm nay"
              className="w-full h-10 rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-bg px-3 text-sm text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted/70 focus:outline-none focus:border-primary dark:focus:border-secondary transition-colors"
              required
            />
          </div>

          <div className="space-y-1.5">
            <div className="flex items-center justify-between gap-2">
              <label
                htmlFor="broadcast-message"
                className="text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
              >
                Nội dung chi tiết
              </label>
              <span className="text-[11px] tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
                {message.length}/{MAX_MESSAGE}
              </span>
            </div>
            <textarea
              id="broadcast-message"
              rows={4}
              maxLength={MAX_MESSAGE}
              value={message}
              onChange={(e) => setMessage(e.target.value)}
              placeholder="Nhập nội dung thông báo rõ ràng, ngắn gọn gửi tới toàn bộ độc giả và nhà báo..."
              className="w-full rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-bg px-3 py-2.5 text-sm text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted/70 focus:outline-none focus:border-primary dark:focus:border-secondary transition-colors resize-none"
              required
            />
          </div>

          <div className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg/70 p-3.5 space-y-1.5">
            <div className="flex items-center gap-2 text-xs font-semibold text-primary dark:text-secondary">
              <Megaphone size={14} strokeWidth={1.75} />
              <span>Xem trước thông báo hiển thị</span>
            </div>
            <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main wrap-break-word">
              {trimmedTitle || 'Tiêu đề thông báo sẽ xuất hiện tại đây'}
            </p>
            <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted leading-relaxed wrap-break-word">
              {trimmedMessage ||
                'Nội dung chi tiết của thông báo toàn hệ thống sẽ được hiển thị ngay trên hộp thông báo của người dùng.'}
            </p>
          </div>

          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={broadcastMutation.isPending}
              onClick={() => handleOpenChange(false)}
            >
              Hủy bỏ
            </Button>
            <Button
              type="submit"
              variant="primary"
              size="sm"
              isLoading={broadcastMutation.isPending}
              disabled={!isValid}
            >
              Gửi phát sóng ngay
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}
