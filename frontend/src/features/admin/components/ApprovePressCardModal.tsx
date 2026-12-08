import { Button } from '@/components/common/Button'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import type { AdminUserSummaryDto } from '@/types/admin'
import { useApprovePressCardMutation } from '../hooks/useAdminUsers'

interface ApprovePressCardModalProps {
  journalist: AdminUserSummaryDto | null
  onClose: () => void
}

export function ApprovePressCardModal({ journalist, onClose }: ApprovePressCardModalProps) {
  const approval = useApprovePressCardMutation()

  function handleApprove() {
    if (!journalist?.pressCardNumber) return

    approval.mutate(
      { userId: journalist.id, pressCardNumber: journalist.pressCardNumber },
      { onSuccess: onClose },
    )
  }

  return (
    <Dialog
      open={Boolean(journalist)}
      onOpenChange={(open) => {
        if (!open && !approval.isPending) onClose()
      }}
    >
      <DialogContent className="max-w-md">
        <DialogHeader>
          <DialogTitle>Duyệt thẻ nhà báo</DialogTitle>
          <DialogDescription>
            Đối chiếu số thẻ với giấy tờ của nhà báo trước khi cấp quyền xuất bản.
          </DialogDescription>
        </DialogHeader>
        {journalist && (
          <div className="rounded-xl border border-neutral-border p-3 text-sm dark:border-dark-border">
            <p className="font-semibold">{journalist.fullName}</p>
            <p className="text-neutral-text-muted dark:text-dark-text-muted">{journalist.email}</p>
            <p className="mt-2 font-mono">{journalist.pressCardNumber}</p>
          </div>
        )}
        <DialogFooter>
          <Button type="button" variant="outline" disabled={approval.isPending} onClick={onClose}>
            Hủy
          </Button>
          <Button type="button" isLoading={approval.isPending} onClick={handleApprove}>
            Xác nhận duyệt
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
