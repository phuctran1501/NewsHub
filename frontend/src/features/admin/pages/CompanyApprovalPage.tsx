import { Building2, ChevronLeft, ChevronRight } from 'lucide-react'
import { useState } from 'react'
import { Button } from '@/components/common/Button'
import type { PendingCompanyAdminDto } from '@/types/admin'
import { ReviewCompanyModal } from '../components/ReviewCompanyModal'
import { usePendingCompaniesQuery } from '../hooks/useAdminCompanies'

function formatDate(dateString: string): string {
  return new Intl.DateTimeFormat('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  }).format(new Date(dateString))
}

export function CompanyApprovalPage() {
  const [pageNumber, setPageNumber] = useState(1)
  const [selectedCompany, setSelectedCompany] = useState<PendingCompanyAdminDto | null>(null)
  const [decision, setDecision] = useState<'Approved' | 'Rejected' | null>(null)

  const pendingQuery = usePendingCompaniesQuery(pageNumber, 10)
  const items = pendingQuery.data?.data ?? []
  const meta = pendingQuery.data?.meta

  function openReview(company: PendingCompanyAdminDto, action: 'Approved' | 'Rejected') {
    setSelectedCompany(company)
    setDecision(action)
  }

  function closeReview() {
    setSelectedCompany(null)
    setDecision(null)
  }

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <h2 className="text-base font-semibold text-neutral-text-main dark:text-dark-text-main">
            Hồ sơ đăng ký thành lập Tòa soạn chờ thẩm định
          </h2>
          <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
            Sắp xếp theo thứ tự nộp trước duyệt trước. Kiểm tra kỹ mã số thuế và thẻ nhà báo
            người sáng lập trước khi cấp phép.
          </p>
        </div>
        {meta && (
          <span className="text-xs font-semibold tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
            {meta.totalCount} hồ sơ chờ duyệt
          </span>
        )}
      </div>

      <div className="overflow-hidden rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface">
        {pendingQuery.isLoading ? (
          <div className="p-6 space-y-3">
            {[1, 2, 3].map((row) => (
              <div
                key={row}
                className="h-14 rounded-xl bg-neutral-bg dark:bg-dark-border/50 animate-pulse"
              />
            ))}
          </div>
        ) : pendingQuery.isError ? (
          <div className="p-8 text-center space-y-3">
            <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              Không thể tải danh sách hồ sơ tòa soạn chờ duyệt.
            </p>
            <Button
              type="button"
              variant="secondary"
              size="sm"
              onClick={() => void pendingQuery.refetch()}
            >
              Thử lại
            </Button>
          </div>
        ) : items.length === 0 ? (
          <div className="p-12 text-center space-y-2">
            <Building2
              size={28}
              strokeWidth={1.5}
              className="mx-auto text-neutral-text-muted dark:text-dark-text-muted"
            />
            <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              Không có hồ sơ tòa soạn nào đang chờ duyệt
            </p>
            <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
              Tất cả yêu cầu đăng ký thành lập tòa soạn mới đều đã được thẩm định.
            </p>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs">
              <thead className="border-b border-neutral-border dark:border-dark-border bg-neutral-bg/70 dark:bg-dark-bg/60 text-neutral-text-muted dark:text-dark-text-muted">
                <tr>
                  <th className="px-4 py-3 font-semibold">Tòa soạn &amp; Mã định danh</th>
                  <th className="px-4 py-3 font-semibold">Mã số thuế</th>
                  <th className="px-4 py-3 font-semibold">Nhà báo sáng lập</th>
                  <th className="px-4 py-3 font-semibold">Ngày gửi hồ sơ</th>
                  <th className="px-4 py-3 font-semibold text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-neutral-border dark:divide-dark-border">
                {items.map((company) => (
                  <tr
                    key={company.id}
                    className="hover:bg-neutral-bg/50 dark:hover:bg-dark-border/25 transition-colors"
                  >
                    <td className="px-4 py-3.5 align-top">
                      <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
                        {company.name}
                      </p>
                      <p className="mt-0.5 font-mono text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                        ID: {company.code}
                      </p>
                    </td>
                    <td className="px-4 py-3.5 align-top">
                      <span className="inline-flex rounded-md border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-2 py-0.5 font-mono text-xs font-semibold text-neutral-text-main dark:text-dark-text-main">
                        {company.taxCode}
                      </span>
                    </td>
                    <td className="px-4 py-3.5 align-top space-y-0.5">
                      <p className="font-semibold text-neutral-text-main dark:text-dark-text-main">
                        {company.ownerName}
                      </p>
                      <p className="text-neutral-text-muted dark:text-dark-text-muted">
                        {company.ownerEmail}
                      </p>
                      {company.ownerPressCardNumber && (
                        <p className="font-mono text-[11px] text-primary dark:text-secondary">
                          Thẻ NB: {company.ownerPressCardNumber}
                        </p>
                      )}
                    </td>
                    <td className="px-4 py-3.5 align-top tabular-nums text-neutral-text-muted dark:text-dark-text-muted whitespace-nowrap">
                      {formatDate(company.createdAt)}
                    </td>
                    <td className="px-4 py-3.5 align-top text-right whitespace-nowrap">
                      <div className="inline-flex items-center gap-2">
                        <Button
                          type="button"
                          variant="primary"
                          size="sm"
                          onClick={() => openReview(company, 'Approved')}
                        >
                          Phê duyệt
                        </Button>
                        <Button
                          type="button"
                          variant="outline"
                          size="sm"
                          onClick={() => openReview(company, 'Rejected')}
                        >
                          Từ chối
                        </Button>
                      </div>
                    </td>
                  </tr>
                ))}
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
          </div>
        )}
      </div>

      <ReviewCompanyModal
        company={selectedCompany}
        decision={decision}
        onClose={closeReview}
        onSuccess={() => {
          if (items.length <= 1 && pageNumber > 1) {
            setPageNumber((p) => Math.max(1, p - 1))
          }
        }}
      />
    </div>
  )
}
