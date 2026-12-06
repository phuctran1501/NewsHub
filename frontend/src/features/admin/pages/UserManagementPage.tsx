import { ChevronLeft, ChevronRight, Search, UserCog } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Button } from '@/components/common/Button'
import { UserAvatar } from '@/components/common/UserAvatar'
import { SelectDropdown } from '@/components/ui/select'
import { useAuth } from '@/hooks/useAuth'
import type { AdminUserSummaryDto } from '@/types/admin'
import { resolveUserRoleName, type UserRoleName } from '@/types/auth'
import { ApprovePressCardModal } from '../components/ApprovePressCardModal'
import { EmergencyAssignOwnerModal } from '../components/EmergencyAssignOwnerModal'
import { ToggleUserStatusModal } from '../components/ToggleUserStatusModal'
import { useAdminUsersQuery } from '../hooks/useAdminUsers'

const ROLE_OPTIONS = [
  { value: 'ALL', label: 'Tất cả vai trò' },
  { value: 'User', label: 'Độc giả (User)' },
  { value: 'Journalist', label: 'Nhà báo (Journalist)' },
  { value: 'Admin', label: 'Quản trị viên (Admin)' },
] as const

const STATUS_OPTIONS = [
  { value: 'ALL', label: 'Tất cả trạng thái' },
  { value: 'ACTIVE', label: 'Đang hoạt động' },
  { value: 'LOCKED', label: 'Đã khóa' },
] as const

function getRoleLabel(roleName: UserRoleName): string {
  switch (roleName) {
    case 'Admin':
      return 'Quản trị viên'
    case 'Journalist':
      return 'Nhà báo'
    default:
      return 'Độc giả'
  }
}

