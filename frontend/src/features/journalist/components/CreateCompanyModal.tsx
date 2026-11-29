import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { Button } from '@/components/common/Button'
import { toast } from '@/components/ui/toastManager'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { queryKeys } from '@/lib/queryKeys'
import { toAppClientError } from '@/services/apiClient'
import { companyService } from '@/services/companyService'

interface CreateCompanyModalProps {
  open: boolean
  onOpenChange: (open: boolean) => void
}

export function CreateCompanyModal({ open, onOpenChange }: CreateCompanyModalProps) {
  const queryClient = useQueryClient()
  const [name, setName] = useState('')
  const [taxCode, setTaxCode] = useState('')
  const [error, setError] = useState<string | null>(null)

  const createMutation = useMutation({
    mutationFn: () =>
      companyService.createCompany({
        name: name.trim(),
        taxCode: taxCode.trim(),
      }),
    onSuccess: (created) => {
      toast.success(
        'Đã gửi hồ sơ đăng ký Tòa soạn',
        `Hồ sơ "${created.name}" (Mã: ${created.code}) đang chờ Quản trị viên thẩm định Mã số thuế.`,
      )
      void queryClient.invalidateQueries({ queryKey: queryKeys.companies.all() })
      handleOpenChange(false)
    },
    onError: (err) => {
      setError(toAppClientError(err).message)
    },
  })

  function handleOpenChange(nextOpen: boolean) {
    if (!nextOpen) {
      setName('')
      setTaxCode('')
      setError(null)
    }
    onOpenChange(nextOpen)
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    const cleanName = name.trim()
    const cleanTaxCode = taxCode.trim()

    if (cleanName.length < 3 || cleanName.length > 200) {
      setError('Tên Tòa soạn phải từ 3 đến 200 ký tự.')
      return
    }
    if (!/^\d{1,10}$/.test(cleanTaxCode)) {
      setError('Mã số thuế doanh nghiệp chỉ gồm chữ số và tối đa 10 chữ số.')
      return
    }

    setError(null)
    createMutation.mutate()
  }

  return (
    <Dialog open={open} onOpenChange={handleOpenChange}>
      <DialogContent className="max-w-md">
        <form onSubmit={handleSubmit} className="space-y-4">
          <DialogHeader>
            <DialogTitle>Đăng ký thành lập Tòa soạn mới</DialogTitle>
            <DialogDescription>
              Hệ thống sẽ cấp tự động Mã định danh 8 số và chuyển hồ sơ tới Quản trị viên thẩm định
              Mã số thuế trước khi kích hoạt quyền Chủ sở hữu.
            </DialogDescription>
          </DialogHeader>

          <div className="space-y-3">
            <div className="space-y-1.5">
              <label
                htmlFor="company-name-input"
                className="block text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
              >
                Tên Tòa soạn / Cơ quan báo chí *
              </label>
              <input
                id="company-name-input"
                type="text"
                maxLength={200}
                value={name}
                onChange={(event) => {
                  setName(event.target.value)
                  if (error) setError(null)
                }}
                placeholder="VD: Thời Báo Công Nghệ Việt Nam"
                className="w-full h-9 rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-bg px-3 text-xs text-neutral-text-main dark:text-dark-text-main focus:outline-none focus:border-primary dark:focus:border-secondary"
              />
            </div>

            <div className="space-y-1.5">
              <label
                htmlFor="company-taxcode-input"
                className="block text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
              >
                Mã số thuế doanh nghiệp (tối đa 10 chữ số) *
              </label>
              <input
                id="company-taxcode-input"
                type="text"
                inputMode="numeric"
                maxLength={10}
                value={taxCode}
                onChange={(event) => {
                  setTaxCode(event.target.value.replace(/\D/g, '').slice(0, 10))
                  if (error) setError(null)
                }}
                placeholder="VD: 0312345678"
                className="w-full h-9 rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-bg px-3 font-mono text-xs text-neutral-text-main dark:text-dark-text-main focus:outline-none focus:border-primary dark:focus:border-secondary"
              />
            </div>

            {error && <p className="text-xs font-medium text-accent-crimson">{error}</p>}
          </div>

          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={createMutation.isPending}
              onClick={() => handleOpenChange(false)}
            >
              Hủy
            </Button>
            <Button type="submit" variant="primary" size="sm" isLoading={createMutation.isPending}>
              Gửi hồ sơ đăng ký
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}
