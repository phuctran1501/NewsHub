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
import type { AdminUserSummaryDto } from '@/types/admin'
import { useToggleUserStatusMutation } from '../hooks/useAdminUsers'

interface ToggleUserStatusModalProps {
  user: AdminUserSummaryDto | null
  onClose: () => void
}

const MAX_LOCK_REASON = 500

export function ToggleUserStatusModal({ user, onClose }: ToggleUserStatusModalProps) {
  const [lockReason, setLockReason] = useState('')
  const toggleMutation = useToggleUserStatusMutation()

  const willLock = Boolean(user?.isActive)

  function handleOpenChange(open: boolean) {
    if (!open && !toggleMutation.isPending) {
      setLockReason('')
      onClose()
    }
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    if (!user || toggleMutation.isPending) return

    await toggleMutation.mutateAsync({
      userId: user.id,
      payload: {
        isActive: !user.isActive,
        lockReason: willLock ? lockReason.trim() || null : null,
      },
    })
    setLockReason('')
    onClose()
  }

  return (
    <Dialog open={Boolean(user)} onOpenChange={handleOpenChange}>
      <DialogContent className="max-w-md">
        <DialogHeader>
          <DialogTitle>
            {willLock ? 'Khóa tài khoản người dùng' : 'Mở khóa tài khoản người dùng'}
          </DialogTitle>
          <DialogDescription>
            {willLock
              ? 'Hệ thống sẽ lập tức thu hồi toàn bộ Refresh Token đang hoạt động và cưỡng bức đăng xuất tài khoản này khỏi mọi thiết bị.'
              : 'Tài khoản sẽ được khôi phục quyền đăng nhập và tiếp tục sử dụng NewsHub bình thường.'}
          </DialogDescription>
        </DialogHeader>

        {user && (
          <form onSubmit={(e) => void handleSubmit(e)} className="mt-4 space-y-4">
            <div className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg/70 p-3.5 text-xs space-y-1">
              <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
                {user.fullName}
              </p>
              <p className="text-neutral-text-muted dark:text-dark-text-muted">{user.email}</p>
              {user.pressCardNumber && (
                <p className="font-mono text-neutral-text-muted dark:text-dark-text-muted">
                  Thẻ nhà báo: {user.pressCardNumber}
                </p>
              )}
            </div>

            {willLock && (
              <div className="space-y-1.5">
                <div className="flex items-center justify-between gap-2">
                  <label
                    htmlFor="user-lock-reason"
                    className="text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
                  >
                    Lý do khóa tài khoản (tùy chọn)
                  </label>
                  <span className="text-[11px] tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
                    {lockReason.length}/{MAX_LOCK_REASON}
                  </span>
                </div>
                <textarea
                  id="user-lock-reason"
                  rows={3}
                  maxLength={MAX_LOCK_REASON}
                  value={lockReason}
                  onChange={(e) => setLockReason(e.target.value)}
                  placeholder="Ví dụ: Vi phạm điều khoản cộng đồng hoặc phát tán thông tin sai sự thật..."
                  className="w-full rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-bg px-3 py-2 text-sm text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted/70 focus:outline-none focus:border-primary dark:focus:border-secondary transition-colors resize-none"
                />
              </div>
            )}

            <DialogFooter>
              <Button
                type="button"
                variant="outline"
                size="sm"
                disabled={toggleMutation.isPending}
                onClick={() => handleOpenChange(false)}
              >
                Hủy bỏ
              </Button>
              <Button
                type="submit"
                variant={willLock ? 'primary' : 'secondary'}
                size="sm"
                isLoading={toggleMutation.isPending}
              >
                {willLock ? 'Xác nhận khóa tài khoản' : 'Xác nhận mở khóa'}
              </Button>
            </DialogFooter>
          </form>
        )}
      </DialogContent>
    </Dialog>
  )
}