function formatDate(dateString: string): string {
  return new Intl.DateTimeFormat('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  }).format(new Date(dateString))
}

export function UserManagementPage() {
  const { user: currentUser } = useAuth()
  const [pageNumber, setPageNumber] = useState(1)
  const [searchInput, setSearchInput] = useState('')
  const [debouncedSearch, setDebouncedSearch] = useState('')
  const [roleFilter, setRoleFilter] = useState<string>('ALL')
  const [statusFilter, setStatusFilter] = useState<string>('ALL')
  const [targetUser, setTargetUser] = useState<AdminUserSummaryDto | null>(null)
  const [journalistToApprove, setJournalistToApprove] = useState<AdminUserSummaryDto | null>(null)
  const [isAssignOwnerOpen, setIsAssignOwnerOpen] = useState(false)

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setDebouncedSearch(searchInput)
    }, 300)
    return () => window.clearTimeout(timer)
  }, [searchInput])

  const usersQuery = useAdminUsersQuery({
    pageNumber,
    pageSize: 10,
    role: roleFilter === 'ALL' ? '' : (roleFilter as UserRoleName),
    isActive: statusFilter === 'ALL' ? null : statusFilter === 'ACTIVE',
    searchTerm: debouncedSearch,
  })

  const items = usersQuery.data?.data ?? []
  const meta = usersQuery.data?.meta

  function handleSearchChange(value: string) {
    setSearchInput(value)
    setPageNumber(1)
  }

  function handleRoleChange(value: string) {
    setRoleFilter(value)
    setPageNumber(1)
  }

  function handleStatusChange(value: string) {
    setStatusFilter(value)
    setPageNumber(1)
  }

  return (
    <div className="space-y-4">
      <div className="flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between">
        <div className="flex flex-1 flex-wrap items-center gap-2.5">
          <div className="relative flex-1 min-w-55 max-w-sm">
            <Search
              size={14}
              strokeWidth={1.75}
              className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-neutral-text-muted dark:text-dark-text-muted"
            />
            <input
              type="text"
              value={searchInput}
              onChange={(e) => handleSearchChange(e.target.value)}
              placeholder="Tìm theo họ tên hoặc email..."
              aria-label="Tìm kiếm người dùng theo họ tên hoặc email"
              className="w-full h-9 rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface pl-8 pr-3 text-xs text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted/70 focus:outline-none focus:border-primary dark:focus:border-secondary transition-colors"
            />
          </div>

          <SelectDropdown
            value={roleFilter}
            options={ROLE_OPTIONS}
            onValueChange={handleRoleChange}
            ariaLabel="Lọc theo vai trò"
            className="min-w-41.25"
          />

          <SelectDropdown
            value={statusFilter}
            options={STATUS_OPTIONS}
            onValueChange={handleStatusChange}
            ariaLabel="Lọc theo trạng thái tài khoản"
            className="min-w-38.75"
          />
        </div>

        <Button
          type="button"
          variant="secondary"
          size="sm"
          onClick={() => setIsAssignOwnerOpen(true)}
          className="gap-2 self-start lg:self-auto"
        >
          <UserCog size={15} strokeWidth={1.75} />
          <span>Chỉ định Owner khẩn cấp</span>
        </Button>
      </div>

      <div className="overflow-hidden rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface">
        {usersQuery.isLoading ? (
          <div className="p-6 space-y-3">
            {[1, 2, 3, 4].map((row) => (
              <div
                key={row}
                className="h-14 rounded-xl bg-neutral-bg dark:bg-dark-border/50 animate-pulse"
              />
            ))}
          </div>
        ) : usersQuery.isError ? (
          <div className="p-8 text-center space-y-3">
            <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              Không thể tải danh sách người dùng hệ thống.
            </p>
            <Button
              type="button"
              variant="secondary"
              size="sm"
              onClick={() => void usersQuery.refetch()}
            >
              Thử lại
            </Button>
          </div>
        ) : items.length === 0 ? (
          <div className="p-12 text-center space-y-1.5">
            <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              Không tìm thấy người dùng phù hợp
            </p>
            <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
              Hãy thử thay đổi từ khóa tìm kiếm hoặc điều chỉnh lại bộ lọc vai trò, trạng thái.
            </p>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs">
              <thead className="border-b border-neutral-border dark:border-dark-border bg-neutral-bg/70 dark:bg-dark-bg/60 text-neutral-text-muted dark:text-dark-text-muted">
                <tr>
                  <th className="px-4 py-3 font-semibold">Người dùng</th>
                  <th className="px-4 py-3 font-semibold">Vai trò &amp; Thẻ nhà báo</th>
                  <th className="px-4 py-3 font-semibold">Trạng thái</th>
                  <th className="px-4 py-3 font-semibold">Ngày tham gia</th>
                  <th className="px-4 py-3 font-semibold text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-neutral-border dark:divide-dark-border">
                {items.map((item) => {
                  const roleName = resolveUserRoleName(item.role)
                  const isCurrentAdmin = currentUser?.id === item.id

                  return (
                    <tr
                      key={item.id}
                      className="hover:bg-neutral-bg/50 dark:hover:bg-dark-border/25 transition-colors"
                    >
                      <td className="px-4 py-3.5 align-middle">
                        <div className="flex items-center gap-3 min-w-0">
                          <UserAvatar
                            fullName={item.fullName}
                            avatarUrl={item.avatarUrl}
                            size="sm"
                          />
                          <div className="min-w-0">
                            <p className="truncate text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
                              {item.fullName}
                            </p>
                            <p className="truncate text-xs text-neutral-text-muted dark:text-dark-text-muted">
                              {item.email}
                            </p>
                          </div>
                        </div>
                      </td>

                      <td className="px-4 py-3.5 align-middle">
                        <span className="inline-flex rounded-full border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-2.5 py-0.5 text-[11px] font-semibold text-neutral-text-main dark:text-dark-text-main">
                          {getRoleLabel(roleName)}
                        </span>
                        {item.pressCardNumber && (
                          <p className="mt-1 font-mono text-[11px] text-primary dark:text-secondary">
                            {item.pressCardNumber}
                          </p>
                        )}
                        {roleName === 'Journalist' && (
                          <p className="mt-1 text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                            {item.isPressCardVerified ? 'Đã duyệt thẻ' : 'Chưa duyệt thẻ'}
                          </p>
                        )}
                      </td>

                      <td className="px-4 py-3.5 align-middle">
                        <span
                          className={
                            item.isActive
                              ? 'inline-flex rounded-full bg-emerald-50 dark:bg-emerald-950/50 border border-emerald-200 dark:border-emerald-800/60 px-2.5 py-0.5 text-[11px] font-semibold text-emerald-700 dark:text-emerald-300'
                              : 'inline-flex rounded-full bg-rose-50 dark:bg-rose-950/50 border border-rose-200 dark:border-rose-800/60 px-2.5 py-0.5 text-[11px] font-semibold text-rose-700 dark:text-rose-300'
                          }
                        >
                          {item.isActive ? 'Đang hoạt động' : 'Đã khóa'}
                        </span>
                      </td>

                      <td className="px-4 py-3.5 align-middle tabular-nums text-neutral-text-muted dark:text-dark-text-muted whitespace-nowrap">
                        {formatDate(item.createdAt)}
                      </td>

                      <td className="px-4 py-3.5 align-middle text-right whitespace-nowrap">
                        {roleName === 'Journalist' && item.pressCardNumber && !item.isPressCardVerified && (
                          <Button
                            type="button"
                            variant="outline"
                            size="sm"
                            className="mr-2"
                            onClick={() => setJournalistToApprove(item)}
                          >
                            Duyệt thẻ
                          </Button>
                        )}
                        {isCurrentAdmin ? (
                          <span className="text-[11px] font-medium text-neutral-text-muted dark:text-dark-text-muted">
                            Tài khoản hiện tại
                          </span>
                        ) : (
                          <Button
                            type="button"
                            variant={item.isActive ? 'outline' : 'secondary'}
                            size="sm"
                            onClick={() => setTargetUser(item)}
                          >
                            {item.isActive ? 'Khóa tài khoản' : 'Mở khóa'}
                          </Button>
                        )}
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        )}

        {meta && (
          <div className="flex items-center justify-between border-t border-neutral-border dark:border-dark-border px-4 py-3 text-xs">
            <span className="tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
              Tổng {meta.totalCount} tài khoản · Trang {meta.pageNumber} /{' '}
              {Math.max(meta.totalPages, 1)}
            </span>
            {meta.totalPages > 1 && (
              <div className="inline-flex items-center gap-2">
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  disabled={!meta.hasPreviousPage}
                  onClick={() => setPageNumber((p) => Math.max(1, p - 1))}
                  className="gap-1"
                >
                  <ChevronLeft size={14} strokeWidth={1.75} />
                  <span>Trước</span>
                </Button>
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  disabled={!meta.hasNextPage}
                  onClick={() => setPageNumber((p) => p + 1)}
                  className="gap-1"
                >
                  <span>Sau</span>
                  <ChevronRight size={14} strokeWidth={1.75} />
                </Button>
              </div>
            )}
          </div>
        )}
      </div>

      <ToggleUserStatusModal user={targetUser} onClose={() => setTargetUser(null)} />
      <ApprovePressCardModal journalist={journalistToApprove} onClose={() => setJournalistToApprove(null)} />
      <EmergencyAssignOwnerModal
        open={isAssignOwnerOpen}
        onOpenChange={setIsAssignOwnerOpen}
      />
    </div>
  )
}
