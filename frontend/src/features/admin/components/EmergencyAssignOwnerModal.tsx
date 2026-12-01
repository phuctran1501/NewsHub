import { Search } from 'lucide-react'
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
import { SelectDropdown } from '@/components/ui/select'
import { isCompanyOwnerRole } from '@/types/company'
import {
  useAdminCompanyMembersQuery,
  useAdminSearchApprovedCompaniesQuery,
  useEmergencyAssignOwnerMutation,
} from '../hooks/useAdminCompanies'

interface EmergencyAssignOwnerModalProps {
  open: boolean
  onOpenChange: (open: boolean) => void
}

const MAX_REASON = 1000

export function EmergencyAssignOwnerModal({
  open,
  onOpenChange,
}: EmergencyAssignOwnerModalProps) {
  const [companySearch, setCompanySearch] = useState('')
  const [selectedCompanyId, setSelectedCompanyId] = useState<string>('')
  const [selectedNewOwnerId, setSelectedNewOwnerId] = useState<string>('')
  const [reason, setReason] = useState('')

  const companiesQuery = useAdminSearchApprovedCompaniesQuery(companySearch, open)
  const membersQuery = useAdminCompanyMembersQuery(selectedCompanyId || null)
  const assignMutation = useEmergencyAssignOwnerMutation()

  const companies = companiesQuery.data?.data ?? []
  const members = membersQuery.data ?? []
  const currentOwner = members.find((m) => isCompanyOwnerRole(m.role))
  const eligibleMembers = members.filter((m) => !isCompanyOwnerRole(m.role))

  const trimmedReason = reason.trim()
  const canSubmit =
    Boolean(selectedCompanyId) &&
    Boolean(selectedNewOwnerId) &&
    trimmedReason.length > 0 &&
    trimmedReason.length <= MAX_REASON

  function resetForm() {
    setCompanySearch('')
    setSelectedCompanyId('')
    setSelectedNewOwnerId('')
    setReason('')
  }

  function handleOpenChange(nextOpen: boolean) {
    if (!nextOpen && !assignMutation.isPending) {
      resetForm()
    }
    onOpenChange(nextOpen)
  }

  function handleSelectCompany(companyId: string) {
    setSelectedCompanyId(companyId)
    setSelectedNewOwnerId('')
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    if (!canSubmit || assignMutation.isPending) return

    await assignMutation.mutateAsync({
      companyId: selectedCompanyId,
      payload: {
        newOwnerId: selectedNewOwnerId,
        reason: trimmedReason,
      },
    })
    resetForm()
    onOpenChange(false)
  }

  return (
    <Dialog open={open} onOpenChange={handleOpenChange}>
      <DialogContent className="max-w-lg">
        <DialogHeader>
          <DialogTitle>Chỉ định Chủ sở hữu thay thế khẩn cấp</DialogTitle>
          <DialogDescription>
            Chuyển giao quyền Chủ sở hữu (Owner) của tòa soạn sang một thành viên hiện tại trong
            trường hợp Owner cũ bị khóa tài khoản hoặc vi phạm nghiêm trọng.
          </DialogDescription>
        </DialogHeader>

        <form onSubmit={(e) => void handleSubmit(e)} className="mt-4 space-y-4">
          <div className="space-y-2">
            <label
              htmlFor="emergency-company-search"
              className="text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
            >
              1. Chọn Tòa soạn cần can thiệp
            </label>
            <div className="relative">
              <Search
                size={14}
                strokeWidth={1.75}
                className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-neutral-text-muted dark:text-dark-text-muted"
              />
              <input
                id="emergency-company-search"
                type="text"
                value={companySearch}
                onChange={(e) => setCompanySearch(e.target.value)}
                placeholder="Tìm theo tên tòa soạn hoặc mã 8 số..."
                className="w-full h-9 rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-bg pl-8 pr-3 text-xs text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted/70 focus:outline-none focus:border-primary dark:focus:border-secondary transition-colors"
              />
            </div>

            <SelectDropdown
              value={selectedCompanyId}
              onValueChange={handleSelectCompany}
              placeholder={
                companiesQuery.isLoading ? 'Đang tải danh sách tòa soạn...' : 'Chọn tòa soạn...'
              }
              ariaLabel="Chọn tòa soạn"
              className="w-full"
              disabled={companiesQuery.isLoading || companies.length === 0}
              options={companies.map((c) => ({
                value: c.id,
                label: `${c.name} (ID: ${c.code})`,
              }))}
            />
          </div>

          {selectedCompanyId && (
            <div className="space-y-2">
              <div className="flex items-center justify-between gap-2">
                <span className="text-xs font-semibold text-neutral-text-main dark:text-dark-text-main">
                  2. Chọn thành viên nhận quyền Owner mới
                </span>
                {currentOwner && (
                  <span className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                    Owner hiện tại: {currentOwner.fullName}
                  </span>
                )}
              </div>

              {membersQuery.isLoading ? (
                <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
                  Đang tải danh sách nhân sự tòa soạn...
                </p>
              ) : eligibleMembers.length === 0 ? (
                <div className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg/70 p-3 text-xs text-neutral-text-muted dark:text-dark-text-muted">
                  Tòa soạn này hiện chưa có thành viên (Member) nào khác ngoài Chủ sở hữu hiện tại
                  để chuyển giao quyền.
                </div>
              ) : (
                <SelectDropdown
                  value={selectedNewOwnerId}
                  onValueChange={setSelectedNewOwnerId}
                  placeholder="Chọn thành viên nâng lên làm Owner..."
                  ariaLabel="Chọn thành viên nhận quyền Owner mới"
                  className="w-full"
                  options={eligibleMembers.map((member) => ({
                    value: member.userId,
                    label: `${member.fullName} (${member.email})`,
                  }))}
                />
              )}
            </div>
          )}

          <div className="space-y-1.5">
            <div className="flex items-center justify-between gap-2">
              <label
                htmlFor="emergency-assign-reason"
                className="text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
              >
                3. Lý do can thiệp khẩn cấp (bắt buộc)
              </label>
              <span className="text-[11px] tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
                {reason.length}/{MAX_REASON}
              </span>
            </div>
            <textarea
              id="emergency-assign-reason"
              rows={3}
              maxLength={MAX_REASON}
              value={reason}
              onChange={(e) => setReason(e.target.value)}
              placeholder="Ví dụ: Owner cũ bị khóa tài khoản vĩnh viễn do vi phạm chính sách, chuyển quyền cho Phó tổng biên tập tiếp quản..."
              className="w-full rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-bg px-3 py-2 text-sm text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted/70 focus:outline-none focus:border-primary dark:focus:border-secondary transition-colors resize-none"
              required
            />
          </div>

          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={assignMutation.isPending}
              onClick={() => handleOpenChange(false)}
            >
              Hủy bỏ
            </Button>
            <Button
              type="submit"
              variant="primary"
              size="sm"
              isLoading={assignMutation.isPending}
              disabled={!canSubmit}
            >
              Xác nhận chuyển quyền Owner
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}
