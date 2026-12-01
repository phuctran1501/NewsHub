import { ChevronLeft, ChevronRight, Mail } from 'lucide-react'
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
import {
  resolveContactStatusName,
  type AdminContactMessageDto,
  type ContactMessageStatusName,
} from '@/types/admin'
import { cn } from '@/utils/cn'
import { useAdminContactsQuery, useResolveContactMutation } from '../hooks/useAdminContacts'

const STATUS_TABS: Array<{ value: ContactMessageStatusName | ''; label: string }> = [
  { value: 'Pending', label: 'Chờ xử lý' },
  { value: 'Resolved', label: 'Đã xử lý' },
  { value: '', label: 'Tất cả' },
]

const MAX_NOTE = 500

function formatDate(dateString: string): string {
  return new Intl.DateTimeFormat('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  }).format(new Date(dateString))
}

export function ContactManagementPage() {
  const [statusFilter, setStatusFilter] = useState<ContactMessageStatusName | ''>('Pending')
  const [pageNumber, setPageNumber] = useState(1)
  const [selectedContact, setSelectedContact] = useState<AdminContactMessageDto | null>(null)
  const [adminNote, setAdminNote] = useState('')

  const contactsQuery = useAdminContactsQuery({
    pageNumber,
    pageSize: 10,
    status: statusFilter,
  })
  const resolveMutation = useResolveContactMutation()

  const items = contactsQuery.data?.data ?? []
  const meta = contactsQuery.data?.meta

  function handleSelectStatus(nextStatus: ContactMessageStatusName | '') {
    setStatusFilter(nextStatus)
    setPageNumber(1)
  }

  function openResolveModal(contact: AdminContactMessageDto) {
    setSelectedContact(contact)
    setAdminNote(contact.adminNote ?? '')
  }

  function closeResolveModal() {
    if (resolveMutation.isPending) return
    setSelectedContact(null)
    setAdminNote('')
  }

  async function handleConfirmResolve(e: FormEvent) {
    e.preventDefault()
    if (!selectedContact || resolveMutation.isPending) return

    await resolveMutation.mutateAsync({
      contactId: selectedContact.id,
      payload: { adminNote: adminNote.trim() || null },
    })

    if (items.length <= 1 && pageNumber > 1 && statusFilter === 'Pending') {
      setPageNumber((p) => Math.max(1, p - 1))
    }
    setSelectedContact(null)
    setAdminNote('')
  }

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="inline-flex items-center gap-1 rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-1">
          {STATUS_TABS.map((tab) => {
            const isActive = statusFilter === tab.value
            return (
              <button
                key={tab.value || 'ALL'}
                type="button"
                onClick={() => handleSelectStatus(tab.value)}
                className={cn(
                  'rounded-lg px-3 py-1.5 text-xs font-semibold transition-colors cursor-pointer',
                  isActive
                    ? 'bg-primary text-white dark:bg-secondary dark:text-primary'
                    : 'text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main',
                )}
              >
                {tab.label}
              </button>
            )
          })}
        </div>

        {meta && (
          <span className="text-xs font-semibold tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
            {meta.totalCount} yêu cầu liên hệ
          </span>
        )}
      </div>

      <div className="overflow-hidden rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface">
        {contactsQuery.isLoading ? (
          <div className="p-6 space-y-3">
            {[1, 2, 3].map((row) => (
              <div
                key={row}
                className="h-16 rounded-xl bg-neutral-bg dark:bg-dark-border/50 animate-pulse"
              />
            ))}
          </div>
        ) : contactsQuery.isError ? (
          <div className="p-8 text-center space-y-3">
            <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              Không thể tải hộp thư liên hệ lúc này.
            </p>
            <Button
              type="button"
              variant="secondary"
              size="sm"
              onClick={() => void contactsQuery.refetch()}
            >
              Thử lại
            </Button>
          </div>
        ) : items.length === 0 ? (
          <div className="p-12 text-center space-y-2">
            <Mail
              size={28}
              strokeWidth={1.5}
              className="mx-auto text-neutral-text-muted dark:text-dark-text-muted"
            />
            <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              Chưa có yêu cầu liên hệ nào trong mục này
            </p>
            <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
              Khi người dùng gửi thắc mắc tại trang Liên hệ, tin nhắn sẽ xuất hiện tại đây.
            </p>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs">
              <thead className="border-b border-neutral-border dark:border-dark-border bg-neutral-bg/70 dark:bg-dark-bg/60 text-neutral-text-muted dark:text-dark-text-muted">
                <tr>
                  <th className="px-4 py-3 font-semibold">Chủ đề &amp; Tiêu đề</th>
                  <th className="px-4 py-3 font-semibold">Nội dung chi tiết</th>
                  <th className="px-4 py-3 font-semibold">Người gửi</th>
                  <th className="px-4 py-3 font-semibold">Trạng thái</th>
                  <th className="px-4 py-3 font-semibold text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-neutral-border dark:divide-dark-border">
                {items.map((item) => {
                  const statusName = resolveContactStatusName(item.status)
                  const isPending = statusName === 'Pending'

                  return (
                    <tr
                      key={item.id}
                      className="hover:bg-neutral-bg/50 dark:hover:bg-dark-border/25 transition-colors"
                    >
                      <td className="px-4 py-3.5 align-top max-w-xs space-y-1">
                        <span className="inline-flex rounded-md border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-2 py-0.5 text-[11px] font-semibold text-neutral-text-main dark:text-dark-text-main">
                          {item.topic}
                        </span>
                        <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main line-clamp-2">
                          {item.subject}
                        </p>
                      </td>

                      <td className="px-4 py-3.5 align-top max-w-md space-y-1.5">
                        <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted leading-relaxed line-clamp-3 whitespace-pre-line">
                          {item.message}
                        </p>
                        {item.adminNote && (
                          <p className="rounded-lg border border-neutral-border dark:border-dark-border bg-neutral-bg/60 dark:bg-dark-bg/60 px-2.5 py-1.5 text-[11px] text-neutral-text-main dark:text-dark-text-main">
                            <strong>Phản hồi Admin:</strong> {item.adminNote}
                          </p>
                        )}
                      </td>

                      <td className="px-4 py-3.5 align-top whitespace-nowrap space-y-0.5">
                        <p className="font-semibold text-neutral-text-main dark:text-dark-text-main">
                          {item.senderName}
                        </p>
                        <p className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                          {item.senderEmail}
                        </p>
                        <p className="tabular-nums text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                          {formatDate(item.createdAt)}
                        </p>
                      </td>

                      <td className="px-4 py-3.5 align-top whitespace-nowrap">
                        <span
                          className={cn(
                            'inline-flex rounded-full border px-2.5 py-0.5 text-[11px] font-semibold',
                            isPending
                              ? 'bg-amber-50 dark:bg-amber-950/40 border-amber-200 dark:border-amber-800/60 text-amber-800 dark:text-amber-300'
                              : 'bg-emerald-50 dark:bg-emerald-950/50 border-emerald-200 dark:border-emerald-800/60 text-emerald-700 dark:text-emerald-300',
                          )}
                        >
                          {isPending ? 'Chờ xử lý' : 'Đã xử lý'}
                        </span>
                        {item.resolvedAt && (
                          <p className="mt-1 tabular-nums text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                            {formatDate(item.resolvedAt)}
                          </p>
                        )}
                      </td>

                      <td className="px-4 py-3.5 align-top text-right whitespace-nowrap">
                        {isPending ? (
                          <Button
                            type="button"
                            variant="primary"
                            size="sm"
                            onClick={() => openResolveModal(item)}
                          >
                            Xử lý &amp; Phản hồi
                          </Button>
                        ) : (
                          <Button
                            type="button"
                            variant="outline"
                            size="sm"
                            onClick={() => openResolveModal(item)}
                          >
                            Xem chi tiết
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

        {meta && meta.totalPages > 1 && (
          <div className="flex items-center justify-between border-t border-neutral-border dark:border-dark-border px-4 py-3 text-xs">
            <span className="tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
              Trang {meta.pageNumber} / {meta.totalPages}
            </span>
            <div className="inline-flex items-center gap-2">
              <Button
                type="button"
                variant="outline"
                size="sm"
                disabled={!meta.hasPreviousPage}
                onClick={() => setPageNumber((p) => Math.max(1, p - 1))}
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
              >
                <span>Sau</span>
                <ChevronRight size={14} strokeWidth={1.75} />
              </Button>
            </div>
          </div>
        )}
      </div>

      <Dialog open={Boolean(selectedContact)} onOpenChange={(open) => !open && closeResolveModal()}>
        <DialogContent className="max-w-lg">
          <DialogHeader>
            <DialogTitle>Chi tiết &amp; Phản hồi yêu cầu liên hệ</DialogTitle>
            <DialogDescription>
              Nếu người gửi đã đăng nhập tài khoản NewsHub, ghi chú phản hồi sẽ được gửi trực tiếp
              qua thông báo hệ thống.
            </DialogDescription>
          </DialogHeader>

          {selectedContact && (() => {
            const isSelectedPending = resolveContactStatusName(selectedContact.status) === 'Pending'
            return (
              <form onSubmit={(e) => void handleConfirmResolve(e)} className="mt-4 space-y-4">
                <div className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg/70 p-3.5 space-y-2 text-xs">
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <span className="font-semibold text-primary dark:text-secondary">
                      {selectedContact.topic}
                    </span>
                    <span className="tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
                      {formatDate(selectedContact.createdAt)}
                    </span>
                  </div>
                  <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
                    {selectedContact.subject}
                  </p>
                  <p className="text-neutral-text-muted dark:text-dark-text-muted leading-relaxed whitespace-pre-line">
                    {selectedContact.message}
                  </p>
                  <p className="pt-1 border-t border-neutral-border dark:border-dark-border text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                    Người gửi: <strong>{selectedContact.senderName}</strong> (
                    {selectedContact.senderEmail})
                  </p>
                </div>

                {isSelectedPending ? (
                  <div className="space-y-1.5">
                    <div className="flex items-center justify-between gap-2">
                      <label
                        htmlFor="contact-admin-note"
                        className="text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
                      >
                        Nội dung phản hồi / Ghi chú xử lý
                      </label>
                      <span className="text-[11px] tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
                        {adminNote.length}/{MAX_NOTE}
                      </span>
                    </div>
                    <textarea
                      id="contact-admin-note"
                      rows={4}
                      maxLength={MAX_NOTE}
                      value={adminNote}
                      onChange={(e) => setAdminNote(e.target.value)}
                      placeholder="Nhập nội dung phản hồi gửi tới người dùng hoặc ghi chú xử lý nội bộ..."
                      className="w-full rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-bg px-3 py-2 text-sm text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted/70 focus:outline-none focus:border-primary dark:focus:border-secondary transition-colors resize-none"
                    />
                  </div>
                ) : (
                  <div className="rounded-xl border border-neutral-border dark:border-dark-border p-3.5 text-xs space-y-1">
                    <p className="font-semibold text-neutral-text-main dark:text-dark-text-main">
                      Phản hồi đã gửi
                    </p>
                    <p className="text-neutral-text-muted dark:text-dark-text-muted leading-relaxed whitespace-pre-line">
                      {selectedContact.adminNote || 'Đã đánh dấu xử lý (không có ghi chú bổ sung).'}
                    </p>
                    {selectedContact.resolvedAt && (
                      <p className="pt-1 text-[11px] tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
                        Xử lý lúc {formatDate(selectedContact.resolvedAt)}
                      </p>
                    )}
                  </div>
                )}

                <DialogFooter>
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    disabled={resolveMutation.isPending}
                    onClick={closeResolveModal}
                  >
                    Đóng
                  </Button>
                  {isSelectedPending && (
                    <Button
                      type="submit"
                      variant="primary"
                      size="sm"
                      isLoading={resolveMutation.isPending}
                    >
                      Đánh dấu đã xử lý
                    </Button>
                  )}
                </DialogFooter>
              </form>
            )
          })()}
        </DialogContent>
      </Dialog>
    </div>
  )
}
