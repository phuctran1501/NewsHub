import { Search } from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { Badge } from '@/components/common/Badge'
import { Button } from '@/components/common/Button'
import { UserAvatar } from '@/components/common/UserAvatar'
import { toAppClientError } from '@/services/apiClient'
import type { JournalistSearchResultDto } from '@/types/company'
import { useInviteJournalist, useSearchJournalistByEmail } from '../hooks/useCompanyMembers'

interface InviteJournalistPanelProps {
  companyId: string
}

const MAX_COMPANIES = 5

export function InviteJournalistPanel({ companyId }: InviteJournalistPanelProps) {
  const [emailInput, setEmailInput] = useState('')
  const [foundJournalist, setFoundJournalist] = useState<JournalistSearchResultDto | null>(null)
  const [searchError, setSearchError] = useState<string | null>(null)
  const [invitedUserIds, setInvitedUserIds] = useState<Set<string>>(() => new Set())

  const searchMutation = useSearchJournalistByEmail()
  const inviteMutation = useInviteJournalist()

  function handleSearch(event: FormEvent) {
    event.preventDefault()
    const cleanEmail = emailInput.trim()
    if (!cleanEmail) {
      setSearchError('Vui lòng nhập địa chỉ email của nhà báo cần tìm.')
      return
    }
    setSearchError(null)
    setFoundJournalist(null)

    searchMutation.mutate(
      { companyId, email: cleanEmail },
      {
        onSuccess: (data) => {
          setFoundJournalist(data)
        },
        onError: (error) => {
          setSearchError(toAppClientError(error).message)
        },
      },
    )
  }

  function handleSendInvite() {
    if (!foundJournalist || !foundJournalist.canInvite) return
    inviteMutation.mutate(
      { companyId, userId: foundJournalist.userId },
      {
        onSuccess: () => {
          setInvitedUserIds((prev) => new Set(prev).add(foundJournalist.userId))
          setFoundJournalist((prev) => (prev ? { ...prev, canInvite: false } : null))
        },
      },
    )
  }

  const alreadyInvitedNow = foundJournalist ? invitedUserIds.has(foundJournalist.userId) : false

  function getBlockedReason(journalist: JournalistSearchResultDto): string | null {
    if (alreadyInvitedNow) return 'Đã gửi lời mời thành công tới phóng viên này.'
    if (journalist.isAlreadyMember) return 'Phóng viên này đã là thành viên của Tòa soạn.'
    if (journalist.activeCompaniesCount >= MAX_COMPANIES) {
      return `Phóng viên đã đạt giới hạn tối đa ${MAX_COMPANIES} tòa soạn cùng lúc.`
    }
    if (!journalist.canInvite) {
      return 'Tòa soạn đã gửi lời mời đang chờ phản hồi tới phóng viên này.'
    }
    return null
  }

  const blockedReason = foundJournalist ? getBlockedReason(foundJournalist) : null

  return (
    <section
      aria-labelledby="invite-journalist-heading"
      className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 space-y-4"
    >
      <div className="space-y-0.5">
        <h2
          id="invite-journalist-heading"
          className="text-sm font-bold text-neutral-text-main dark:text-dark-text-main"
        >
          Mời phóng viên gia nhập (Quy trình 2 bước chống nhầm lẫn)
        </h2>
        <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
          Bước 1: Tra cứu chính xác email phóng viên. Bước 2: Đối chiếu Số thẻ nhà báo và hạn mức
          tối đa {MAX_COMPANIES} tòa soạn trước khi gửi lời mời.
        </p>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-4 items-start">
        <form onSubmit={handleSearch} className="space-y-2">
          <label
            htmlFor="invite-email-input"
            className="block text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
          >
            Bước 1 — Nhập email nhà báo
          </label>
          <div className="flex flex-col sm:flex-row gap-2">
            <div className="relative flex-1">
              <Search
                size={15}
                strokeWidth={1.75}
                className="absolute left-3 top-1/2 -translate-y-1/2 text-neutral-text-muted dark:text-dark-text-muted pointer-events-none"
              />
              <input
                id="invite-email-input"
                type="email"
                value={emailInput}
                onChange={(event) => {
                  setEmailInput(event.target.value)
                  if (searchError) setSearchError(null)
                }}
                placeholder="VD: phongvien@newshub.vn"
                className="w-full h-9 rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-bg pl-9 pr-3 text-xs text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted dark:placeholder:text-dark-text-muted focus:outline-none focus:border-primary dark:focus:border-secondary"
              />
            </div>
            <Button
              type="submit"
              variant="primary"
              size="sm"
              isLoading={searchMutation.isPending}
              className="shrink-0"
            >
              Tìm kiếm
            </Button>
          </div>
          {searchError && <p className="text-xs font-medium text-accent-crimson">{searchError}</p>}
        </form>

        <div className="space-y-2">
          <span className="block text-xs font-semibold text-neutral-text-main dark:text-dark-text-main">
            Bước 2 — Thẻ xác nhận danh tính phóng viên
          </span>

          {!foundJournalist ? (
            <div className="rounded-[10px] border border-dashed border-neutral-border dark:border-dark-border bg-neutral-bg/60 dark:bg-dark-bg/60 px-4 py-3 text-xs text-neutral-text-muted dark:text-dark-text-muted">
              Kết quả tra cứu (Ảnh đại diện, Họ tên, Số thẻ nhà báo và số tòa soạn đang tham gia) sẽ
              hiển thị tại đây để bạn xác nhận trước khi gửi lời mời.
            </div>
          ) : (
            <div className="rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-bg/60 dark:bg-dark-bg/60 p-3.5 space-y-3">
              <div className="flex flex-wrap items-center justify-between gap-3">
                <div className="flex items-center gap-3 min-w-0">
                  <UserAvatar
                    fullName={foundJournalist.fullName}
                    avatarUrl={foundJournalist.avatarUrl}
                    size="md"
                  />
                  <div className="min-w-0 space-y-0.5">
                    <p className="text-xs font-bold text-neutral-text-main dark:text-dark-text-main truncate">
                      {foundJournalist.fullName}
                    </p>
                    <p className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted truncate">
                      {foundJournalist.email}
                    </p>
                    <div className="flex flex-wrap items-center gap-1.5 pt-0.5">
                      <span className="font-mono text-[11px] px-1.5 py-0.5 rounded border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface text-neutral-text-main dark:text-dark-text-main">
                        Thẻ: {foundJournalist.pressCardNumber ?? 'Chưa cập nhật'}
                      </span>
                      <Badge variant="category">
                        {foundJournalist.activeCompaniesCount}/{MAX_COMPANIES} tòa soạn
                      </Badge>
                    </div>
                  </div>
                </div>

                <Button
                  type="button"
                  variant="primary"
                  size="sm"
                  disabled={!foundJournalist.canInvite || alreadyInvitedNow}
                  isLoading={inviteMutation.isPending}
                  onClick={handleSendInvite}
                >
                  {alreadyInvitedNow ? 'Đã gửi lời mời' : 'Gửi lời mời gia nhập'}
                </Button>
              </div>

              {blockedReason && (
                <p className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted border-t border-neutral-border dark:border-dark-border pt-2">
                  {blockedReason}
                </p>
              )}
            </div>
          )}
        </div>
      </div>
    </section>
  )
}
