import { Button } from '@/components/common/Button'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import type { CompanyMemberDto } from '@/types/company'

interface TransferOwnershipModalProps {
  open: boolean
  companyName: string
  targetMember: CompanyMemberDto | null
  isSubmitting: boolean
  onOpenChange: (open: boolean) => void
  onConfirm: () => void
}

export function TransferOwnershipModal({
  open,
  companyName,
  targetMember,
  isSubmitting,
  onOpenChange,
  onConfirm,
}: TransferOwnershipModalProps) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-md">
        <DialogHeader>
          <DialogTitle>Chuyển giao quyền Chủ sở hữu Tòa soạn</DialogTitle>
          <DialogDescription>
            Thao tác này có hiệu lực ngay lập tức và không thể tự hoàn tác.
          </DialogDescription>
        </DialogHeader>

        {targetMember && (
          <div className="space-y-3 text-xs text-neutral-text-muted dark:text-dark-text-muted">
            <div className="rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg p-3.5 space-y-1">
              <p className="text-neutral-text-main dark:text-dark-text-main">
                <span className="font-semibold">Tòa soạn:</span> {companyName}
              </p>
              <p className="text-neutral-text-main dark:text-dark-text-main">
                <span className="font-semibold">Chủ sở hữu mới:</span> {targetMember.fullName} (
                {targetMember.email})
              </p>
            </div>
            <p>
              Sau khi xác nhận, bạn sẽ trở thành <strong>Thành viên</strong> bình thường và không
              còn quyền duyệt bài, quản lý nhân sự hay giải thể Tòa soạn này.
            </p>
          </div>
        )}

        <DialogFooter>
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={isSubmitting}
            onClick={() => onOpenChange(false)}
          >
            Hủy
          </Button>
          <Button
            type="button"
            variant="primary"
            size="sm"
            isLoading={isSubmitting}
            onClick={onConfirm}
          >
            Xác nhận chuyển quyền
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
