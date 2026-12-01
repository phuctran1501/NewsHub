import { Megaphone } from 'lucide-react'
import { Button } from '@/components/common/Button'
import { Modal } from '@/components/common/Modal'
import type { SystemBroadcastPayload } from '@/types/notification'
import { formatRelativeTime } from '@/utils/date'

interface SystemBroadcastAlertModalProps {
  broadcast: SystemBroadcastPayload | null
  remainingCount?: number
  onDismiss: () => void
}

export function SystemBroadcastAlertModal({
  broadcast,
  remainingCount = 0,
  onDismiss,
}: SystemBroadcastAlertModalProps) {
  return (
    <Modal
      isOpen={Boolean(broadcast)}
      onClose={onDismiss}
      title={broadcast?.title ?? 'Thông báo khẩn cấp từ hệ thống'}
      description="Phát sóng trực tiếp từ Quản trị viên NewsHub"
      maxWidthClass="max-w-lg"
      footer={
        <div className="flex w-full items-center justify-between gap-3">
          <span className="text-xs text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
            {broadcast ? `Nhận ${formatRelativeTime(broadcast.receivedAt)}` : ''}
            {remainingCount > 0 ? ` · Còn ${remainingCount} thông báo tiếp theo` : ''}
          </span>
          <Button variant="primary" size="sm" onClick={onDismiss}>
            Đã hiểu
          </Button>
        </div>
      }
    >
      {broadcast && (
        <div className="space-y-4">
          <div className="flex items-start gap-3 rounded-xl border border-accent-crimson/30 bg-accent-crimson/5 dark:bg-accent-crimson/10 p-4">
            <Megaphone
              size={18}
              strokeWidth={1.75}
              aria-hidden="true"
              className="mt-0.5 shrink-0 text-accent-crimson"
            />
            <p className="text-sm leading-relaxed text-neutral-text-main dark:text-dark-text-main whitespace-pre-line">
              {broadcast.message}
            </p>
          </div>
        </div>
      )}
    </Modal>
  )
}
