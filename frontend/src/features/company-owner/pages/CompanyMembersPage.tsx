import { useMemo, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { Badge } from '@/components/common/Badge'
import { Button } from '@/components/common/Button'
import { EmptyState } from '@/components/common/EmptyState'
import { Skeleton } from '@/components/common/Skeleton'
import { UserAvatar } from '@/components/common/UserAvatar'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { buttonVariants } from '@/components/ui/variants'
import { useMyCompanies } from '@/features/companies'
import { useAuth } from '@/hooks/useAuth'
import { ROUTES, buildCompanyProfilePath } from '@/routes/paths'
import { isCompanyOwnerRole, type CompanyMemberDto } from '@/types/company'
import { cn } from '@/utils/cn'
import { CompanyProfileEditorCard } from '../components/CompanyProfileEditorCard'
import { DissolveCompanyModal } from '../components/DissolveCompanyModal'
import { InviteJournalistPanel } from '../components/InviteJournalistPanel'
import { TransferOwnershipModal } from '../components/TransferOwnershipModal'
import {
  useCompanyJoinRequests,
  useCompanyMembers,
  useDissolveCompany,
  useRemoveCompanyMember,
  useRespondToJoinRequest,
  useTransferOwnership,
} from '../hooks/useCompanyMembers'

type MembersTabKey = 'members' | 'join-requests'

function formatDate(value: string): string {
  const date = new Date(value)
  if (Number.isNaN(date.getTime())) return ''
  return date.toLocaleDateString('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  })
}

export function CompanyMembersPage() {
  const { id: companyId } = useParams<{ id: string }>()
  const navigate = useNavigate()
  const { roleName } = useAuth()

  const [activeTab, setActiveTab] = useState<MembersTabKey>('members')
  const [memberToRemove, setMemberToRemove] = useState<CompanyMemberDto | null>(null)
  const [memberToTransfer, setMemberToTransfer] = useState<CompanyMemberDto | null>(null)
  const [isDissolveOpen, setIsDissolveOpen] = useState(false)

  const { data: myCompanies = [], isLoading: isLoadingCompanies } = useMyCompanies()
  const currentCompany = useMemo(
    () => myCompanies.find((c) => c.id === companyId) ?? null,
    [myCompanies, companyId],
  )
  const isOwner = currentCompany ? isCompanyOwnerRole(currentCompany.role) : false

  const {
    data: members = [],
    isLoading: isLoadingMembers,
    isError: isMembersError,
    refetch: refetchMembers,
  } = useCompanyMembers(isOwner ? companyId : undefined)

  const {
    data: joinRequests = [],
    isLoading: isLoadingRequests,
    isError: isRequestsError,
    refetch: refetchRequests,
  } = useCompanyJoinRequests(isOwner ? companyId : undefined)

  const respondJoinMutation = useRespondToJoinRequest()
  const removeMemberMutation = useRemoveCompanyMember()
  const transferMutation = useTransferOwnership()
  const dissolveMutation = useDissolveCompany()

  if (roleName !== 'Journalist') {
    return (
      <EmptyState
        title="Không gian dành riêng cho Chủ Tòa soạn"
        description="Tính năng quản lý nhân sự Tòa soạn chỉ áp dụng cho tài khoản Nhà báo."
      />
    )
  }

  if (isLoadingCompanies) {
    return (
      <div className="space-y-4">
        <Skeleton className="h-10 w-80" />
        <Skeleton className="h-44 rounded-xl" />
        <Skeleton className="h-72 rounded-xl" />
      </div>
    )
  }

  if (!companyId || !currentCompany || !isOwner) {
    return (
      <EmptyState
        title="Bạn không có quyền quản lý nhân sự Tòa soạn này"
        description="Chỉ Chủ sở hữu Tòa soạn (Owner) mới được truy cập trang quản lý thành viên, đơn xin gia nhập và giải thể Tòa soạn."
        actionLabel="Quay lại Không gian Tòa soạn"
        onAction={() => navigate(ROUTES.CMS.COMPANIES)}
      />
    )
  }

  const canDissolve = !isLoadingMembers && members.length === 1

  function handleConfirmRemove() {
    if (!companyId || !memberToRemove) return
    removeMemberMutation.mutate(
      { companyId, userId: memberToRemove.userId },
      {
        onSuccess: () => setMemberToRemove(null),
      },
    )
  }

  function handleConfirmTransfer() {
    if (!companyId || !memberToTransfer) return
    transferMutation.mutate(
      { companyId, newOwnerId: memberToTransfer.userId },
      {
        onSuccess: () => {
          setMemberToTransfer(null)
          navigate(ROUTES.CMS.COMPANIES)
        },
      },
    )
  }

  function handleConfirmDissolve() {
    if (!companyId) return
    dissolveMutation.mutate(companyId, {
      onSuccess: () => {
        setIsDissolveOpen(false)
        navigate(ROUTES.CMS.COMPANIES)
      },
    })
  }

  return (
    <div className="space-y-5">
      {/* Header */}
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="space-y-1">
          <div className="flex flex-wrap items-center gap-2 text-xs text-neutral-text-muted dark:text-dark-text-muted">
            <Link
              to={ROUTES.CMS.COMPANIES}
              className="hover:text-primary dark:hover:text-secondary hover:underline"
            >
              Kết nối Tòa soạn
            </Link>
            <span aria-hidden="true">/</span>
            <span className="font-semibold text-neutral-text-main dark:text-dark-text-main">
              {currentCompany.name}
            </span>
            <span className="font-mono text-[11px] px-1.5 py-0.5 rounded border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface text-neutral-text-main dark:text-dark-text-main">
              {currentCompany.code}
            </span>
          </div>
          <h1 className="text-xl font-bold tracking-tight text-neutral-text-main dark:text-dark-text-main">
            Quản Lý Nhân Sự & Mời Phóng Viên
          </h1>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <Link
            to={`${ROUTES.CMS.REVIEW}?companyId=${encodeURIComponent(currentCompany.id)}`}
            className={buttonVariants({ variant: 'outline', size: 'sm' })}
          >
            Bảng duyệt bài
          </Link>
          <Link
            to={buildCompanyProfilePath(currentCompany.code)}
            className={buttonVariants({ variant: 'secondary', size: 'sm' })}
          >
            Hồ sơ công khai
          </Link>
        </div>
      </div>

      {/* Company Avatar (react-easy-crop) & Address Editor */}
      <CompanyProfileEditorCard key={currentCompany.id} company={currentCompany} />

      {/* 2-Step Invitation Panel */}
      <InviteJournalistPanel companyId={currentCompany.id} />

      {/* Members & Join Requests Tabs */}
      <section className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface overflow-hidden">
        <div
          role="tablist"
          aria-label="Danh sách nhân sự và đơn xin gia nhập"
          className="flex flex-wrap items-center gap-1.5 px-4 py-3 border-b border-neutral-border dark:border-dark-border bg-neutral-bg/60 dark:bg-dark-bg/60"
        >
          <button
            type="button"
            role="tab"
            aria-selected={activeTab === 'members'}
            onClick={() => setActiveTab('members')}
            className={cn(
              'px-3 py-1.5 rounded-[10px] text-xs font-semibold transition-colors cursor-pointer',
              activeTab === 'members'
                ? 'bg-primary text-white'
                : 'text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main hover:bg-neutral-surface dark:hover:bg-dark-surface',
            )}
          >
            Nhân sự hiện tại ({members.length})
          </button>

          <button
            type="button"
            role="tab"
            aria-selected={activeTab === 'join-requests'}
            onClick={() => setActiveTab('join-requests')}
            className={cn(
              'px-3 py-1.5 rounded-[10px] text-xs font-semibold transition-colors cursor-pointer',
              activeTab === 'join-requests'
                ? 'bg-primary text-white'
                : 'text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main hover:bg-neutral-surface dark:hover:bg-dark-surface',
            )}
          >
            Đơn xin gia nhập ({joinRequests.length})
          </button>
        </div>

        {/* TAB 1: MEMBERS */}
        {activeTab === 'members' && (
          <div>
            {isLoadingMembers ? (
              <div className="p-5 space-y-3">
                <Skeleton className="h-12 w-full rounded-lg" />
                <Skeleton className="h-12 w-full rounded-lg" />
              </div>
            ) : isMembersError ? (
              <div className="p-5">
                <EmptyState
                  title="Không thể tải danh sách nhân sự"
                  description="Vui lòng thử tải lại danh sách thành viên của Tòa soạn."
                  actionLabel="Thử lại"
                  onAction={() => void refetchMembers()}
                />
              </div>
            ) : members.length === 0 ? (
              <div className="p-5">
                <EmptyState
                  title="Chưa có thành viên nào"
                  description="Hãy sử dụng khung Mời phóng viên ở trên để chiêu mộ nhân sự."
                />
              </div>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-left border-collapse text-xs">
                  <thead>
                    <tr className="border-b border-neutral-border dark:border-dark-border bg-neutral-bg/50 dark:bg-dark-bg/50 text-[11px] uppercase tracking-wider text-neutral-text-muted dark:text-dark-text-muted">
                      <th className="py-3 px-4 font-semibold">Phóng viên</th>
                      <th className="py-3 px-4 font-semibold">Số thẻ Nhà báo</th>
                      <th className="py-3 px-4 font-semibold">Vai trò</th>
                      <th className="py-3 px-4 font-semibold">Bài đã xuất bản</th>
                      <th className="py-3 px-4 font-semibold">Ngày gia nhập</th>
                      <th className="py-3 px-4 font-semibold text-right">Thao tác</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-neutral-border dark:divide-dark-border">
                    {members.map((member) => {
                      const memberIsOwner = isCompanyOwnerRole(member.role)
                      return (
                        <tr
                          key={member.userId}
                          className="hover:bg-neutral-bg/40 dark:hover:bg-dark-bg/40 transition-colors"
                        >
                          <td className="py-3.5 px-4">
                            <div className="flex items-center gap-2.5 min-w-0">
                              <UserAvatar
                                fullName={member.fullName}
                                avatarUrl={member.avatarUrl}
                                size="sm"
                              />
                              <div className="min-w-0">
                                <p className="font-semibold text-neutral-text-main dark:text-dark-text-main truncate">
                                  {member.fullName}
                                </p>
                                <p className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted truncate">
                                  {member.email}
                                </p>
                              </div>
                            </div>
                          </td>
                          <td className="py-3.5 px-4">
                            <span className="font-mono text-[11px] px-2 py-0.5 rounded border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg text-neutral-text-main dark:text-dark-text-main">
                              {member.pressCardNumber ?? '—'}
                            </span>
                          </td>
                          <td className="py-3.5 px-4">
                            <Badge variant={memberIsOwner ? 'published' : 'category'}>
                              {memberIsOwner ? 'Chủ sở hữu' : 'Thành viên'}
                            </Badge>
                          </td>
                          <td className="py-3.5 px-4 font-semibold tabular-nums text-neutral-text-main dark:text-dark-text-main">
                            {member.publishedArticlesCount}
                          </td>
                          <td className="py-3.5 px-4 text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
                            {formatDate(member.joinedAt)}
                          </td>
                          <td className="py-3.5 px-4 text-right">
                            {memberIsOwner ? (
                              <span className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                                Quản trị cao nhất
                              </span>
                            ) : (
                              <div className="inline-flex items-center gap-1.5">
                                <Button
                                  type="button"
                                  variant="secondary"
                                  size="sm"
                                  onClick={() => setMemberToTransfer(member)}
                                >
                                  Chuyển quyền Owner
                                </Button>
                                <Button
                                  type="button"
                                  variant="outline"
                                  size="sm"
                                  onClick={() => setMemberToRemove(member)}
                                >
                                  Xóa khỏi Tòa soạn
                                </Button>
                              </div>
                            )}
                          </td>
                        </tr>
                      )
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        )}

        {/* TAB 2: JOIN REQUESTS */}
        {activeTab === 'join-requests' && (
          <div className="p-5">
            {isLoadingRequests ? (
              <div className="space-y-3">
                <Skeleton className="h-16 w-full rounded-xl" />
                <Skeleton className="h-16 w-full rounded-xl" />
              </div>
            ) : isRequestsError ? (
              <EmptyState
                title="Không thể tải đơn xin gia nhập"
                description="Vui lòng thử tải lại danh sách đơn đăng ký."
                actionLabel="Thử lại"
                onAction={() => void refetchRequests()}
              />
            ) : joinRequests.length === 0 ? (
              <EmptyState
                title="Không có đơn xin gia nhập nào đang chờ"
                description="Khi phóng viên bên ngoài gửi yêu cầu gia nhập Tòa soạn, đơn sẽ hiển thị tại đây để xét duyệt."
              />
            ) : (
              <div className="divide-y divide-neutral-border dark:divide-dark-border rounded-xl border border-neutral-border dark:border-dark-border overflow-hidden">
                {joinRequests.map((req) => {
                  const isMutatingThis =
                    respondJoinMutation.isPending &&
                    respondJoinMutation.variables?.requestId === req.id

                  return (
                    <div
                      key={req.id}
                      className="flex flex-wrap items-center justify-between gap-3 p-4 bg-neutral-surface dark:bg-dark-surface"
                    >
                      <div className="space-y-1 min-w-0">
                        <p className="text-sm font-bold text-neutral-text-main dark:text-dark-text-main">
                          {req.journalistName}
                        </p>
                        <div className="flex flex-wrap items-center gap-2 text-xs text-neutral-text-muted dark:text-dark-text-muted">
                          <span>{req.journalistEmail}</span>
                          <span>·</span>
                          <span className="font-mono text-[11px]">
                            Thẻ: {req.pressCardNumber ?? 'Chưa cập nhật'}
                          </span>
                          <span>·</span>
                          <span className="tabular-nums">Gửi ngày {formatDate(req.createdAt)}</span>
                        </div>
                      </div>

                      <div className="flex items-center gap-2 shrink-0">
                        <Button
                          type="button"
                          variant="outline"
                          size="sm"
                          disabled={respondJoinMutation.isPending}
                          isLoading={
                            isMutatingThis && respondJoinMutation.variables?.approve === false
                          }
                          onClick={() =>
                            respondJoinMutation.mutate({
                              companyId: currentCompany.id,
                              requestId: req.id,
                              approve: false,
                            })
                          }
                        >
                          Từ chối
                        </Button>
                        <Button
                          type="button"
                          variant="primary"
                          size="sm"
                          disabled={respondJoinMutation.isPending}
                          isLoading={
                            isMutatingThis && respondJoinMutation.variables?.approve === true
                          }
                          onClick={() =>
                            respondJoinMutation.mutate({
                              companyId: currentCompany.id,
                              requestId: req.id,
                              approve: true,
                            })
                          }
                        >
                          Duyệt đơn
                        </Button>
                      </div>
                    </div>
                  )
                })}
              </div>
            )}
          </div>
        )}
      </section>

      {/* Dissolve Company Section */}
      <section className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 flex flex-wrap items-center justify-between gap-4">
        <div className="space-y-1 max-w-2xl">
          <h2 className="text-sm font-bold text-neutral-text-main dark:text-dark-text-main">
            Giải thể Tòa soạn
          </h2>
          <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
            {canDissolve
              ? 'Tòa soạn hiện chỉ còn duy nhất bạn là Chủ sở hữu. Bạn có thể giải thể Tòa soạn nếu không còn nhu cầu vận hành.'
              : `Chức năng giải thể chỉ mở khóa khi Tòa soạn chỉ còn duy nhất 1 mình Chủ sở hữu (hiện có ${members.length} thành viên). Hãy chuyển giao quyền Owner hoặc xóa các thành viên khác trước.`}
          </p>
        </div>

        <Button
          type="button"
          variant="outline"
          size="sm"
          disabled={!canDissolve}
          onClick={() => setIsDissolveOpen(true)}
        >
          Giải thể Tòa soạn
        </Button>
      </section>

      {/* Remove Member Confirmation Dialog */}
      <Dialog
        open={Boolean(memberToRemove)}
        onOpenChange={(open) => {
          if (!open) setMemberToRemove(null)
        }}
      >
        <DialogContent className="max-w-md">
          <DialogHeader>
            <DialogTitle>Xóa thành viên khỏi Tòa soạn</DialogTitle>
            <DialogDescription>
              Bạn có chắc chắn muốn xóa phóng viên{' '}
              <strong>{memberToRemove?.fullName}</strong> khỏi {currentCompany.name}? Các bài nháp
              và bài chờ duyệt của phóng viên này sẽ được chuyển về tài khoản cá nhân; các bài đã
              xuất bản vẫn thuộc Tòa soạn.
            </DialogDescription>
          </DialogHeader>
          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={removeMemberMutation.isPending}
              onClick={() => setMemberToRemove(null)}
            >
              Hủy
            </Button>
            <Button
              type="button"
              variant="primary"
              size="sm"
              isLoading={removeMemberMutation.isPending}
              onClick={handleConfirmRemove}
            >
              Xác nhận xóa
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      {/* Transfer Ownership Modal */}
      <TransferOwnershipModal
        open={Boolean(memberToTransfer)}
        companyName={currentCompany.name}
        targetMember={memberToTransfer}
        isSubmitting={transferMutation.isPending}
        onOpenChange={(open) => {
          if (!open) setMemberToTransfer(null)
        }}
        onConfirm={handleConfirmTransfer}
      />

      {/* Dissolve Company Modal */}
      <DissolveCompanyModal
        open={isDissolveOpen}
        companyName={currentCompany.name}
        companyCode={currentCompany.code}
        isSubmitting={dissolveMutation.isPending}
        onOpenChange={setIsDissolveOpen}
        onConfirm={handleConfirmDissolve}
      />
    </div>
  )
}
